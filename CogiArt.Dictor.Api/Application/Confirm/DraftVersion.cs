// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Models.Orders;

namespace CogiArt.Dictor.Api.Application.Confirm;

/// <summary>
/// Stands for the whole content of a draft: its id, template, format, subject, all fields (with the recipient) and the body, and for a
/// release also the SHA-256 of the file that is filed. Any change gives another version.
/// </summary>
public static class DraftVersion
{
    /// <param name="draft">The draft</param>
    /// <param name="fileSha256">The stored SHA-256 of its primary file; null where only the text counts</param>
    public static string Of(Draft draft, string? fileSha256 = null) =>
        Sha256Hex.Of(JsonSerializer.SerializeToUtf8Bytes(
            new[] { draft.Id.ToString(), draft.TemplateKey, draft.Format.ToString(), draft.Subject, draft.FieldsJson, draft.Body, fileSha256 }));
}
