// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Mediator;
using Klacks.Pennino.Tests.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Klacks.Pennino.Tests.Mcp;

/// <summary>
/// The writing jobs of the MCP tools without a server: the bounded wait answers working while a job runs and done after it, a second
/// job of a token is busy with the running job's id, the process limit holds across tokens, the budget gives writeLimit, a job is
/// found only by its own token and only for the retention time, an exception ends a job with the code failed, the application's
/// shutdown cancels a running job, and cancelling a token's jobs (after a revocation) stops only that token's running job and leaves a
/// finished job untouched.
/// </summary>
[TestFixture]
public class McpWritingJobsTests
{
    private static readonly Guid FirstToken = Guid.NewGuid();
    private static readonly Guid SecondToken = Guid.NewGuid();
    private static readonly Guid ThirdToken = Guid.NewGuid();

    private ManualClock _clock = null!;
    private StoppableLifetime _lifetime = null!;
    private ServiceProvider _services = null!;

    [SetUp]
    public void SetUp()
    {
        _clock = new ManualClock();
        _lifetime = new StoppableLifetime();
        _services = new ServiceCollection()
            .AddSingleton<IMediator, UnusedMediator>()
            .AddScoped<McpDraftGateway>()
            .BuildServiceProvider();
    }

    [TearDown]
    public void TearDown() => _services.Dispose();

    [Test]
    public async Task A_running_job_answers_working_and_a_finished_one_done()
    {
        var jobs = Jobs(TimeSpan.FromMilliseconds(50));
        var gate = new TaskCompletionSource<Outcome<OrderTurnResponse>>();

        var job = jobs.TryStart(FirstToken, (_, _) => gate.Task).Job!;
        (await jobs.WaitAsync(job, CancellationToken.None)).ShouldBeFalse();
        gate.SetResult(Outcome<OrderTurnResponse>.Ok(Turn()));

        (await jobs.WaitAsync(job, CancellationToken.None)).ShouldBeTrue();
        (await job.Completion).Succeeded.ShouldBeTrue();
    }

    [Test]
    public void A_second_job_of_a_token_is_busy_and_the_process_holds_two()
    {
        var jobs = Jobs();
        var never = new TaskCompletionSource<Outcome<OrderTurnResponse>>();

        var first = jobs.TryStart(FirstToken, (_, _) => never.Task);
        var again = jobs.TryStart(FirstToken, (_, _) => never.Task);
        jobs.TryStart(SecondToken, (_, _) => never.Task).Job.ShouldNotBeNull();
        var third = jobs.TryStart(ThirdToken, (_, _) => never.Task);

        again.ErrorCode.ShouldBe(McpErrorCodes.Busy);
        again.RunningJobId.ShouldBe(first.Job!.Id);
        third.ErrorCode.ShouldBe(McpErrorCodes.Busy);
        third.RunningJobId.ShouldBeNull();
    }

    [Test]
    public async Task The_budget_of_a_token_gives_writeLimit_until_the_window_has_passed()
    {
        var limits = new McpWritingLimits(TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(30), 2, TimeSpan.FromHours(1), 1, 2);
        var jobs = Jobs(limits: limits);

        for (var call = 0; call < 2; call++)
        {
            await jobs.TryStart(FirstToken, (_, _) => Task.FromResult(Outcome<OrderTurnResponse>.Ok(Turn()))).Job!.Completion;
        }

        jobs.TryStart(FirstToken, (_, _) => Task.FromResult(Outcome<OrderTurnResponse>.Ok(Turn()))).ErrorCode.ShouldBe(McpErrorCodes.WriteLimit);
        jobs.TryStart(SecondToken, (_, _) => Task.FromResult(Outcome<OrderTurnResponse>.Ok(Turn()))).Job.ShouldNotBeNull();
        _clock.Advance(TimeSpan.FromHours(1));
        jobs.TryStart(FirstToken, (_, _) => Task.FromResult(Outcome<OrderTurnResponse>.Ok(Turn()))).Job.ShouldNotBeNull();
    }

    [Test]
    public async Task A_job_is_found_only_by_its_token_and_only_for_the_retention_time()
    {
        var jobs = Jobs();
        var job = jobs.TryStart(FirstToken, (_, _) => Task.FromResult(Outcome<OrderTurnResponse>.Ok(Turn()))).Job!;
        await job.Completion;

        jobs.Find(FirstToken, job.Id).ShouldBe(job);
        jobs.Find(SecondToken, job.Id).ShouldBeNull();
        jobs.Find(FirstToken, Guid.NewGuid()).ShouldBeNull();
        _clock.Advance(McpWritingLimits.Default.Retention);
        jobs.Find(FirstToken, job.Id).ShouldBeNull();
    }

    [Test]
    public async Task An_exception_ends_the_job_with_failed_and_the_gateway_comes_from_its_own_scope()
    {
        var jobs = Jobs();
        McpDraftGateway? seen = null;

        var job = jobs.TryStart(FirstToken, (gateway, _) =>
        {
            seen = gateway;
            throw new InvalidOperationException("secret text that must not be shown");
        }).Job!;
        var outcome = await job.Completion;

        outcome.ErrorCode.ShouldBe(McpErrorCodes.Failed);
        outcome.Reason.ShouldBeNull();
        seen.ShouldNotBeNull();
    }

    [Test]
    public async Task The_shutdown_cancels_a_running_job()
    {
        var jobs = Jobs();
        var job = jobs.TryStart(FirstToken, async (_, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return Outcome<OrderTurnResponse>.Ok(Turn());
        }).Job!;

        _lifetime.StopApplication();

        (await job.Completion).ErrorCode.ShouldBe(McpErrorCodes.Failed);
    }

    [Test]
    public async Task Cancelling_a_tokens_jobs_stops_its_running_job_only()
    {
        var jobs = Jobs();
        var finished = jobs.TryStart(SecondToken, (_, _) => Task.FromResult(Outcome<OrderTurnResponse>.Ok(Turn()))).Job!;
        await finished.Completion;
        var other = new TaskCompletionSource<Outcome<OrderTurnResponse>>();
        var running = jobs.TryStart(FirstToken, async (_, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return Outcome<OrderTurnResponse>.Ok(Turn());
        }).Job!;
        var untouched = jobs.TryStart(SecondToken, (_, token) => other.Task.WaitAsync(token)).Job!;

        jobs.CancelFor(FirstToken);
        finished.Cancel();

        (await running.Completion).ErrorCode.ShouldBe(McpErrorCodes.Failed);
        (await finished.Completion).Succeeded.ShouldBeTrue();
        other.SetResult(Outcome<OrderTurnResponse>.Ok(Turn()));
        (await untouched.Completion).Succeeded.ShouldBeTrue();
    }

    private McpWritingJobs Jobs(TimeSpan? wait = null, McpWritingLimits? limits = null)
    {
        var used = limits ?? McpWritingLimits.Default with { Wait = wait ?? TimeSpan.FromMilliseconds(50) };
        return new McpWritingJobs(
            _services.GetRequiredService<IServiceScopeFactory>(),
            new McpWriteBudget(used, _clock),
            used,
            _clock,
            _lifetime,
            NullLogger<McpWritingJobs>.Instance);
    }

    private static OrderTurnResponse Turn() => new(Guid.NewGuid(), OrderState.Open, 1, null, null, []);
}
