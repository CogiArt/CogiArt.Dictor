// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Constants;

/// <summary>
/// The codes in the body <c>{"code": "..."}</c> of a refused order, draft, or settings request. The UI maps each to a
/// text. The MCP tools answer the same codes for the same refusals.
/// </summary>
public static class ErrorCodes
{
    public const string NotFound = "notFound";
    public const string HashMismatch = "hashMismatch";
    public const string NotReleasable = "notReleasable";
    public const string NotDiscardable = "notDiscardable";
    public const string OrderReleased = "orderReleased";
    public const string RoundConflict = "roundConflict";
    public const string UnknownTemplate = "unknownTemplate";
    public const string EmptyText = "emptyText";
    public const string NoModel = "noModel";
    public const string ModelFailed = "modelFailed";
    public const string InvalidLanguage = "invalidLanguage";
    public const string InvalidCountry = "invalidCountry";
    public const string AttachmentType = "attachmentType";
    public const string AttachmentTooLarge = "attachmentTooLarge";
    public const string TooManyAttachments = "tooManyAttachments";
    public const string AttachmentUnreadable = "attachmentUnreadable";
    public const string AttachmentEmpty = "attachmentEmpty";
    public const string AttachmentsNeedModel = "attachmentsNeedModel";
    public const string AttachmentBusy = "attachmentBusy";
    public const string TokenRevoked = "tokenRevoked";
    public const string NotFillable = "notFillable";
    public const string PlaceholderValueInvalid = "placeholderValueInvalid";
    public const string InsertedValues = "insertedValues";
    public const string InsertedValuesConfirm = "insertedValuesConfirm";
    public const string ForeignOrder = "foreignOrder";
    public const string SenderUnavailable = "senderUnavailable";
}
