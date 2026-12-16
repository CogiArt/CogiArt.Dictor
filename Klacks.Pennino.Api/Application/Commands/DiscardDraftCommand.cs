// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Discards a draft awaiting release.
/// </summary>
/// <param name="DraftId">The draft</param>
public sealed record DiscardDraftCommand(Guid DraftId) : IRequest<Outcome<DraftResponse>>;
