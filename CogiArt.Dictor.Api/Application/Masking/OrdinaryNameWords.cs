// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Collections.Frozen;

namespace CogiArt.Dictor.Api.Application.Masking;

/// <summary>
/// Family and first names that are ordinary words too. Replaced alone they would take the sense out of an order ("im Sommer", "der
/// Koch"), so a recipient with such a word counts only as the whole name.
/// </summary>
internal static class OrdinaryNameWords
{
    internal static readonly FrozenSet<string> All = new[]
    {
        "Alt", "April", "August", "Bach", "Bauer", "Baum", "Baumann", "Becker", "Berg", "Berger", "Blum", "Braun", "Brunner", "Burg", "Busch", "Bäcker", "Dorf",
        "Engel", "Ernst", "Fink", "Fischer", "Frank", "Frei", "Freitag", "Freund", "Fuchs", "Gast", "Gerber", "Glaser", "Graf", "Gross", "Groß", "Gärtner", "Haas",
        "Hahn", "Hammer", "Herbst", "Herzog", "Hirsch", "Hirt", "Hofmann", "Holz", "Horn", "Huber", "Jung", "Jäger", "Kaiser", "Kaufmann", "Keller", "Klein", "Koch",
        "Kraft", "Kramer", "Krieg", "Kunz", "Kurz", "König", "Lang", "Lange", "Maler", "Markt", "Maurer", "May", "Meister", "Metzger", "Metzler", "Montag", "Morgen",
        "Müller", "Neu", "Neumann", "Ott", "Pfeiffer", "Pfister", "Post", "Reich", "Richter", "Ritter", "Rose", "Roth", "Rot", "Sattler", "Schmied", "Schneider",
        "Schreiber", "Schreiner", "Schuster", "Schwarz", "Sommer", "Sonntag", "Stein", "Steiner", "Stern", "Stark", "Strom", "Vogel", "Vogt", "Wagner", "Wald", "Weber",
        "Weiss", "Weiß", "Winter", "Wirt", "Wirth", "Wolf", "Zimmermann", "Zoll",
        "Blanc", "Boucher", "Boulanger", "Charpentier", "Fontaine", "Fournier", "Grand", "Jardin", "Leblanc", "Marchand", "Martin", "Mercier", "Petit", "Roi", "Roy",
        "Bianchi", "Bianco", "Conte", "Costa", "Ferrari", "Fontana", "Leone", "Marino", "Monti", "Rossi", "Sarto", "Villa",
        "Baker", "Banks", "Black", "Brown", "Butler", "Carpenter", "Cook", "Cooper", "Farmer", "Field", "Fisher", "Gardener", "Gold", "Grace", "Grant", "Green", "Hall",
        "Hill", "Hope", "House", "King", "Knight", "Lane", "Law", "Long", "Mason", "Miller", "Page", "Park", "Price", "Rich", "Silver", "Smith", "Stone", "Summer",
        "Taylor", "White", "Will", "Wood", "Young",
    }.ToFrozenSet(StringComparer.Ordinal);
}
