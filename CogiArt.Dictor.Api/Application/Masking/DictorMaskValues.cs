// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AboutMe;
using CogiArt.Common.Api.Llm.Masking;
using CogiArt.Dictor.Api.Application.Interfaces;

namespace CogiArt.Dictor.Api.Application.Masking;

/// <summary>
/// Dictor's own values for the library's masking: what the house gives for the letterhead and for addressing the owner, the signature
/// and the sender of the owner's details, then the recipients of the drafts made so far, oldest first, so a new one comes last. A value
/// of the house counts until the app restarts, because texts from before a change still hold it; when the house answers without any, the
/// owner took the permission away or ended the connection, and all are forgotten. A connected house that was never read since the start
/// makes the values unknown, and no request leaves.
/// </summary>
/// <param name="scopes">A scope of its own for each read, because this source lives as long as the app</param>
public sealed class DictorMaskValues(IServiceScopeFactory scopes) : ILlmMaskValueSource
{
    private volatile IReadOnlyList<LlmMaskValue>? _house;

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
            .Concat(AddressBlockValues.Read(profile.Signature))
            .Concat(AddressBlockValues.Read(profile.Sender, withPostalCode: true))
            .Concat(recipients.SelectMany(recipient => AddressBlockValues.Read(recipient)))
            .Distinct()
            .ToList();
    }

    private async Task<IReadOnlyList<LlmMaskValue>?> FromHouseAsync(IAboutMeReader reader, CancellationToken cancellationToken)
    {
        var details = await reader.ReadAsync(fresh: false, cancellationToken);
        var values = Values(details).ToList();
        if (values.Count > 0)
        {
            _house = [.. (_house ?? []).Union(values)];
        }
        else if (!details.Unreachable)
        {
            _house = [];
        }

        return _house;
    }

    private static IEnumerable<LlmMaskValue> Values(AboutMeDetails details)
    {
        var fullName = string.Join(' ', details.AllOf(AboutMeKind.FirstName).Concat(details.AllOf(AboutMeKind.LastName)));
        return new[] { fullName }.Where(name => name.Length > 0)
            .Concat(details.AllOf(AboutMeKind.CallName))
            .Select(name => new LlmMaskValue(LlmMaskKind.Name, name))
            .Concat(details.AllOf(AboutMeKind.Street).Concat(details.AllOf(AboutMeKind.PostalCode)).Select(part => new LlmMaskValue(LlmMaskKind.Address, part)))
            .Concat(details.AllOf(AboutMeKind.Phone).Select(phone => new LlmMaskValue(LlmMaskKind.Phone, phone.Split(AboutMeKinds.LabelSeparator)[^1])));
    }
}
