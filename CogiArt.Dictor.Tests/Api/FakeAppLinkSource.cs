// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CogiArt.Common.Api.AppLink;
using CogiArt.Common.Api.AppLink.Protocol;
using CogiArt.Common.Api.AppLink.Wire;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The source side of an app link without a network, built from the library's own protocol pieces: it answers the exchange of one link
/// code and then every section fetch with the sealed content of <see cref="Providers"/> (its tag follows the content), with a sealed
/// revocation when <see cref="IsRevoked"/>, or not at all when <see cref="IsUnreachable"/>. A linked app that leaves is
/// remembered in <see cref="IsSignedOff"/>.
/// </summary>
internal sealed class FakeAppLinkSource : HttpMessageHandler
{
    internal const string Address = "https://source.example.com";
    internal const string Token = "kcl_fake-link-token-that-must-stay-secret-81";

    private const string SourceName = "Example Source";

    private readonly Guid _linkId = Guid.NewGuid();
    private readonly AppLinkCode _code = AppLinkCode.Create(Address);
    private byte[]? _linkKey;
    private int _requests;

    internal string Code => _code.Format();

    internal int Requests => Volatile.Read(ref _requests);

    internal IReadOnlyList<SharedAiProvider> Providers { get; set; } = [];

    internal bool IsRevoked { get; set; }

    internal bool IsUnreachable { get; set; }

    internal bool IsSignedOff { get; private set; }

    private string CurrentTag =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(Providers, AppLinkJson.Options)));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _requests);
        if (IsUnreachable)
        {
            throw new HttpRequestException("The source is not reachable.");
        }

        var path = request.RequestUri!.AbsolutePath.TrimStart('/');
        if (path == AppLinkRoutes.Link && request.Method == HttpMethod.Delete && request.Headers.Authorization?.Parameter == Token)
        {
            IsSignedOff = true;
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }

        if (path == AppLinkRoutes.Exchange)
        {
            return Exchange(await request.Content!.ReadAsStringAsync(cancellationToken));
        }

        return path == AppLinkRoutes.AiProvidersSection && _linkKey is not null && request.Headers.Authorization?.Parameter == Token
            ? Section(Base64Url.DecodeFromChars(request.Headers.GetValues(AppLinkRoutes.RequestNumberHeader).Single()))
            : new HttpResponseMessage(HttpStatusCode.Unauthorized);
    }

    private HttpResponseMessage Exchange(string body)
    {
        var exchange = JsonSerializer.Deserialize<AppLinkExchangeRequest>(body, AppLinkJson.Options)!;
        var clientKey = Base64Url.DecodeFromChars(exchange.PublicKey);
        if (!AppLinkCrypto.VerifyExchangeProof(
                _code.Secret, exchange.CodeHash, exchange.AppName, clientKey, Base64Url.DecodeFromChars(exchange.Proof)))
        {
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        }

        using var keyPair = AppLinkCrypto.CreateKeyPair();
        var sourceKey = AppLinkCrypto.ExportPublicKey(keyPair);
        _linkKey = AppLinkCrypto.DeriveLinkKey(keyPair, clientKey, _code.Secret, clientKey, sourceKey)!;
        var answer = JsonSerializer.SerializeToUtf8Bytes(
            new AppLinkExchangeAnswer { LinkId = _linkId, Token = Token, SourceName = SourceName }, AppLinkJson.Options);
        var box = AppLinkCrypto.Seal(
            AppLinkCrypto.ExchangeAnswerKey(_linkKey), answer,
            AppLinkCrypto.ExchangeAnswerData(exchange.CodeHash, clientKey, sourceKey));
        return Json(new AppLinkExchangeResponse
        {
            PublicKey = Base64Url.EncodeToString(sourceKey),
            Nonce = Base64Url.EncodeToString(box.Nonce),
            Cipher = Base64Url.EncodeToString(box.Cipher),
            Tag = Base64Url.EncodeToString(box.Tag),
        });
    }

    private HttpResponseMessage Section(byte[] requestNumber)
    {
        var section = IsRevoked
            ? new AppLinkSectionAnswer { State = AppLinkAnswerStates.Revoked }
            : new AppLinkSectionAnswer
            {
                State = AppLinkAnswerStates.Content,
                ContentTag = CurrentTag,
                Content = new AppLinkAiContent { Providers = Providers },
            };
        var answer = JsonSerializer.SerializeToUtf8Bytes(section, AppLinkJson.Options);
        var box = AppLinkCrypto.Seal(
            AppLinkCrypto.SectionKey(_linkKey!, requestNumber), answer,
            AppLinkCrypto.SectionData(_linkId, AppLinkProtocol.AiProvidersSection, requestNumber));
        return Json(AppLinkSealedResponse.From(box));
    }

    private static HttpResponseMessage Json<T>(T value) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(value, AppLinkJson.Options), Encoding.UTF8, "application/json"),
        };
}
