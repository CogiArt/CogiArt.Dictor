// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Llm;
using Klacks.Pennino.Api.Infrastructure.Security;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Pennino's choices for the LLM area of Klacks.Common: the area is on, stored provider keys stay under Pennino's Data Protection
/// purpose (<see cref="DataProtectionSetup.SecretPurpose"/>, the purpose Pennino always used, so keys stored before the switch still
/// open), and the tasks of <see cref="PenninoLlmTasks"/>. Everything else keeps the library default: providers are writable, DeepSeek
/// thinking is not switched off, and a key never travels over plain http to another machine (a keyless model in the own network
/// stays allowed; the library blocks no LAN or loopback address).
/// </summary>
public static class PenninoLlmSettings
{
    /// <param name="options">The LLM options of Klacks.Common</param>
    public static void Apply(KcLlmOptions options)
    {
        options.Enabled = true;
        options.SecretPurpose = DataProtectionSetup.SecretPurpose;
        options.Tasks = PenninoLlmTasks.All;
    }
}
