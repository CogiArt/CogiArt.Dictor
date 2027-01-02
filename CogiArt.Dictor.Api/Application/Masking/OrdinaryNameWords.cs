// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Collections.Frozen;

namespace CogiArt.Dictor.Api.Application.Masking;

/// <summary>
/// Family and first names that are common words in letters and orders too; a name that is only an old trade is not listed. Replaced alone they would take the sense out of an order ("im Sommer", "der
/// Koch"), so a recipient with such a word counts only as the whole name.
/// </summary>
internal static class OrdinaryNameWords
{
    internal static readonly FrozenSet<string> All = new[]
    {
        "Alt", "April", "August", "Bach", "Bauer", "Baum", "Berg", "Braun", "Burg", "Bäcker", "Dorf",
        "Ernst", "Frei", "Freitag", "Freund", "Gast", "Gross", "Groß", "Gärtner",
        "Hammer", "Herbst", "Holz", "Horn", "Jung", "Kaufmann", "Keller", "Klein", "Koch",
        "Kraft", "Krieg", "Kurz", "Lang", "Maler", "Markt", "Maurer", "Meister", "Metzger", "Montag", "Morgen",
        "Neu", "Post", "Reich", "Richter", "Rose", "Rot", "Schmied",
        "Schreiber", "Schreiner", "Schwarz", "Sommer", "Sonntag", "Stein", "Stern", "Stark", "Strom", "Wald",
        "Weiss", "Weiß", "Winter", "Wirt", "Zoll",
        "Blanc", "Boucher", "Boulanger", "Charpentier", "Fontaine", "Grand", "Jardin", "Marchand", "Petit", "Roi",
        "Bianco", "Sarto", "Villa",
        "Banks", "Black", "Brown", "Cook", "Farmer", "Field", "Gardener", "Gold", "Grace", "Grant", "Green", "Hall",
        "Hill", "Hope", "House", "King", "Lane", "Law", "Long", "Page", "Park", "Price", "Rich", "Silver", "Stone", "Summer",
        "White", "Will", "Wood", "Young",
    }.ToFrozenSet(StringComparer.Ordinal);
}
