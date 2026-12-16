// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Queries;

/// <summary>
/// Lists the released letters, newest first.
/// </summary>
public sealed record GetFilingsQuery : IRequest<IReadOnlyList<FilingResponse>>;
