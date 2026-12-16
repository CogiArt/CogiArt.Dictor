// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Persistence;

/// <summary>
/// The tables of orders, texts, drafts, draft files and filings, and their unique indexes: one text and one draft per round of an
/// order, one file of each kind per draft, one filing per draft.
/// </summary>
public static class OrderTables
{
    public const string Order = "writing_order";
    public const string Message = "order_message";
    public const string Draft = "draft";
    public const string DraftFile = "draft_file";
    public const string Filing = "filing";

    public const string MessageRoundIndex = "ux_order_message_order_round";
    public const string DraftRoundIndex = "ux_draft_order_round";
    public const string DraftFileKindIndex = "ux_draft_file_draft_kind";
    public const string FilingDraftIndex = "ux_filing_draft";
}
