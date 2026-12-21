// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Queries;

/// <summary>
/// Reads the bytes of a released letter for the download; null for an unknown filing.
/// </summary>
/// <param name="FilingId">The filing</param>
public sealed record GetFilingDownloadQuery(Guid FilingId) : IRequest<FileDownload?>;
