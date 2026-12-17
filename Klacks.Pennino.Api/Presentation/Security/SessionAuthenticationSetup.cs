// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Presentation.Constants;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Klacks.Pennino.Api.Presentation.Security;

/// <summary>
/// Registers the owner session: one cookie scheme (<c>pennino_session</c>, HttpOnly, SameSite=Strict, Path=/, Secure when the request is
/// https), protected by the application's Data Protection key ring, with <see cref="OwnerCookieEvents"/>. The cookie carries only the
/// random session id; the server-side session row decides about idle time, absolute limit and revocation. The cookie itself is
/// persistent for the absolute limit of <see cref="OwnerSessionDefaults.AbsoluteDays"/> days and never slides; its lifetime follows the
/// real clock. Every endpoint without <c>[AllowAnonymous]</c> requires the owner session (fallback policy); endpoints mapped with an
/// explicit authorization use the named policy <see cref="OwnerSessionPolicy.Name"/>, which pins the same scheme.
/// </summary>
public static class SessionAuthenticationSetup
{
    public static IServiceCollection AddPenninoSession(this IServiceCollection services)
    {
        services.AddScoped<OwnerCookieEvents>();
        services.AddScoped<OwnerSessionValidator>();
        services.AddScoped<OwnerSessionIssuer>();
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = SessionCookie.Name;
                options.Cookie.Path = SessionCookie.Path;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.Cookie.IsEssential = true;
                options.ExpireTimeSpan = TimeSpan.FromDays(OwnerSessionDefaults.AbsoluteDays);
                options.SlidingExpiration = false;
                options.EventsType = typeof(OwnerCookieEvents);
                options.TimeProvider = TimeProvider.System;
            });
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = OwnerSessionPolicy.Build();
            options.AddPolicy(OwnerSessionPolicy.Name, OwnerSessionPolicy.Build());
        });
        return services;
    }
}
