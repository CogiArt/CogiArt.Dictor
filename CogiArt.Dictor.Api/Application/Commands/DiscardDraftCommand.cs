// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Commands;

/// <summary>
/// Discards a draft awaiting release.
/// </summary>
/// <param name="DraftId">The draft</param>
public sealed record DiscardDraftCommand(Guid DraftId) : IRequest<Outcome<DraftResponse>>;
