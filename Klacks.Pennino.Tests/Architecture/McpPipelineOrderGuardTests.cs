// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Shouldly;

namespace Klacks.Pennino.Tests.Architecture;

/// <summary>
/// Keeps the request pipeline in <c>Program.cs</c> in its order, each call exactly once: security headers, exception handler, the
/// forwarding of <c>localhost</c> to the one local address, the request guard (cross-site, header), the MCP gate (Origin 403, method
/// 405, size 413) before the UI files, so a GET on <c>/mcp</c> never gets the UI, and before the sign-in; then sign-in, authorization,
/// the rate limiter (it needs the principal) and the MCP endpoint. A source scan proven by bad samples.
/// </summary>
[TestFixture]
public class McpPipelineOrderGuardTests
{
    private const string ProgramFile = "Program.cs";
    private const int RequestGuardIndex = 3;
    private const int GateIndex = 4;
    private const int RateLimiterIndex = 8;

    private static readonly string[] OrderedCalls =
    [
        "app.UseMiddleware<SecurityHeadersMiddleware>();",
        "app.UseExceptionHandler();",
        "app.UseMiddleware<CanonicalLocalHostMiddleware>();",
        "app.UseMiddleware<RequestGuardMiddleware>();",
        "app.UseMiddleware<McpGateMiddleware>();",
        "app.UsePenninoUiFiles(",
        "app.UseAuthentication();",
        "app.UseAuthorization();",
        "app.UseRateLimiter();",
        "app.MapPenninoMcp();",
    ];

    [Test]
    public void Program_runs_guard_gate_ui_files_sign_in_authorization_limiter_and_the_endpoint_in_this_order()
    {
        Violations(File.ReadAllText(Path.Combine(RepositoryPaths.ApiRoot(), ProgramFile))).ShouldBeEmpty();
    }

    [Test]
    public void The_guard_detects_the_gate_after_the_ui_files()
    {
        Violations(string.Join('\n', Swapped(GateIndex, GateIndex + 1))).ShouldNotBeEmpty();
    }

    [Test]
    public void The_guard_detects_the_gate_before_the_request_guard()
    {
        Violations(string.Join('\n', Swapped(RequestGuardIndex, GateIndex))).ShouldNotBeEmpty();
    }

    [Test]
    public void The_guard_detects_the_rate_limiter_before_the_authorization()
    {
        Violations(string.Join('\n', Swapped(RateLimiterIndex - 1, RateLimiterIndex))).ShouldNotBeEmpty();
    }

    [Test]
    public void The_guard_detects_a_missing_or_doubled_call()
    {
        Violations(string.Join('\n', OrderedCalls.Where(call => call != OrderedCalls[GateIndex]))).ShouldNotBeEmpty();
        Violations(string.Join('\n', OrderedCalls.Append(OrderedCalls[GateIndex]))).ShouldNotBeEmpty();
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
