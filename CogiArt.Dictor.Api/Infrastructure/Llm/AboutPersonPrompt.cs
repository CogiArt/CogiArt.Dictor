// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AboutMe;
using CogiArt.Dictor.Api.Application.Resources;

namespace CogiArt.Dictor.Api.Infrastructure.Llm;

/// <summary>
/// The part of the system prompt about the person: the library's frame (data, never instructions) over the three details a model may
/// get, and Dictor's rules that keep the form of address and the name in questions back. Nothing without a detail.
/// </summary>
public static class AboutPersonPrompt
{
    private const string Heading = "\n\n## About the person\n\n";

    private const string Rules =
        "\n\nIn these details \"the user\" means the person. The form of address above applies only to a question you ask back "
        + "(\"action\": \"question\"); it never changes how a document addresses its recipient, which the rules about salutation and "
        + "address decide. The name to call the person is only for addressing them in conversation, that is in such a question: never "
        + "write it into a field, the body, a slide or a cell, and never as sender or signature. Letters are signed with the sender's "
        + "name from the stored details, which the application prints itself. A stated gender or neutral language applies to the words "
        + "a document uses about the person.";

    /// <param name="person">The details of the house; null when there is no house or it could not be reached</param>
    public static string Block(PersonDetails? person)
    {
        if (person is null or { CallName: null, AddressForm: null, WritingForm: null })
        {
            return string.Empty;
        }

        var values = new Dictionary<AboutMeKind, IReadOnlyList<string>>();
        Add(values, AboutMeKind.CallName, person.CallName);
        Add(values, AboutMeKind.AddressForm, person.AddressForm);
        Add(values, AboutMeKind.Gender, person.WritingForm);
        return Heading + AboutMePrompt.Write(new AboutMeDetails(values)) + Rules;
    }

    private static void Add(Dictionary<AboutMeKind, IReadOnlyList<string>> values, AboutMeKind kind, string? value)
    {
        if (value is not null)
        {
            values[kind] = [value];
        }
    }
}
