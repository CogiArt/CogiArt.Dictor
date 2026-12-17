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
/// The MCP access tokens of external AI tools (owner session required, an MCP token is never accepted here; writes need the request
/// header): list, create (201 with the token string once; labelInvalid 400, tooManyTokens 409) and revoke (204, also when revoked
/// before; 404 unknown). A body over <see cref="SessionRequestLimits.MaxBodyBytes"/> is refused before it is read.
/// </summary>
/// <param name="mediator">Dispatches the commands and the query</param>
[ApiController]
[RequestSizeLimit(SessionRequestLimits.MaxBodyBytes)]
[Route("api/mcp/tokens")]
public sealed class McpTokensController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<McpTokenSummary>> List(CancellationToken cancellationToken) =>
        mediator.Send(new ListMcpTokensQuery(), cancellationToken);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] McpTokenInput input, CancellationToken cancellationToken)
    {
        var outcome = await mediator.Send(new CreateMcpTokenCommand(input.Label, input.Visibility), cancellationToken);
        return outcome.Succeeded
            ? StatusCode(StatusCodes.Status201Created, outcome.Value)
            : ErrorResults.From(outcome.ErrorCode!);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken cancellationToken) =>
        await mediator.Send(new RevokeMcpTokenCommand(id), cancellationToken) ? NoContent() : NotFound();
}
