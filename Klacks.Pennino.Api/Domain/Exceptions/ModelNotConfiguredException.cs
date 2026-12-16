// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Exceptions;

/// <summary>
/// An order asks for the model, but no model is configured.
/// </summary>
public sealed class ModelNotConfiguredException() : Exception("No model is configured.");
