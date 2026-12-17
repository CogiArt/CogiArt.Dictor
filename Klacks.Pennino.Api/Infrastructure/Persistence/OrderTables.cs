// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Infrastructure.Persistence;

/// <summary>
/// The tables of orders, texts, attachments, drafts, draft files and filings, and their unique indexes: one text and one draft per round of an
/// order, one file of each kind per draft, one filing per draft. Also the one-row tables of the model setting and of the owner's
/// details.
/// </summary>
public static class OrderTables
{
    public const string Order = "writing_order";
    public const string Message = "order_message";
    public const string Attachment = "order_attachment";
    public const string Draft = "draft";
    public const string DraftFile = "draft_file";
    public const string Filing = "filing";

    public const string MessageRoundIndex = "ux_order_message_order_round_author";
    public const string AttachmentPositionIndex = "ux_order_attachment_order_round_position";
    public const string DraftRoundIndex = "ux_draft_order_round";
    public const string DraftFileKindIndex = "ux_draft_file_draft_kind";
    public const string FilingDraftIndex = "ux_filing_draft";

    public const string LlmSetting = "llm_setting";
    public const string LlmSettingSingleRowName = "ck_llm_setting_single_row";

    public static string LlmSettingSingleRow { get; } = $"id = {SingleRowIds.LlmSetting}";

    public const string OwnerProfile = "owner_profile";
    public const string OwnerProfileSingleRowName = "ck_owner_profile_single_row";

    public static string OwnerProfileSingleRow { get; } = $"id = {SingleRowIds.OwnerProfile}";
}
