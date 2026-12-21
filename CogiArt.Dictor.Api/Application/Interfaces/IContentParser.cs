// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Models.Documents;

namespace CogiArt.Dictor.Api.Application.Interfaces;

public interface IContentParser
{
    IReadOnlyList<DocumentBlock> Parse(string text);
}
