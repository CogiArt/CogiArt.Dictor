// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Queries;

/// <summary>
/// Reads one draft with the SHA-256 of its Word bytes.
/// </summary>
/// <param name="DraftId">The draft</param>
public sealed record GetDraftQuery(Guid DraftId) : IRequest<DraftResponse?>;
