// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Secrets;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// Keys stored before the switch to the LLM area of CogiArt.Common still open, and keys stored now open the old way: Dictor's former
/// secret protector protected with <c>CreateProtector("CogiArt.Dictor.Secrets.v1").Protect(text)</c> on Dictor's one Data Protection
/// registration (application name <c>CogiArt.Dictor</c>, its key ring). The library's protector, resolved from the running app,
/// opens such a value and its own values open that way, also through a provider built independently from the same key ring folder
/// and application name, so the library uses Dictor's registration and no key ring of its own.
/// </summary>
[TestFixture]
public class SecretPurposeTests
{
    private const string FormerPurpose = "CogiArt.Dictor.Secrets.v1";
    private const string FormerApplicationName = "CogiArt.Dictor";
    private const string Secret = "sk-cross-decrypt-test-0815";

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [Test]
    public void A_value_protected_the_former_way_opens_through_the_library_and_the_other_way_round()
    {
        using var factory = new DictorApiFactory();
        var former = factory.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector(FormerPurpose);
        var library = factory.Services.GetRequiredService<ISecretProtector>();

        var formerValue = former.Protect(Secret);
        var libraryValue = library.Protect(Secret);

        library.ShouldBeOfType<DataProtectionSecretProtector>();
        library.Unprotect(formerValue).ShouldBe(Secret);
        former.Unprotect(libraryValue).ShouldBe(Secret);

        var keyRing = new DirectoryInfo(Path.GetDirectoryName(factory.InstanceSecretPath)!);
        var independent = DataProtectionProvider.Create(keyRing, builder => builder.SetApplicationName(FormerApplicationName))
            .CreateProtector(FormerPurpose);
        independent.Unprotect(libraryValue).ShouldBe(Secret);
    }
}
