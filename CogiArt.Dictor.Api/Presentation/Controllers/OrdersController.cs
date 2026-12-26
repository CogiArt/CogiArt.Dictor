// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net.Mime;
using CogiArt.Common.Api.Hosting;
using CogiArt.Dictor.Api.Application.Commands;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Queries;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;
using CogiArt.Dictor.Api.Presentation.Constants;
using CogiArt.Dictor.Api.Presentation.Errors;
using CogiArt.Dictor.Api.Presentation.Filters;
using CogiArt.Dictor.Api.Presentation.Requests;
using CogiArt.Dictor.Api.Presentation.Security;
using Microsoft.AspNetCore.Mvc;

namespace CogiArt.Dictor.Api.Presentation.Controllers;

/// <summary>
/// Free orders (owner session required; writes need the request header): list, detail, create and add the owner's next text. Create
/// and every further text answer 201 with the order's state and either Dictor's question or the new draft. Both take JSON (body up to
/// 256 KB) or <c>multipart/form-data</c> with attached files (body up to <see cref="AttachmentRequestLimits.MaxBodyBytes"/>, else 413). A
/// refused request answers <c>{"code": "..."}</c>. The consent that values typed in for placeholders go to the model is given on Dictor's
/// own page, or in its own confirmation for the next revision a page that shows several apps sends.
/// </summary>
/// <param name="mediator">Dispatches the commands and queries</param>
[ApiController]
[RequestSizeLimit(OrderRequestLimits.MaxBodyBytes)]
[Route("api/orders")]
public sealed class OrdersController(IMediator mediator, IConversationExpiry conversations) : ControllerBase
{
    private const string OrderPathPrefix = "/api/orders/";

    [HttpGet]
    [AllowRecoveryRestrictedSession]
    public Task<IReadOnlyList<OrderSummaryResponse>> List(CancellationToken cancellationToken) =>
        mediator.Send(new GetOrdersQuery(), cancellationToken);

    [HttpGet("{id:guid}")]
    [AllowRecoveryRestrictedSession]
    public async Task<ActionResult<OrderDetailResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        await mediator.Send(new GetOrderQuery(id), cancellationToken) is { } order ? order : NotFound();

    [HttpDelete("{id:guid}/conversation")]
    [KcWrite(KcWriteKind.Ordinary)]
    public async Task<IActionResult> DeleteConversation(Guid id, CancellationToken cancellationToken) =>
        await conversations.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpPost]
    [KcWrite(KcWriteKind.Ordinary)]
    [AllowRecoveryRestrictedSession]
    [Consumes(MediaTypeNames.Application.Json)]
    public async Task<IActionResult> Create([FromBody] CreateOrderInput input, CancellationToken cancellationToken) =>
        ToCreated(await mediator.Send(
            new CreateOrderCommand(input.Text ?? string.Empty, input.Verbatim, input.TemplateKey, []), cancellationToken));

    [HttpPost]
    [KcWrite(KcWriteKind.Ordinary)]
    [AllowRecoveryRestrictedSession]
    [Consumes(MediaTypeNames.Multipart.FormData)]
    [RequestSizeLimit(AttachmentRequestLimits.MaxBodyBytes)]
    [ReadFormFirst]
    public async Task<IActionResult> CreateWithAttachments([FromForm] CreateOrderForm input, CancellationToken cancellationToken)
    {
        var files = await FormAttachments.ReadAsync(input.Files, cancellationToken);
        if (!files.Succeeded)
        {
            return ErrorResults.From(files.ErrorCode!, files.Reason);
        }

        return ToCreated(await mediator.Send(
            new CreateOrderCommand(input.Text ?? string.Empty, input.Verbatim, input.TemplateKey, files.Value!), cancellationToken));
    }

    [HttpPost("{id:guid}/messages")]
    [KcWrite(KcWriteKind.Ordinary)]
    [AllowRecoveryRestrictedSession]
    [Consumes(MediaTypeNames.Application.Json)]
    public async Task<IActionResult> Revise(Guid id, [FromBody] ReviseOrderInput input, CancellationToken cancellationToken)
    {
        var elsewhere = input.ConfirmInsertedValues && KcOwnPage.IsElsewhere(HttpContext);
        return ToRevised(elsewhere, await mediator.Send(
            new ReviseOrderCommand(
                id, input.Text ?? string.Empty, [], ConfirmInsertedValues: input.ConfirmInsertedValues, NeedsGivenConsent: elsewhere),
            cancellationToken));
    }

    [HttpPost("{id:guid}/messages")]
    [KcWrite(KcWriteKind.Ordinary)]
    [AllowRecoveryRestrictedSession]
    [Consumes(MediaTypeNames.Multipart.FormData)]
    [RequestSizeLimit(AttachmentRequestLimits.MaxBodyBytes)]
    [ReadFormFirst]
    public async Task<IActionResult> ReviseWithAttachments(Guid id, [FromForm] ReviseOrderForm input, CancellationToken cancellationToken)
    {
        var elsewhere = input.ConfirmInsertedValues && KcOwnPage.IsElsewhere(HttpContext);
        var files = await FormAttachments.ReadAsync(input.Files, cancellationToken);
        if (!files.Succeeded)
        {
            return ErrorResults.From(files.ErrorCode!, files.Reason);
        }

        return ToRevised(elsewhere, await mediator.Send(
            new ReviseOrderCommand(
                id, input.Text ?? string.Empty, files.Value!, ConfirmInsertedValues: input.ConfirmInsertedValues, NeedsGivenConsent: elsewhere),
            cancellationToken));
    }

    private IActionResult ToRevised(bool elsewhere, Outcome<OrderTurnResponse> outcome) =>
        elsewhere && outcome.ErrorCode == ErrorCodes.InsertedValuesConfirm ? ErrorResults.OwnPage(HttpContext) : ToCreated(outcome);

    private IActionResult ToCreated(Outcome<OrderTurnResponse> outcome) =>
        outcome.Succeeded
            ? Created(OrderPathPrefix + outcome.Value!.OrderId, outcome.Value)
            : ErrorResults.From(outcome.ErrorCode!, outcome.Reason);
}
