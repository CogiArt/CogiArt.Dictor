// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// The tags, display names and fixed ids of the content controls that hold the letter fields, so later steps can find each field.
/// </summary>
internal static class LetterFieldTags
{
    internal const string Sender = "sender";
    internal const string Recipient = "recipient";
    internal const string Date = "date";
    internal const string Subject = "subject";
    internal const string Salutation = "salutation";
    internal const string Body = "body";
    internal const string Closing = "closing";
    internal const string Signature = "signature";

    internal const string SenderAlias = "Sender";
    internal const string RecipientAlias = "Recipient";
    internal const string DateAlias = "Date";
    internal const string SubjectAlias = "Subject";
    internal const string SalutationAlias = "Salutation";
    internal const string BodyAlias = "Body";
    internal const string ClosingAlias = "Closing";
    internal const string SignatureAlias = "Signature";

    internal const int SenderId = 1;
    internal const int RecipientId = 2;
    internal const int DateId = 3;
    internal const int SubjectId = 4;
    internal const int SalutationId = 5;
    internal const int BodyId = 6;
    internal const int ClosingId = 7;
    internal const int SignatureId = 8;
}
