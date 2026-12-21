// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Reflection;
using CogiArt.Dictor.Api.Application.Handlers;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Services;
using Shouldly;

namespace CogiArt.Dictor.Tests.Architecture;

/// <summary>
/// Only the release command handler may reach the release service, and only the release service may reach the filer. No composer
/// and no LLM or MCP code names either of them, so neither a model answer nor an external AI tool can ever release or file a letter.
/// </summary>
[TestFixture]
public class ReleaseAccessGuardTests
{
    private static readonly string[] ReleaseTokens = [nameof(IDraftReleaseService), nameof(IFilingWriter), "DraftReleaseService", "FilingWriter"];

    private static readonly string[] AllowedFiles =
    [
        "Application/Interfaces/IDraftReleaseService.cs",
        "Application/Interfaces/IFilingWriter.cs",
        "Application/Services/DraftReleaseService.cs",
        "Application/Handlers/ReleaseDraftCommandHandler.cs",
        "Infrastructure/Repositories/FilingWriter.cs",
        "Infrastructure/Repositories/OrderServicesSetup.cs",
    ];

    [Test]
    public void Only_the_release_command_handler_takes_the_release_service()
    {
        ConsumersOf(typeof(IDraftReleaseService)).ShouldBe([typeof(ReleaseDraftCommandHandler)]);
    }

    [Test]
    public void Only_the_release_service_takes_the_filer()
    {
        ConsumersOf(typeof(IFilingWriter)).ShouldBe([typeof(DraftReleaseService)]);
    }

    [Test]
    public void No_other_api_file_names_the_release_service_or_the_filer()
    {
        SourceTokenScan.ScanApi(ReleaseTokens, AllowedFiles).ShouldBeEmpty();
    }

    [Test]
    public void No_composer_or_llm_file_is_on_the_allow_list()
    {
        AllowedFiles.ShouldAllBe(path => !path.Contains("Composer", StringComparison.Ordinal) && !path.Contains("/Llm/", StringComparison.Ordinal));
    }

    [Test]
    public void No_mcp_file_is_on_the_allow_list()
    {
        AllowedFiles.ShouldAllBe(path => !path.Contains("/Mcp/", StringComparison.Ordinal));
    }

    [Test]
    public void The_scan_detects_the_release_service_in_a_composer()
    {
        SourceTokenScan.Find("public LlmComposer(IDraftReleaseService releases)", "Infrastructure/Llm/LlmComposer.cs", ReleaseTokens, AllowedFiles)
            .ShouldContain(nameof(IDraftReleaseService));
    }

    private static List<Type> ConsumersOf(Type dependency) =>
        typeof(IDraftReleaseService).Assembly.GetTypes()
            .Where(type => type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Any(constructor => constructor.GetParameters().Any(parameter => parameter.ParameterType == dependency)))
            .ToList();
}
