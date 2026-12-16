// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Models.Documents;

namespace Klacks.Pennino.Api.Application.Interfaces;

public interface IContentParser
{
    IReadOnlyList<DocumentBlock> Parse(string text);
}
