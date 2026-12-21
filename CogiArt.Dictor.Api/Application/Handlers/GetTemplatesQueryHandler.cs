// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Queries;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Handlers;

/// <summary>
/// Lists the templates of <see cref="TemplateCatalog"/>.
/// </summary>
public sealed class GetTemplatesQueryHandler : IRequestHandler<GetTemplatesQuery, IReadOnlyList<TemplateResponse>>
{
    public Task<IReadOnlyList<TemplateResponse>> Handle(GetTemplatesQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(TemplateCatalog.Responses);
}
