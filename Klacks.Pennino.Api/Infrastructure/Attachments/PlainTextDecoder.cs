// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using Klacks.Pennino.Api.Domain.Exceptions;

namespace Klacks.Pennino.Api.Infrastructure.Attachments;

/// <summary>
/// Decodes a text attachment: UTF-16 when it starts with a byte order mark, else strict UTF-8 (with or without mark); a file that is not
/// valid UTF-8 is read as Windows-1252, the usual encoding of older Windows text files. The decoded text must not contain control
/// characters (C0, DEL, C1) other than tab, line feed, carriage return and form feed; otherwise it is not text and is refused.
/// </summary>
public static class PlainTextDecoder
{
    private const int WindowsLatinCodePage = 1252;

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly Encoding StrictUtf16LittleEndian = new UnicodeEncoding(bigEndian: false, byteOrderMark: true, throwOnInvalidBytes: true);
    private static readonly Encoding StrictUtf16BigEndian = new UnicodeEncoding(bigEndian: true, byteOrderMark: true, throwOnInvalidBytes: true);
    private static readonly byte[] Utf8Mark = [0xEF, 0xBB, 0xBF];
    private static readonly byte[] Utf16LittleEndianMark = [0xFF, 0xFE];
    private static readonly byte[] Utf16BigEndianMark = [0xFE, 0xFF];

    public static bool HasUtf16Mark(ReadOnlySpan<byte> bytes) =>
        bytes.StartsWith(Utf16LittleEndianMark) || bytes.StartsWith(Utf16BigEndianMark);

    /// <param name="bytes">The file content</param>
    /// <exception cref="AttachmentUnreadableException">The content is not text</exception>
    public static string Decode(byte[] bytes)
    {
        var text = DecodeBytes(bytes);
        foreach (var character in text)
        {
            if (char.IsControl(character) && character is not ('\t' or '\n' or '\r' or '\f'))
            {
                throw new AttachmentUnreadableException();
            }
        }

        return text;
    }

    private static string DecodeBytes(byte[] bytes)
    {
        try
        {
            if (bytes.AsSpan().StartsWith(Utf16LittleEndianMark))
            {
                return StrictUtf16LittleEndian.GetString(bytes, Utf16LittleEndianMark.Length, bytes.Length - Utf16LittleEndianMark.Length);
            }

            if (bytes.AsSpan().StartsWith(Utf16BigEndianMark))
            {
                return StrictUtf16BigEndian.GetString(bytes, Utf16BigEndianMark.Length, bytes.Length - Utf16BigEndianMark.Length);
            }
        }
        catch (DecoderFallbackException)
        {
            throw new AttachmentUnreadableException();
        }

        var start = bytes.AsSpan().StartsWith(Utf8Mark) ? Utf8Mark.Length : 0;
        try
        {
            return StrictUtf8.GetString(bytes, start, bytes.Length - start);
        }
        catch (DecoderFallbackException)
        {
            return CodePagesEncodingProvider.Instance.GetEncoding(WindowsLatinCodePage)!.GetString(bytes);
        }
    }
}
