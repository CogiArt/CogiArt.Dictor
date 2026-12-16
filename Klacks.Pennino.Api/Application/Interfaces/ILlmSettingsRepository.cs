// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Models;

namespace Klacks.Pennino.Api.Application.Interfaces;

/// <summary>
/// Self-committing access to the one model setting row.
/// </summary>
public interface ILlmSettingsRepository
{
    Task<LlmSetting?> FindAsync(CancellationToken cancellationToken);

    /// <summary>Inserts or replaces the row.</summary>
    Task SaveAsync(LlmSetting setting, CancellationToken cancellationToken);

    Task DeleteAsync(CancellationToken cancellationToken);
}
