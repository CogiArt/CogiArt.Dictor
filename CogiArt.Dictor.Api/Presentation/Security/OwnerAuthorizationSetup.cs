// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Microsoft.AspNetCore.Authorization;

namespace CogiArt.Dictor.Api.Presentation.Security;

/// <summary>
/// Registers the authorization of the owner session: every endpoint without <c>[AllowAnonymous]</c> and without its own authorization
/// requires <see cref="OwnerSessionPolicy"/> (fallback policy, scheme pinned, recovery restriction included); the library areas name the
/// same policy. The cookie scheme itself, the session rows, the sign-in and the brake come from the Auth area of CogiArt.Common.
/// </summary>
public static class OwnerAuthorizationSetup
{
    /// <param name="services">The application's services</param>
    public static IServiceCollection AddDictorOwnerAuthorization(this IServiceCollection services)
    {
        services.AddSingleton<IAuthorizationHandler, UnrestrictedOwnerSessionHandler>();
        var policy = OwnerSessionPolicy.Build();
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = policy;
            options.AddPolicy(OwnerSessionPolicy.Name, policy);
        });
        return services;
    }
}
