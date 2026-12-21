// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Auth;
using CogiArt.Common.Api.Auth.Web;
using Microsoft.AspNetCore.Authorization;

namespace CogiArt.Dictor.Api.Presentation.Security;

/// <summary>
/// The recovery gate for Dictor's controllers (MVC runs no endpoint filters, so the library's gate does not reach them): a session the
/// Auth area marked as restricted (opened with a recovery code) fails the requirement on every route without
/// <see cref="AllowRecoveryRestrictedSessionAttribute"/> or the library's allow mark; the answer is 403 with
/// <see cref="KcRecoveryRestriction.HeaderName"/> = <see cref="KcRecoveryRestriction.HeaderValue"/>, as the library answers. A request
/// without a session of the Auth area passes the requirement; the policy's other requirements refuse it.
/// </summary>
public sealed class UnrestrictedOwnerSessionHandler : AuthorizationHandler<UnrestrictedOwnerSessionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, UnrestrictedOwnerSessionRequirement requirement)
    {
        if (context.Resource is not HttpContext http)
        {
            context.Fail();
            return Task.CompletedTask;
        }

        if (OwnerSessionFeature.Of(http) is { RecoveryRestricted: true } && !IsAllowed(http.GetEndpoint()))
        {
            http.Response.Headers[KcRecoveryRestriction.HeaderName] = KcRecoveryRestriction.HeaderValue;
            context.Fail();
            return Task.CompletedTask;
        }

        context.Succeed(requirement);
        return Task.CompletedTask;
    }

    private static bool IsAllowed(Endpoint? endpoint) =>
        endpoint?.Metadata.GetMetadata<AllowRecoveryRestrictedSessionAttribute>() is not null
        || endpoint?.Metadata.GetMetadata<KcRecoveryAllowedMetadata>() is not null;
}
