// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Puts the owner's values in place of placeholders of a draft awaiting release, bound to the SHA-256 the owner was shown. Its string
/// form never prints a value.
/// </summary>
/// <param name="DraftId">The draft</param>
/// <param name="Sha256">The hex SHA-256 shown with the draft</param>
/// <param name="Values">The typed value per placeholder</param>
public sealed record FillPlaceholdersCommand(Guid DraftId, string Sha256, IReadOnlyDictionary<string, string> Values)
    : IRequest<Outcome<DraftResponse>>
{
    public override string ToString() => $"{nameof(FillPlaceholdersCommand)} {{ {nameof(DraftId)} = {DraftId}, {nameof(Values)} = {Values.Count} }}";
}
