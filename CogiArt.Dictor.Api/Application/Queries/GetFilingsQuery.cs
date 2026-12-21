// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Queries;

/// <summary>
/// Lists the released letters, newest first.
/// </summary>
public sealed record GetFilingsQuery : IRequest<IReadOnlyList<FilingResponse>>;
