// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AboutMe;
using CogiArt.Common.Api.Llm.Masking;
using CogiArt.Dictor.Api.Application.Interfaces;

namespace CogiArt.Dictor.Api.Application.Masking;

/// <summary>
/// Dictor's own values for the library's masking: what the house gives for the letterhead and for addressing the owner, the signature
/// and the sender of the owner's details, then the recipients of the drafts made so far (of an e-mail whom it addresses), oldest first, so a new one comes last. A value
/// of the house counts until the app restarts, because texts from before a change still hold it; when the house answers without a kind, the
/// owner took it away or ended the connection, and its values are forgotten. A connected house that was never read since the start
/// makes the values unknown, and no request leaves.
/// </summary>
/// <param name="scopes">A scope of its own for each read, because this source lives as long as the app</param>
public sealed class DictorMaskValues(IServiceScopeFactory scopes) : ILlmMaskValueSource
{
    private volatile IReadOnlyList<(AboutMeKind Kind, LlmMaskValue Value)>? _house;

    public async ValueTask<IReadOnlyList<LlmMaskValue>?> ReadAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        if (await FromHouseAsync(services.GetRequiredService<IAboutMeReader>(), cancellationToken) is not { } house)
        {
            return null;
        }

        var profile = await services.GetRequiredService<IOwnerProfileRepository>().GetAsync(cancellationToken);
        var recipients = await services.GetRequiredService<IDraftRepository>().ListRecipientsAsync(cancellationToken);
        return house
            .Concat(AddressBlockValues.Read(profile.Signature, withPostalCode: true))
            .Concat(AddressBlockValues.Read(profile.Sender, withPostalCode: true))
            .Concat(recipients.SelectMany(recipient => AddressBlockValues.Read(recipient)))
            .Distinct()
            .ToList();
    }

    private async Task<IReadOnlyList<LlmMaskValue>?> FromHouseAsync(IAboutMeReader reader, CancellationToken cancellationToken)
    {
        var details = await reader.ReadAsync(fresh: false, cancellationToken);
        var values = Values(details).ToList();
        if (values.Count > 0 || !details.Unreachable)
        {
            _house = [.. (_house ?? []).Where(known => details.Unreachable || values.Exists(value => value.Kind == known.Kind)).Union(values)];
        }

        return _house?.Select(known => known.Value).ToList();
    }

    private static IEnumerable<(AboutMeKind Kind, LlmMaskValue Value)> Values(AboutMeDetails details)
    {
        var fullName = string.Join(' ', details.AllOf(AboutMeKind.FirstName).Concat(details.AllOf(AboutMeKind.LastName)));
        return new[] { (AboutMeKind.LastName, new LlmMaskValue(LlmMaskKind.Name, fullName)) }.Where(_ => fullName.Length > 0)
            .Concat(Of(AboutMeKind.CallName, LlmMaskKind.Name))
            .Concat(Of(AboutMeKind.Street, LlmMaskKind.Address))
            .Concat(Of(AboutMeKind.PostalCode, LlmMaskKind.Address))
            .Concat(Of(AboutMeKind.Phone, LlmMaskKind.Phone));

        IEnumerable<(AboutMeKind, LlmMaskValue)> Of(AboutMeKind kind, LlmMaskKind maskKind) =>
            details.AllOf(kind).Select(value => (kind, new LlmMaskValue(maskKind, kind == AboutMeKind.Phone ? value.Split(AboutMeKinds.LabelSeparator)[^1] : value)));
    }
}
