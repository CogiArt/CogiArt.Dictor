// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;
using Klacks.Pennino.Api.Presentation.Constants;
using Klacks.Pennino.Api.Presentation.Errors;
using Klacks.Pennino.Api.Presentation.Requests;
using Microsoft.AspNetCore.Mvc;

namespace Klacks.Pennino.Api.Presentation.Controllers;

/// <summary>
/// The model setting (owner session required; writes need the request header): read it (the key never, only whether one is
/// stored), save it (a missing key keeps the stored one, an empty key removes it), remove it, and test it with one tiny call that
/// answers ok or a fixed failure kind, never the provider's text.
/// </summary>
/// <param name="mediator">Dispatches the commands and the query</param>
[ApiController]
[RequestSizeLimit(SessionRequestLimits.MaxBodyBytes)]
[Route("api/settings/llm")]
public sealed class LlmSettingsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public Task<LlmSettingsResponse> Get(CancellationToken cancellationToken) =>
        mediator.Send(new GetLlmSettingsQuery(), cancellationToken);

    [HttpPut]
    public async Task<IActionResult> Save([FromBody] LlmSettingsInput input, CancellationToken cancellationToken)
    {
        var outcome = await mediator.Send(
            new SaveLlmSettingsCommand(input.Preset, input.BaseUrl, input.ModelName, input.ApiKey), cancellationToken);
        return outcome.Succeeded ? Ok(outcome.Value) : ErrorResults.From(outcome.ErrorCode!);
    }

    [HttpDelete]
    public Task<LlmSettingsResponse> Delete(CancellationToken cancellationToken) =>
        mediator.Send(new DeleteLlmSettingsCommand(), cancellationToken);

    [HttpPost("test")]
    public async Task<IActionResult> Test(CancellationToken cancellationToken)
    {
        var outcome = await mediator.Send(new TestLlmSettingsCommand(), cancellationToken);
        return outcome.Succeeded ? Ok(outcome.Value) : ErrorResults.From(outcome.ErrorCode!);
    }
}
