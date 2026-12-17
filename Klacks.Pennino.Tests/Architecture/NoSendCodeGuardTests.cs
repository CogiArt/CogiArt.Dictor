// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Xml.Linq;
using Shouldly;

namespace Klacks.Pennino.Tests.Architecture;

/// <summary>
/// Pennino never sends anything: no mail, chat or messenger code in the API source, and only allow-listed packages in the API project.
/// PdfPig (Apache-2.0, text extraction of PDF attachments, F2) was added on 2026-12-17 after its 0.1.16 assemblies were checked: no
/// reference to System.Net.Http, sockets, web requests or process start, no native runtime folder. The Klacks.Common API library
/// (project reference, 2026-12-17) brings no package of its own beyond this list; its project file is checked against the same list.
/// </summary>
[TestFixture]
public class NoSendCodeGuardTests
{
    private const string ApiProjectFile = "Klacks.Pennino.Api.csproj";
    private const string CommonApiProjectFile = "Klacks.Common.Api.csproj";
    private const string PackageReferenceElement = "PackageReference";
    private const string IncludeAttribute = "Include";

    private static readonly string[] ForbiddenTokens =
    [
        "SmtpClient",
        "MailKit",
        "ImapClient",
        "SendMessage",
        "sendMessage",
        "WTelegram",
        "SlackNet",
        "System.Net.Mail",
    ];

    private static readonly string[] AllowedPackages =
    [
        "DocumentFormat.OpenXml",
        "EFCore.NamingConventions",
        "Microsoft.EntityFrameworkCore",
        "Microsoft.EntityFrameworkCore.Design",
        "Microsoft.EntityFrameworkCore.Relational",
        "Npgsql.EntityFrameworkCore.PostgreSQL",
        "PdfPig",
    ];

    [Test]
    public void No_api_source_file_references_send_code()
    {
        var offenders = RepositoryPaths.ApiSourceFiles()
            .SelectMany(path => FindForbiddenTokens(File.ReadAllText(path)).Select(token => $"{RepositoryPaths.Relative(path)}: {token}"))
            .ToList();

        offenders.ShouldBeEmpty();
    }

    [Test]
    public void The_api_project_references_only_allow_listed_packages()
    {
        var project = XDocument.Load(Path.Combine(RepositoryPaths.ApiRoot(), ApiProjectFile));

        var packages = project.Descendants(PackageReferenceElement)
            .Select(element => element.Attribute(IncludeAttribute)?.Value ?? string.Empty)
            .ToList();

        packages.ShouldBe(AllowedPackages, ignoreOrder: true);
    }

    [Test]
    public void The_klacks_common_api_library_brings_no_package_outside_the_allow_list()
    {
        var project = XDocument.Load(Path.Combine(RepositoryPaths.CommonApiRoot(), CommonApiProjectFile));

        var packages = project.Descendants(PackageReferenceElement)
            .Select(element => element.Attribute(IncludeAttribute)?.Value ?? string.Empty)
            .ToList();

        packages.ShouldNotBeEmpty();
        packages.ShouldBeSubsetOf(AllowedPackages);
    }

    [TestCase("using var client = new SmtpClient();", "SmtpClient")]
    [TestCase("using MailKit.Net.Imap;", "MailKit")]
    [TestCase("await bot.SendMessage(chat, text);", "SendMessage")]
    [TestCase("const string M = \"sendMessage\";", "sendMessage")]
    [TestCase("using System.Net.Mail;", "System.Net.Mail")]
    public void The_guard_detects_a_forbidden_token(string source, string expected)
    {
        FindForbiddenTokens(source).ShouldContain(expected);
    }

    private static IReadOnlyList<string> FindForbiddenTokens(string source) =>
        ForbiddenTokens.Where(token => source.Contains(token, StringComparison.Ordinal)).ToList();
}
