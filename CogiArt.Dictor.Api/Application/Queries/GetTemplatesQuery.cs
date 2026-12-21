// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Queries;

/// <summary>
/// Lists the templates an order can use.
/// </summary>
public sealed record GetTemplatesQuery : IRequest<IReadOnlyList<TemplateResponse>>;
