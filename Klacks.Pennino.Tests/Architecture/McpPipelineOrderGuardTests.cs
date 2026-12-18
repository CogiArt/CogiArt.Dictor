// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Shouldly;

namespace Klacks.Pennino.Tests.Architecture;

/// <summary>
/// Keeps the request pipeline in <c>Program.cs</c> in its order, each call exactly once: security headers, exception handler, the
/// forwarding of <c>localhost</c> to the one local address, the request guard (cross-site, header), the UI files, sign-in, authorization
/// and the MCP area of Klacks.Common. The area's own gate (Origin 403, size 413, call limits 429) runs inside its endpoint and its
/// pre-sign-in brake inside the token scheme, so they need no middleware here; its 405 endpoint answers the other methods on the route.
/// A source scan proven by bad samples.
/// </summary>
[TestFixture]
public class McpPipelineOrderGuardTests
{
    private const string ProgramFile = "Program.cs";
    private const int RequestGuardIndex = 3;
    private const int UiFilesIndex = 4;
    private const int AuthorizationIndex = 6;

    private static readonly string[] OrderedCalls =
    [
        "app.UseMiddleware<SecurityHeadersMiddleware>();",
        "app.UseExceptionHandler();",
        "app.UseMiddleware<CanonicalLocalHostMiddleware>();",
        "app.UseMiddleware<RequestGuardMiddleware>();",
        "app.UsePenninoUiFiles(",
        "app.UseAuthentication();",
        "app.UseAuthorization();",
        "app.MapPenninoMcp();",
    ];

    [Test]
    public void Program_runs_guard_ui_files_sign_in_authorization_and_the_mcp_area_in_this_order()
    {
        Violations(File.ReadAllText(Path.Combine(RepositoryPaths.ApiRoot(), ProgramFile))).ShouldBeEmpty();
    }

    [Test]
    public void The_guard_detects_the_ui_files_before_the_request_guard()
    {
        Violations(string.Join('\n', Swapped(RequestGuardIndex, UiFilesIndex))).ShouldNotBeEmpty();
    }

    [Test]
    public void The_guard_detects_the_mcp_area_before_the_authorization()
    {
        Violations(string.Join('\n', Swapped(AuthorizationIndex, AuthorizationIndex + 1))).ShouldNotBeEmpty();
    }

    [Test]
    public void The_guard_detects_a_missing_or_doubled_call()
    {
        Violations(string.Join('\n', OrderedCalls.Where(call => call != OrderedCalls[RequestGuardIndex]))).ShouldNotBeEmpty();
        Violations(string.Join('\n', OrderedCalls.Append(OrderedCalls[RequestGuardIndex]))).ShouldNotBeEmpty();
    }

    private static string[] Swapped(int first, int second)
    {
        var calls = OrderedCalls.ToArray();
        (calls[first], calls[second]) = (calls[second], calls[first]);
        return calls;
    }

    private static List<string> Violations(string source)
    {
        var violations = new List<string>();
        var previous = -1;
        foreach (var call in OrderedCalls)
        {
            var first = source.IndexOf(call, StringComparison.Ordinal);
            if (first < 0)
            {
                violations.Add($"missing: {call}");
                continue;
            }

            if (source.IndexOf(call, first + call.Length, StringComparison.Ordinal) >= 0)
            {
                violations.Add($"more than once: {call}");
            }

            if (first < previous)
            {
                violations.Add($"out of order: {call}");
            }

            previous = first;
        }

        return violations;
    }
}
