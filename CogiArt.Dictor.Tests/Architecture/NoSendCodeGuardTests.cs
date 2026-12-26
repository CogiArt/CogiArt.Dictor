// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Xml.Linq;
using Shouldly;

namespace CogiArt.Dictor.Tests.Architecture;

/// <summary>
/// Dictor never sends anything: no mail, chat or messenger code in the API source, and only allow-listed packages in the API project.
/// PdfPig (Apache-2.0, text extraction of PDF attachments, F2) was added on 2026-12-17 after its 0.1.16 assemblies were checked: no
/// reference to System.Net.Http, sockets, web requests or process start, no native runtime folder. The CogiArt.Common API library
/// (project reference, 2026-12-17) brings no package of its own beyond this list; its project file is checked against the same list.
/// ModelContextProtocol.AspNetCore 2.4.0 (Apache-2.0, checked in the nuspec license expression; the MCP interface for external AI
/// tools, owner decision D0 of 2026-12-17, same version as CogiArt.Auditus) was added on 2026-12-17. Unlike PdfPig its dependency
/// ModelContextProtocol.Core ships the MCP client side too: <c>McpClient</c>, <c>HttpClientTransport</c> (HTTP out) and
/// <c>StdioClientTransport</c> (starts a process). Dictor uses only the server side, so its own code must never name these client
/// types (second test), nor the SDK's <c>SendMessageAsync</c>/<c>SendNotificationAsync</c> (send tokens of the first test): a later
/// need for progress notifications is a guard decision, not a silent change of these lists. Three server-side files of the library's MCP
/// area are exempt by exact path: they name <c>McpClientAddress</c>, the client address the sign-in brake counts, not the SDK's client.
/// Since bae8ae1 the library has an McpClient area (an app as MCP client of other servers): its folder and the library files that
/// wire the area flag are exempt, because Dictor keeps that area off (<c>McpClientAreaOffTests</c>); Dictor's own files still may
/// never name the client side. Since f1e7fc9 <c>Mcp/KcMcpOptions.cs</c> names <c>McpClient.McpClientFieldLimits</c> only for the length
/// cap of the server version it reports; it opens no client, so it is exempt too. Since 7e96bb5 <c>Core/Outbound/KcAddressRanges.cs</c>
/// names <c>McpClient</c> only in a comment about the private address range; it opens no client, so it is exempt by exact path.
/// Since 505f9d7 <c>AppLink/KcAppLinkOptions.cs</c> names the McpClient area only in the text of a purpose check; it opens no client.
/// Since e8e54a6 <c>Mcp/Tokens/KcAppTokenCommandLine.cs</c> takes two exit codes from the McpClient area; it opens no client, so it is exempt too.
/// Microsoft.Extensions.Hosting.WindowsServices 10.0.16 (MIT, Windows service hosting for the installer, 2026-12-18, same version as
/// CogiArt.Auditus) depends only on Microsoft.Extensions.Hosting, Logging.EventLog and System.ServiceProcess.ServiceController: no network.
/// </summary>
[TestFixture]
public class NoSendCodeGuardTests
{
    private const string ApiProjectFile = "CogiArt.Dictor.Api.csproj";
    private const string CommonApiProjectFile = "CogiArt.Common.Api.csproj";
    private const string PackageReferenceElement = "PackageReference";
    private const string IncludeAttribute = "Include";
    private const string CommonApi = "../common/CogiArt.Common/CogiArt.Common.Api/";
    private const string CommonMcpAuth = CommonApi + "Mcp/Auth/";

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
        "SendNotification",
    ];

    private static readonly string[] ForbiddenMcpClientTokens =
    [
        "McpClient",
        "HttpClientTransport",
        "StdioClientTransport",
        "ModelContextProtocol.Client",
    ];

    private static readonly string[] ServerSideAddressFiles =
    [
        CommonMcpAuth + "McpClientAddress.cs",
        CommonMcpAuth + "McpFailureBrake.cs",
        CommonMcpAuth + "McpTokenAuthenticationHandler.cs",
    ];

    private static readonly string[] LibraryMcpClientAreaFiles =
    [
        CommonApi + "McpClient/",
        CommonApi + "AppLink/KcAppLinkOptions.cs",
        CommonApi + "Mcp/KcMcpOptions.cs",
        CommonApi + "Mcp/Tokens/KcAppTokenCommandLine.cs",
        CommonApi + "Auth/Maintenance/OwnerReset.cs",
        CommonApi + "Core/CogiArtCommonAreas.cs",
        CommonApi + "Core/CogiArtCommonModelBuilderExtensions.cs",
        CommonApi + "Core/CogiArtCommonModelCheck.cs",
        CommonApi + "Core/CogiArtCommonModelCheckService.cs",
        CommonApi + "Core/CogiArtCommonOptions.cs",
        CommonApi + "Core/CogiArtCommonServiceCollectionExtensions.cs",
        CommonApi + "Core/Outbound/KcAddressRanges.cs",
        CommonApi + "Hosting/KcKeyRingCheckSetup.cs",
        CommonApi + "Hosting/KcStoredSecretCheck.cs",
    ];

    /// <summary>What the library brings on its own, for passkeys; the app project names none of these.</summary>
    private static readonly string[] LibraryOnlyPackages = ["Fido2"];

    private static readonly string[] AllowedPackages =
    [
        "DocumentFormat.OpenXml",
        "EFCore.NamingConventions",
        "Microsoft.EntityFrameworkCore",
        "Microsoft.EntityFrameworkCore.Design",
        "Microsoft.EntityFrameworkCore.Relational",
        "ModelContextProtocol.AspNetCore",
        "Microsoft.Extensions.Hosting.WindowsServices",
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
    public void No_api_source_file_names_the_mcp_client_side_of_the_sdk()
    {
        SourceTokenScan.ScanApi(ForbiddenMcpClientTokens, [.. ServerSideAddressFiles, .. LibraryMcpClientAreaFiles]).ShouldBeEmpty();
    }

    [Test]
    public void The_listed_library_mcp_client_area_files_exist()
    {
        foreach (var file in LibraryMcpClientAreaFiles)
        {
            var path = Path.Combine(RepositoryPaths.ApiRoot(), file);
            (file.EndsWith('/') ? Directory.Exists(path) : File.Exists(path)).ShouldBeTrue(file);
        }
    }

    [TestCase("await using var client = await McpClient.CreateAsync(transport);", "McpClient")]
    [TestCase("var transport = new StdioClientTransport(options);", "StdioClientTransport")]
    [TestCase("var transport = new HttpClientTransport(options);", "HttpClientTransport")]
    [TestCase("using ModelContextProtocol.Client;", "ModelContextProtocol.Client")]
    public void The_guard_detects_the_mcp_client_side(string source, string expected)
    {
        SourceTokenScan.Find(source, "Presentation/Mcp/X.cs", ForbiddenMcpClientTokens, []).ShouldContain(expected);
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
    public void The_cogiart_common_api_library_brings_no_package_outside_the_allow_list()
    {
        var project = XDocument.Load(Path.Combine(RepositoryPaths.CommonApiRoot(), CommonApiProjectFile));

        var packages = project.Descendants(PackageReferenceElement)
            .Select(element => element.Attribute(IncludeAttribute)?.Value ?? string.Empty)
            .ToList();

        packages.ShouldNotBeEmpty();
        packages.ShouldBeSubsetOf([.. AllowedPackages, .. LibraryOnlyPackages]);
    }

    [TestCase("using var client = new SmtpClient();", "SmtpClient")]
    [TestCase("using MailKit.Net.Imap;", "MailKit")]
    [TestCase("await bot.SendMessage(chat, text);", "SendMessage")]
    [TestCase("const string M = \"sendMessage\";", "sendMessage")]
    [TestCase("using System.Net.Mail;", "System.Net.Mail")]
    [TestCase("await server.SendNotificationAsync(method, payload);", "SendNotification")]
    public void The_guard_detects_a_forbidden_token(string source, string expected)
    {
        FindForbiddenTokens(source).ShouldContain(expected);
    }

    private static IReadOnlyList<string> FindForbiddenTokens(string source) =>
        ForbiddenTokens.Where(token => source.Contains(token, StringComparison.Ordinal)).ToList();
}
