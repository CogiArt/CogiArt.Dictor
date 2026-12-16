// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Removes the model setting with its encrypted key.
/// </summary>
/// <param name="settings">Deletes the setting</param>
public sealed class DeleteLlmSettingsCommandHandler(ILlmSettingsRepository settings) : IRequestHandler<DeleteLlmSettingsCommand, LlmSettingsResponse>
{
    public async Task<LlmSettingsResponse> Handle(DeleteLlmSettingsCommand request, CancellationToken cancellationToken)
    {
        await settings.DeleteAsync(cancellationToken);
        return LlmSettingsResponses.From(null);
    }
}
