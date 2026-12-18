// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Files;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Klacks.Pennino.Tests.Files;

[TestFixture]
public class LocalFileStoreTests
{
    private string _root = null!;
    private LocalFileStore _store = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), $"pennino-store-tests-{Guid.NewGuid():N}");
        _store = new LocalFileStore(Options.Create(new FileStoreSettings { Root = _root }));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Test]
    public async Task Stored_bytes_are_read_back_unchanged_and_can_be_deleted()
    {
        byte[] bytes = [1, 2, 3, 4];

        var key = await _store.SaveAsync(bytes, ".docx", CancellationToken.None);
        var read = await _store.ReadAsync(key, CancellationToken.None);
        _store.Delete(key);

        key.ShouldMatch("^[0-9a-f]{32}\\.docx$");
        read.ShouldBe(bytes);
        File.Exists(Path.Combine(_root, key)).ShouldBeFalse();
        Directory.GetFiles(_root).ShouldBeEmpty();
    }

    [TestCase("..\\secret.docx")]
    [TestCase("../00000000000000000000000000000000.docx")]
    [TestCase("C:\\Windows\\win.ini")]
    [TestCase("00000000000000000000000000000000.exe")]
    public async Task A_key_the_store_did_not_make_is_refused(string key)
    {
        await Should.ThrowAsync<ArgumentException>(() => _store.ReadAsync(key, CancellationToken.None));
        Should.Throw<ArgumentException>(() => _store.Delete(key));
    }

    [Test]
    public async Task Only_word_and_pdf_files_are_stored()
    {
        await Should.ThrowAsync<ArgumentException>(() => _store.SaveAsync([1], ".exe", CancellationToken.None));
        await Should.ThrowAsync<ArgumentException>(() => _store.SaveAsync([1], ".pptm", CancellationToken.None));
    }

    [Test]
    public async Task A_powerpoint_deck_is_stored_under_a_pptx_key_and_read_back()
    {
        var key = await _store.SaveAsync([7, 8, 9], ".pptx", CancellationToken.None);

        key.ShouldMatch("^[0-9a-f]{32}\\.pptx$");
        (await _store.ReadAsync(key, CancellationToken.None)).ShouldBe(new byte[] { 7, 8, 9 });
        await Should.ThrowAsync<ArgumentException>(() => _store.ReadAsync(key[..^1] + "m", CancellationToken.None));
    }
}
