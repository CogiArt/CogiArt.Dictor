// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Klacks.Pennino.Api.Application.Resources;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Builds the user message of the letter call: the form fields, the previous draft and every order text, each in its own delimited
/// block. Any block tag inside a value is removed first, so the owner's text cannot close a block and pose as an instruction.
/// </summary>
public static partial class LlmOrderMessage
{
    private const string FormFieldsOpen = "<form_fields>";
    private const string FormFieldsClose = "</form_fields>";
    private const string PreviousDraftOpen = "<previous_draft>";
    private const string PreviousDraftClose = "</previous_draft>";
    private const string OrderTextOpen = "<order_text round=\"{0}\">";
    private const string OrderTextClose = "</order_text>";
    private const string SubjectLabel = "Subject: ";
    private const string SalutationLabel = "Salutation: ";
    private const string ClosingLabel = "Closing: ";
    private const string RecipientLabel = "Recipient:";
    private const string NewLine = "\n";

    /// <param name="request">The order, its texts and the previous draft</param>
    public static string Build(CompositionRequest request)
    {
        var order = request.Order;
        var message = new StringBuilder();
        message.Append(FormFieldsOpen).Append(NewLine)
            .Append(SubjectLabel).Append(OneLine(order.Subject)).Append(NewLine)
            .Append(SalutationLabel).Append(OneLine(order.Salutation)).Append(NewLine)
            .Append(ClosingLabel).Append(OneLine(order.Closing)).Append(NewLine)
            .Append(RecipientLabel).Append(NewLine).Append(Clean(order.Recipient)).Append(NewLine)
            .Append(FormFieldsClose).Append(NewLine).Append(NewLine);

        if (request.PreviousDraft is { } previous)
        {
            message.Append(PreviousDraftOpen).Append(NewLine)
                .Append(SubjectLabel).Append(OneLine(previous.Subject)).Append(NewLine)
                .Append(SalutationLabel).Append(OneLine(previous.Salutation)).Append(NewLine)
                .Append(ClosingLabel).Append(OneLine(previous.Closing)).Append(NewLine).Append(NewLine)
                .Append(Clean(previous.Body)).Append(NewLine)
                .Append(PreviousDraftClose).Append(NewLine).Append(NewLine);
        }

        for (var index = 0; index < request.MessageTexts.Count; index++)
        {
            message.Append(string.Format(CultureInfo.InvariantCulture, OrderTextOpen, index + 1)).Append(NewLine)
                .Append(Clean(request.MessageTexts[index])).Append(NewLine)
                .Append(OrderTextClose).Append(NewLine);
        }

        return message.ToString();
    }

    /// <param name="value">A value from the owner or from an earlier answer</param>
    internal static string Clean(string value) => BlockTag().Replace(value.ReplaceLineEndings(NewLine), string.Empty).Trim();

    private static string OneLine(string value) => Clean(value).ReplaceLineEndings(" ");

    [GeneratedRegex(@"<\s*/?\s*(order_text|previous_draft|form_fields)\b[^>]*>?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BlockTag();
}
