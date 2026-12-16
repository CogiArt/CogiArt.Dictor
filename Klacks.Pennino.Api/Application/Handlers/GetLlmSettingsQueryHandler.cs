// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Reads the model setting; the answer says only whether a key is stored.
/// </summary>
/// <param name="settings">Reads the setting</param>
public sealed class GetLlmSettingsQueryHandler(ILlmSettingsRepository settings) : IRequestHandler<GetLlmSettingsQuery, LlmSettingsResponse>
{
    public async Task<LlmSettingsResponse> Handle(GetLlmSettingsQuery request, CancellationToken cancellationToken) =>
        LlmSettingsResponses.From(await settings.FindAsync(cancellationToken));
}
