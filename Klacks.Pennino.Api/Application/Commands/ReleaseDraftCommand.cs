// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Releases a draft bound to the SHA-256 the owner was shown.
/// </summary>
/// <param name="DraftId">The draft</param>
/// <param name="Sha256">The hex SHA-256 shown with the draft</param>
public sealed record ReleaseDraftCommand(Guid DraftId, string Sha256) : IRequest<Outcome<FilingResponse>>;
