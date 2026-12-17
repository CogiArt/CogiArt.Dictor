// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Exceptions;

namespace Klacks.Pennino.Api.Infrastructure.Attachments;

/// <summary>
/// A read-only stream over another one that counts the bytes really read and refuses (as too large) as soon as they pass a limit,
/// whatever size the source declared. Used to unpack zip entries and PDF streams without trusting their headers.
/// </summary>
/// <param name="inner">The stream to read from; disposed with this one</param>
/// <param name="limit">The most bytes allowed</param>
internal sealed class CountingReadStream(Stream inner, long limit) : Stream
{
    public long BytesRead { get; private set; }

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => BytesRead;
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));

    public override int Read(Span<byte> buffer) => Count(inner.Read(buffer));

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            inner.Dispose();
        }

        base.Dispose(disposing);
    }

    private int Count(int read)
    {
        BytesRead += read;
        if (BytesRead > limit)
        {
            throw new AttachmentUnreadableException(tooLarge: true);
        }

        return read;
    }
}
