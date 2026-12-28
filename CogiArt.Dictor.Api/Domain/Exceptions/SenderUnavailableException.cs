// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Exceptions;

/// <summary>A letter whose sender or place came from the house would be made again without it.</summary>
public sealed class SenderUnavailableException : Exception;
