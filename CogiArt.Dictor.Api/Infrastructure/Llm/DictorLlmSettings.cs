// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm;
using CogiArt.Dictor.Api.Infrastructure.Security;

namespace CogiArt.Dictor.Api.Infrastructure.Llm;

/// <summary>
/// Dictor's choices for the LLM area of CogiArt.Common: the area is on, stored provider keys stay under Dictor's Data Protection
/// purpose (<see cref="DataProtectionSetup.SecretPurpose"/>, the purpose Dictor always used, so keys stored before the switch still
/// open), and the tasks of <see cref="DictorLlmTasks"/>. Everything else keeps the library default: providers are writable, DeepSeek
/// thinking is not switched off, and a key never travels over plain http to another machine (a keyless model in the own network
/// stays allowed; the library blocks no LAN or loopback address).
/// </summary>
public static class DictorLlmSettings
{
    /// <param name="options">The LLM options of CogiArt.Common</param>
    public static void Apply(KcLlmOptions options)
    {
        options.Enabled = true;
        options.CountDailyUsage = true;
        options.SecretPurpose = DataProtectionSetup.SecretPurpose;
        options.Tasks = DictorLlmTasks.All;
    }
}
