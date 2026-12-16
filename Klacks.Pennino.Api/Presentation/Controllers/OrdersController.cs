// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;
using Klacks.Pennino.Api.Presentation.Constants;
using Klacks.Pennino.Api.Presentation.Requests;
using Klacks.Pennino.Api.Presentation.Errors;
using Microsoft.AspNetCore.Mvc;

namespace Klacks.Pennino.Api.Presentation.Controllers;

/// <summary>
/// Orders (owner session required; writes need the request header): list, detail, create (answers the first draft, 201) and
/// revise (a new round with a new draft, 201). A refused request answers <c>{"code": "..."}</c>.
/// </summary>
/// <param name="mediator">Dispatches the commands and queries</param>
[ApiController]
[RequestSizeLimit(OrderRequestLimits.MaxBodyBytes)]
[Route("api/orders")]
public sealed class OrdersController(IMediator mediator) : ControllerBase
{
    private const string DraftPathPrefix = "/api/drafts/";

    [HttpGet]
    public Task<IReadOnlyList<OrderSummaryResponse>> List(CancellationToken cancellationToken) =>
        mediator.Send(new GetOrdersQuery(), cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDetailResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        await mediator.Send(new GetOrderQuery(id), cancellationToken) is { } order ? order : NotFound();

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderInput input, CancellationToken cancellationToken)
    {
        var fields = new OrderLetterFields(
            input.Subject ?? string.Empty,
            input.Sender ?? string.Empty,
            input.Recipient ?? string.Empty,
            input.Place ?? string.Empty,
            input.Salutation ?? string.Empty,
            input.Closing ?? string.Empty,
            input.Signature ?? string.Empty);
        var outcome = await mediator.Send(
            new CreateOrderCommand(input.TemplateKey ?? string.Empty, fields, input.UseModel, input.Text ?? string.Empty),
            cancellationToken);
        return ToCreated(outcome);
    }

    [HttpPost("{id:guid}/messages")]
    public async Task<IActionResult> Revise(Guid id, [FromBody] ReviseOrderInput input, CancellationToken cancellationToken)
    {
        var outcome = await mediator.Send(
            new ReviseOrderCommand(
                id,
                input.Text ?? string.Empty,
                input.Subject,
                input.Sender,
                input.Recipient,
                input.Place,
                input.Salutation,
                input.Closing,
                input.Signature,
                input.UseModel),
            cancellationToken);
        return ToCreated(outcome);
    }

    private IActionResult ToCreated(Outcome<DraftResponse> outcome) =>
        outcome.Succeeded ? Created(DraftPathPrefix + outcome.Value!.Id, outcome.Value) : ErrorResults.From(outcome.ErrorCode!, outcome.Reason);
}
