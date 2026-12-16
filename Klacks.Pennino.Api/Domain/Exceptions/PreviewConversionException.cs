// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Exceptions;

/// <summary>
/// The preview of a document could not be made; the document itself stays valid and can still be downloaded.
/// </summary>
/// <param name="message">Why the conversion failed</param>
/// <param name="innerException">The underlying error, if any</param>
public sealed class PreviewConversionException(string message, Exception? innerException = null) : Exception(message, innerException);
