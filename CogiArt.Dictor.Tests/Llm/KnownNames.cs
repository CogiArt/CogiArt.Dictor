// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Masking;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>Own values that are names only.</summary>
internal sealed class KnownNames(params string[] names) : ILlmMaskValueSource
{
    public ValueTask<IReadOnlyList<LlmMaskValue>?> ReadAsync(CancellationToken cancellationToken) =>
        new(names.Select(name => new LlmMaskValue(LlmMaskKind.Name, name)).ToList());
}
