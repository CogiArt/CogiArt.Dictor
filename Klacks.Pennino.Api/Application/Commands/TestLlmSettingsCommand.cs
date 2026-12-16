// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Makes one tiny call to the configured model.
/// </summary>
public sealed record TestLlmSettingsCommand : IRequest<Outcome<LlmTestResponse>>;
