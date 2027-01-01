// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AboutMe;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Models;
using CogiArt.Dictor.Api.Domain.Models.Documents;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Turns a Word draft plan into the content of the Word renderer. A letter and an offer take sender, place and signature from the
/// owner's details (what is empty is filled from the house, the signature only with first and last name together) and recipient, subject, salutation and closing from the fields; an offer appends its positions table
/// (<see cref="OfferBlocks"/>) to the introduction. A note has its title as subject and no address block, salutation, closing or
/// signature.
/// </summary>
/// <param name="parser">Parses the Markdown dialect of the body</param>
public sealed class WordContentBuilder(IContentParser parser)
{
    /// <param name="plan">The validated plan of a Word template</param>
    /// <param name="profile">The owner's details (with the country of the date and number format)</param>
    /// <param name="house">The address and the name at the house; null without a reachable house</param>
    public LetterContent Build(DraftPlan plan, OwnerProfile profile, LetterheadDetails? house = null)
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

        var signature = string.IsNullOrWhiteSpace(profile.Signature) ? house?.Name ?? string.Empty : profile.Signature;
        return new LetterContent
        {
            Sender = string.IsNullOrWhiteSpace(profile.Sender) ? SenderFrom(signature, house) : profile.Sender,
            Recipient = fields.Recipient ?? string.Empty,
            Place = string.IsNullOrWhiteSpace(profile.Place) ? house?.Town ?? string.Empty : profile.Place,
            Subject = fields.Subject ?? string.Empty,
            Salutation = fields.Salutation ?? string.Empty,
            Body = body,
            Closing = fields.Closing ?? string.Empty,
            SignatureName = signature,
            CultureName = format.CultureName,
            DateFormat = format.DatePattern,
        };
    }

    /// <summary>The house gives a number as "label: number"; a sender prints the number alone.</summary>
    private static string? WithoutLabel(string? phone)
    {
        var split = phone?.IndexOf(AboutMeKinds.LabelSeparator, StringComparison.Ordinal) ?? -1;
        return split < 0 ? phone : phone![(split + AboutMeKinds.LabelSeparator.Length)..];
    }

    private static string SenderFrom(string signature, LetterheadDetails? house)
    {
        if (house is null)
        {
            return string.Empty;
        }

        string?[] address =
        [
            house.Street,
            string.Join(' ', new[] { house.PostalCode, house.Town }.Where(part => !string.IsNullOrWhiteSpace(part))),
            house.Country,
            WithoutLabel(house.Phones.FirstOrDefault()),
        ];
        var lines = address.Where(line => !string.IsNullOrWhiteSpace(line)).ToList();
        return lines.Count == 0
            ? string.Empty
            : string.Join('\n', string.IsNullOrWhiteSpace(signature) ? lines : lines.Prepend(signature));
    }
}
