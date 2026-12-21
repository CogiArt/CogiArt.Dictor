// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using System.Text.RegularExpressions;

namespace CogiArt.Dictor.Tests.Preview;

/// <summary>
/// Counts the page objects of a PDF by their <c>/Type /Page</c> entries (LibreOffice writes page dictionaries uncompressed).
/// </summary>
internal static partial class PdfPages
{
    internal static int Count(byte[] pdf) => PageObject().Matches(Encoding.Latin1.GetString(pdf)).Count;

    [GeneratedRegex(@"/Type\s*/Page(?![A-Za-z])")]
    private static partial Regex PageObject();
}
