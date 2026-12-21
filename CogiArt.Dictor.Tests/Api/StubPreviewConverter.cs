// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Domain.Exceptions;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// A preview converter without LibreOffice: it answers a tiny fixed PDF, or fails like a missing LibreOffice.
/// </summary>
/// <param name="fail">True to throw <see cref="PreviewConversionException"/></param>
internal sealed class StubPreviewConverter(bool fail = false) : IPreviewConverter
{
    internal static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.4 stub preview");

    public Task<byte[]> ConvertToPdfAsync(byte[] document, string extension, CancellationToken cancellationToken) =>
        fail ? throw new PreviewConversionException("Stub: no preview.") : Task.FromResult(Pdf);
}
