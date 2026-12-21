// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// The ids and display names of the named styles in the letter. The display names of the built-in styles are Word's own (lower case
/// "heading 1"), so Word treats them as its headings and lists.
/// </summary>
internal static class WordStyleIds
{
    internal const string Normal = "Normal";
    internal const string Title = "Title";
    internal const string Heading1 = "Heading1";
    internal const string Heading2 = "Heading2";
    internal const string Heading3 = "Heading3";
    internal const string ListBullet = "ListBullet";
    internal const string ListNumber = "ListNumber";
    internal const string Address = "Address";
    internal const string TableGrid = "TableGrid";

    internal const string NormalName = "Normal";
    internal const string TitleName = "Title";
    internal const string Heading1Name = "heading 1";
    internal const string Heading2Name = "heading 2";
    internal const string Heading3Name = "heading 3";
    internal const string ListBulletName = "List Bullet";
    internal const string ListNumberName = "List Number";
    internal const string AddressName = "Address";
    internal const string TableGridName = "Table Grid";

    internal static string ForHeading(int level) => level switch
    {
        1 => Heading1,
        2 => Heading2,
        _ => Heading3,
    };
}
