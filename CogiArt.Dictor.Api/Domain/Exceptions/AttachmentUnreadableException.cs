// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Exceptions;

/// <summary>
/// An attachment of an allowed kind could not be read (damaged, encrypted, too slow, or unpacked beyond the limits).
/// </summary>
/// <param name="tooLarge">True when it was refused for its unpacked size, not for damage</param>
public sealed class AttachmentUnreadableException(bool tooLarge = false) : Exception("The attachment could not be read.")
{
    public bool TooLarge { get; } = tooLarge;
}
