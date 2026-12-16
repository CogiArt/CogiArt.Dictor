// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Removes the model setting with its key; orders are then written verbatim only.
/// </summary>
public sealed record DeleteLlmSettingsCommand : IRequest<LlmSettingsResponse>;
