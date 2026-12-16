// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Models;

namespace Klacks.Pennino.Api.Application.Interfaces;

public interface ILlmProviderFactory
{
    /// <summary>
    /// Builds the provider client of the configured model, or returns null when no model is configured. Throws
    /// <see cref="Domain.Exceptions.ModelCallFailedException"/> (KeyUnreadable) when the stored key cannot be decrypted.
    /// </summary>
    Task<ConfiguredLlm?> ResolveAsync(CancellationToken cancellationToken);
}
