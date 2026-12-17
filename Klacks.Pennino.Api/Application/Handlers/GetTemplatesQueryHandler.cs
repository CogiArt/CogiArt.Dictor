// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Lists the templates of <see cref="TemplateCatalog"/>.
/// </summary>
public sealed class GetTemplatesQueryHandler : IRequestHandler<GetTemplatesQuery, IReadOnlyList<TemplateResponse>>
{
    public Task<IReadOnlyList<TemplateResponse>> Handle(GetTemplatesQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(TemplateCatalog.Responses);
}
