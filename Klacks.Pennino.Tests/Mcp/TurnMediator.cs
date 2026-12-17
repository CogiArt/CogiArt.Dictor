// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Tests.Mcp;

/// <summary>
/// A mediator for unit tests that answers every request with a finished round carrying a draft with the given body.
/// </summary>
/// <param name="turn">The round every request answers</param>
internal sealed class TurnMediator(OrderTurnResponse turn) : IMediator
{
    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
        Task.FromResult((TResponse)(object)Outcome<OrderTurnResponse>.Ok(turn));
}
