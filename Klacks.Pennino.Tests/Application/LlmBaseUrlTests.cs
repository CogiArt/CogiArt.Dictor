// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Services;
using Shouldly;

namespace Klacks.Pennino.Tests.Application;

[TestFixture]
public class LlmBaseUrlTests
{
    [TestCase("https://api.deepseek.com", "https://api.deepseek.com/")]
    [TestCase("http://127.0.0.1:11434/v1", "http://127.0.0.1:11434/v1/")]
    [TestCase("http://localhost:1234/v1/", "http://localhost:1234/v1/")]
    [TestCase(" http://192.168.1.5:8080/v1 ", "http://192.168.1.5:8080/v1/")]
    public void Http_and_https_urls_also_local_ones_are_accepted_with_a_trailing_slash(string value, string expected)
    {
        LlmBaseUrl.TryNormalize(value, out var normalized).ShouldBeTrue();
        normalized.ShouldBe(expected);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("api.deepseek.com")]
    [TestCase("ftp://example.com/")]
    [TestCase("file:///C:/x")]
    [TestCase("https://user:pw@example.com/v1")]
    [TestCase("https://example.com/v1?key=1")]
    public void Other_urls_are_refused(string? value)
    {
        LlmBaseUrl.TryNormalize(value, out _).ShouldBeFalse();
    }
}
