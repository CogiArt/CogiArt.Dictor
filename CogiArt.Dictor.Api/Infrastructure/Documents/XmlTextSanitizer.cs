// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using System.Xml;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// Removes characters that XML 1.0 does not allow (control characters from pasted text, lone surrogates), so the document stays valid.
/// </summary>
internal static class XmlTextSanitizer
{
    /// <param name="text">Any text</param>
    internal static string Clean(string text)
    {
        if (text.All(XmlConvert.IsXmlChar))
        {
            return text;
        }

        var clean = new StringBuilder(text.Length);
        for (var index = 0; index < text.Length; index++)
        {
            if (XmlConvert.IsXmlChar(text[index]))
            {
                clean.Append(text[index]);
            }
            else if (index + 1 < text.Length && XmlConvert.IsXmlSurrogatePair(text[index + 1], text[index]))
            {
                clean.Append(text[index]).Append(text[index + 1]);
                index++;
            }
        }

        return clean.ToString();
    }
}
