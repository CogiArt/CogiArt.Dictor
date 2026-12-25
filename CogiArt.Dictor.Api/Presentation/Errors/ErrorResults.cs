// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Auth;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Resources;
using Microsoft.AspNetCore.Mvc;

namespace CogiArt.Dictor.Api.Presentation.Errors;

/// <summary>
/// Turns an error code into the answer <c>{"code": "...", "reason": ...}</c> with its status: notFound 404, unknownTemplate,
/// emptyText, invalidBaseUrl, invalidModelName, unknownPreset, invalidLanguage, invalidCountry, placeholderValueInvalid and the attachment codes 400,
/// modelFailed 502, attachmentBusy 503 (all extraction slots taken; try again shortly), every other code
/// 409.
/// </summary>
public static class ErrorResults
{
    private const string OwnPageTitle = "This is done on Dictor's own page.";

    /// <param name="code">One of the <see cref="ErrorCodes"/></param>
    /// <param name="reason">The fixed detail of a modelFailed, the shown name of a refused attachment; null otherwise</param>
    public static ObjectResult From(string code, string? reason = null) =>
        new(new ErrorResponse(code, reason)) { StatusCode = StatusOf(code) };

    /// <summary>The answer to a step that is done on Dictor's own page: 403 with the header the shared page reads, as the library answers.</summary>
    /// <param name="http">The request</param>
    public static ObjectResult OwnPage(HttpContext http)
    {
        http.Response.Headers[KcFreshSignIn.HeaderName] = KcFreshSignIn.OwnPageValue;
        return new ObjectResult(new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = OwnPageTitle })
        {
            StatusCode = StatusCodes.Status403Forbidden,
        };
    }

    private static int StatusOf(string code) => code switch
    {
        ErrorCodes.NotFound => StatusCodes.Status404NotFound,
        ErrorCodes.UnknownTemplate or ErrorCodes.EmptyText or ErrorCodes.InvalidLanguage or ErrorCodes.InvalidCountry or ErrorCodes.AttachmentType
            or ErrorCodes.AttachmentTooLarge
            or ErrorCodes.TooManyAttachments or ErrorCodes.AttachmentUnreadable or ErrorCodes.AttachmentEmpty
            or ErrorCodes.AttachmentsNeedModel or ErrorCodes.PlaceholderValueInvalid => StatusCodes.Status400BadRequest,
        ErrorCodes.ModelFailed => StatusCodes.Status502BadGateway,
        ErrorCodes.AttachmentBusy => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status409Conflict,
    };
}
