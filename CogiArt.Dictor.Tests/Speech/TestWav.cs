// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Buffers.Binary;
using System.Text;

namespace CogiArt.Dictor.Tests.Speech;

/// <summary>
/// Builds a silent PCM WAV (mono, 16 bit) as the speech endpoint takes it.
/// </summary>
internal static class TestWav
{
    private const int SampleRate = 16000;
    private const short Channels = 1;
    private const short BitsPerSample = 16;
    private const short PcmFormat = 1;
    private const int HeaderBytes = 44;
    private const int FmtChunkBytes = 16;
    private const int BytesPerSample = 2;

    /// <param name="milliseconds">The length of the silence</param>
    internal static byte[] Silence(int milliseconds = 500)
    {
        var dataBytes = SampleRate * milliseconds / 1000 * BytesPerSample;
        var wav = new byte[HeaderBytes + dataBytes];
        var span = wav.AsSpan();
        Encoding.ASCII.GetBytes("RIFF").CopyTo(span);
        BinaryPrimitives.WriteInt32LittleEndian(span[4..], HeaderBytes - 8 + dataBytes);
        Encoding.ASCII.GetBytes("WAVEfmt ").CopyTo(span[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[16..], FmtChunkBytes);
        BinaryPrimitives.WriteInt16LittleEndian(span[20..], PcmFormat);
        BinaryPrimitives.WriteInt16LittleEndian(span[22..], Channels);
        BinaryPrimitives.WriteInt32LittleEndian(span[24..], SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(span[28..], SampleRate * BytesPerSample);
        BinaryPrimitives.WriteInt16LittleEndian(span[32..], Channels * BytesPerSample);
        BinaryPrimitives.WriteInt16LittleEndian(span[34..], BitsPerSample);
        Encoding.ASCII.GetBytes("data").CopyTo(span[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[40..], dataBytes);
        return wav;
    }
}
