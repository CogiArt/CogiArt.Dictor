// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Resources;
using Microsoft.AspNetCore.Mvc;

namespace Klacks.Pennino.Api.Presentation.Errors;

/// <summary>
/// Turns an error code into the answer <c>{"code": "..."}</c> with its status: notFound 404, unknownTemplate and emptyText 400,
/// modelFailed 502, every other code 409.
/// </summary>
public static class ErrorResults
{
    /// <param name="code">One of the <see cref="ErrorCodes"/></param>
    public static ObjectResult From(string code) =>
        new(new ErrorResponse(code)) { StatusCode = StatusOf(code) };

    private static int StatusOf(string code) => code switch
    {
        ErrorCodes.NotFound => StatusCodes.Status404NotFound,
        ErrorCodes.UnknownTemplate or ErrorCodes.EmptyText => StatusCodes.Status400BadRequest,
        ErrorCodes.ModelFailed => StatusCodes.Status502BadGateway,
        _ => StatusCodes.Status409Conflict,
    };
}
