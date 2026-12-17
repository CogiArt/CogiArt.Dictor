// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The only MCP type that dispatches to the application: five methods, each sending one fixed request (create an order, revise an
/// order, list orders, read an order, read a draft). Nothing else of Pennino is reachable from MCP; a guard test pins this list, so a
/// tool can never release, file, discard, preview, download or change a setting.
/// </summary>
/// <param name="mediator">Dispatches the five requests</param>
public sealed class McpDraftGateway(IMediator mediator)
{
    /// <param name="instruction">The tool's instruction</param>
    /// <param name="verbatim">True to take the instruction as the finished text</param>
    /// <param name="templateKey">The preferred template; required for a verbatim order</param>
    /// <param name="via">The origin marker of the token</param>
    public Task<Outcome<OrderTurnResponse>> CreateAsync(
        string instruction, bool verbatim, string? templateKey, ToolOrigin via, CancellationToken cancellationToken) =>
        mediator.Send(new CreateOrderCommand(instruction, verbatim, templateKey, [], via), cancellationToken);

    /// <param name="orderId">The order</param>
    /// <param name="instruction">The tool's next text</param>
    /// <param name="via">The origin marker of the token</param>
    public Task<Outcome<OrderTurnResponse>> ReviseAsync(Guid orderId, string instruction, ToolOrigin via, CancellationToken cancellationToken) =>
        mediator.Send(new ReviseOrderCommand(orderId, instruction, [], via), cancellationToken);

    /// <param name="createdVia">Only orders created with this token; null for all</param>
    /// <param name="includeReleased">False to leave out released orders</param>
    /// <param name="limit">The most orders, newest first</param>
    public Task<IReadOnlyList<OrderSummaryResponse>> ListAsync(
        Guid? createdVia, bool includeReleased, int limit, CancellationToken cancellationToken) =>
        mediator.Send(new GetOrdersQuery(createdVia, includeReleased, limit), cancellationToken);

    /// <param name="orderId">The order</param>
    /// <param name="createdVia">Only an order created with this token; null for any</param>
    public Task<OrderDetailResponse?> GetOrderAsync(Guid orderId, Guid? createdVia, CancellationToken cancellationToken) =>
        mediator.Send(new GetOrderQuery(orderId, createdVia), cancellationToken);

    /// <param name="draftId">The draft</param>
    public Task<DraftResponse?> GetDraftAsync(Guid draftId, CancellationToken cancellationToken) =>
        mediator.Send(new GetDraftQuery(draftId), cancellationToken);
}
