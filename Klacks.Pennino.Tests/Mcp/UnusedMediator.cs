// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Tests.Mcp;

/// <summary>
/// A mediator for unit tests whose work never dispatches; every call fails the test.
/// </summary>
internal sealed class UnusedMediator : IMediator
{
    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("The mediator is not used in this test.");
}
