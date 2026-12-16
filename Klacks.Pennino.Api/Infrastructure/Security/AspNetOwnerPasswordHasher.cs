// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Klacks.Pennino.Api.Infrastructure.Security;

/// <summary>
/// Owner password hashing with the ASP.NET Core <see cref="PasswordHasher{TUser}"/> of the shared framework (current format:
/// PBKDF2 with HMAC-SHA512, 100,000 iterations, random salt). The hasher does not read the user object; a fixed empty owner is passed.
/// </summary>
public sealed class AspNetOwnerPasswordHasher : IOwnerPasswordHasher
{
    private static readonly OwnerAccount HashSubject = new();

    private readonly PasswordHasher<OwnerAccount> _hasher = new(Options.Create(new PasswordHasherOptions()));

    public string Hash(string password) => _hasher.HashPassword(HashSubject, password);

    public OwnerPasswordCheck Verify(string passwordHash, string password)
    {
        try
        {
            return _hasher.VerifyHashedPassword(HashSubject, passwordHash, password) switch
            {
                PasswordVerificationResult.Success => OwnerPasswordCheck.Correct,
                PasswordVerificationResult.SuccessRehashNeeded => OwnerPasswordCheck.CorrectRehashNeeded,
                _ => OwnerPasswordCheck.Wrong,
            };
        }
        catch (FormatException)
        {
            return OwnerPasswordCheck.Wrong;
        }
    }
}
