// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Services;
using Shouldly;

namespace Klacks.Pennino.Tests.Application;

[TestFixture]
public class Sha256HexTests
{
    private const string AbcHash = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";

    [Test]
    public void The_hash_is_lower_case_hex()
    {
        Sha256Hex.Of("abc"u8.ToArray()).ShouldBe(AbcHash);
    }

    [TestCase(AbcHash, true)]
    [TestCase("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", true)]
    [TestCase(" " + AbcHash + " ", true)]
    [TestCase("ba7816bf", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void A_given_hash_matches_in_any_case_but_only_in_full(string? given, bool expected)
    {
        Sha256Hex.Matches(AbcHash, given).ShouldBe(expected);
    }
}
