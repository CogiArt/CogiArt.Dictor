// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Microsoft.AspNetCore.Mvc.Filters;

namespace CogiArt.Dictor.Api.Presentation.Filters;

/// <summary>
/// Reads the form of a multipart request before model binding. Model binding would turn a body over the request size limit into a
/// 400 validation answer; read here, the server's own refusal reaches the exception handler, which answers its status (413).
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ReadFormFirstAttribute : Attribute, IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        if (context.HttpContext.Request.HasFormContentType)
        {
            await context.HttpContext.Request.ReadFormAsync(context.HttpContext.RequestAborted);
        }

        await next();
    }
}
