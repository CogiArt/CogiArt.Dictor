// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.IO.Compression;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Exceptions;

namespace Klacks.Pennino.Api.Infrastructure.Attachments;

/// <summary>
/// A defensive check of a PDF before PdfPig reads it: every stream whose object names <c>/FlateDecode</c> and is not an image is
/// unpacked once while the real bytes are counted, and the file is refused as too large as soon as one of them passes
/// <see cref="AttachmentLimits.MaxPdfStreamBytes"/> (a compression bomb in a page or font stream). PdfPig itself has no such limit.
/// Images are skipped because text extraction does not decode them and a large picture is normal. A stream that does not unpack (other
/// filters first, damage) is left to PdfPig. The scan is heuristic (raw bytes, no full PDF parser): it bounds the common bomb, not every
/// encoding.
/// </summary>
internal static class PdfStreamCheck
{
    private const int DictionaryLookBehind = 4096;

    private static ReadOnlySpan<byte> StreamKeyword => "stream"u8;

    private static ReadOnlySpan<byte> EndStreamKeyword => "endstream"u8;

    private static ReadOnlySpan<byte> ObjectKeyword => "obj"u8;

    private static ReadOnlySpan<byte> FlateName => "/FlateDecode"u8;

    private static ReadOnlySpan<byte> ImageName => "/Image"u8;

    /// <param name="bytes">The PDF</param>
    public static void Check(byte[] bytes)
    {
        var position = 0;
        while (position < bytes.Length)
        {
            var found = bytes.AsSpan(position).IndexOf(StreamKeyword);
            if (found < 0)
            {
                return;
            }

            var keyword = position + found;
            position = keyword + StreamKeyword.Length;
            if (IsEndStream(bytes, keyword) || DataStart(bytes, position) is not { } dataStart)
            {
                continue;
            }

            var dataLength = bytes.AsSpan(dataStart).IndexOf(EndStreamKeyword);
            if (dataLength < 0)
            {
                return;
            }

            if (IsFlateNonImage(bytes, keyword))
            {
                Inflate(bytes, dataStart, dataLength);
            }

            position = dataStart + dataLength + EndStreamKeyword.Length;
        }
    }

    private static bool IsEndStream(byte[] bytes, int keyword)
    {
        var prefix = EndStreamKeyword.Length - StreamKeyword.Length;
        return keyword >= prefix && bytes.AsSpan(keyword - prefix).StartsWith(EndStreamKeyword);
    }

    private static int? DataStart(byte[] bytes, int afterKeyword)
    {
        if (afterKeyword < bytes.Length && bytes[afterKeyword] == '\n')
        {
            return afterKeyword + 1;
        }

        return afterKeyword + 1 < bytes.Length && bytes[afterKeyword] == '\r' && bytes[afterKeyword + 1] == '\n' ? afterKeyword + 2 : null;
    }

    private static bool IsFlateNonImage(byte[] bytes, int keyword)
    {
        var from = Math.Max(0, keyword - DictionaryLookBehind);
        var before = bytes.AsSpan(from, keyword - from);
        var objectStart = before.LastIndexOf(ObjectKeyword);
        var dictionary = objectStart < 0 ? before : before[objectStart..];
        return dictionary.IndexOf(FlateName) >= 0 && dictionary.IndexOf(ImageName) < 0;
    }

    private static void Inflate(byte[] bytes, int start, int length)
    {
        try
        {
            using var inflated = new CountingReadStream(
                new ZLibStream(new MemoryStream(bytes, start, length, writable: false), CompressionMode.Decompress),
                AttachmentLimits.MaxPdfStreamBytes);
            inflated.CopyTo(Stream.Null);
        }
        catch (InvalidDataException)
        {
        }
    }
}
