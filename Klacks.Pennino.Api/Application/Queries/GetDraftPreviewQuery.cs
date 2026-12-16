// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Queries;

/// <summary>
/// Reads the PDF preview of a draft; null when the draft is unknown, discarded or has no preview.
/// </summary>
/// <param name="DraftId">The draft</param>
public sealed record GetDraftPreviewQuery(Guid DraftId) : IRequest<byte[]?>;
