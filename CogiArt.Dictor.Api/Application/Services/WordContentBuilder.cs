// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Models;
using CogiArt.Dictor.Api.Domain.Models.Documents;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Turns a Word draft plan into the content of the Word renderer. A letter and an offer take sender, place and signature from the
/// owner's details and recipient, subject, salutation and closing from the fields; an offer appends its positions table
/// (<see cref="OfferBlocks"/>) to the introduction. A note has its title as subject and no address block, salutation, closing or
/// signature.
/// </summary>
/// <param name="parser">Parses the Markdown dialect of the body</param>
public sealed class WordContentBuilder(IContentParser parser)
{
    /// <param name="plan">The validated plan of a Word template</param>
    /// <param name="profile">The owner's details (with the country of the date and number format)</param>
    public LetterContent Build(DraftPlan plan, OwnerProfile profile)
    {
        var fields = plan.Fields;
        var format = DocumentCultures.For(plan.Language, profile.Country);
        var body = parser.Parse(plan.Body);
        if (plan.TemplateKey == TemplateKeys.Note)
        {
            return new LetterContent
            {
                Subject = fields.Title ?? string.Empty,
                Body = body,
                CultureName = format.CultureName,
                DateFormat = format.DatePattern,
            };
        }

        if (plan.TemplateKey == TemplateKeys.Offer)
        {
            body = [.. body, .. OfferBlocks.Build(fields, format)];
        }

        return new LetterContent
        {
            Sender = profile.Sender,
            Recipient = fields.Recipient ?? string.Empty,
            Place = profile.Place,
            Subject = fields.Subject ?? string.Empty,
            Salutation = fields.Salutation ?? string.Empty,
            Body = body,
            Closing = fields.Closing ?? string.Empty,
            SignatureName = profile.Signature,
            CultureName = format.CultureName,
            DateFormat = format.DatePattern,
        };
    }
}
