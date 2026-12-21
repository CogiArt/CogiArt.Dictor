// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Constants;

/// <summary>
/// Fixed English details that go with an error code in <c>{"code": ..., "reason": ...}</c>. They never carry a value from a request,
/// an order or a draft.
/// </summary>
public static class ErrorReasons
{
    public const string InsertedValues = "draft contains owner-inserted values; revise in Dictor or start a new draft";
    public const string ForeignOrder = "only orders this token created can be revised; read it with get_draft, or start a new draft";
}
