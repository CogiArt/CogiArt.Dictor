// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Resources;
using Microsoft.AspNetCore.Mvc;

namespace Klacks.Pennino.Api.Presentation.Errors;

/// <summary>
/// Turns an error code into the answer <c>{"code": "...", "reason": ...}</c> with its status: notFound 404, unknownTemplate,
/// emptyText, invalidBaseUrl, invalidModelName, unknownPreset and invalidLanguage 400,
/// modelFailed 502, every other code 409.
/// </summary>
public static class ErrorResults
{
    /// <param name="code">One of the <see cref="ErrorCodes"/></param>
    /// <param name="reason">The fixed detail of a modelFailed; null otherwise</param>
    public static ObjectResult From(string code, string? reason = null) =>
        new(new ErrorResponse(code, reason)) { StatusCode = StatusOf(code) };

    private static int StatusOf(string code) => code switch
    {
        ErrorCodes.NotFound => StatusCodes.Status404NotFound,
        ErrorCodes.UnknownTemplate or ErrorCodes.EmptyText or ErrorCodes.InvalidBaseUrl or ErrorCodes.InvalidModelName
            or ErrorCodes.UnknownPreset or ErrorCodes.InvalidLanguage => StatusCodes.Status400BadRequest,
        ErrorCodes.ModelFailed => StatusCodes.Status502BadGateway,
        _ => StatusCodes.Status409Conflict,
    };
}
