// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Collections.Frozen;

namespace CogiArt.Dictor.Api.Application.Masking;

/// <summary>
/// Words a business or an office begins its name with. Replaced alone they would take the sense out of an order ("an offer for a hotel"),
/// so a name that begins with one counts only as a whole.
/// </summary>
internal static class BusinessWords
{
    internal static readonly FrozenSet<string> All = new[]
    {
        "Altersheim", "Amt", "Apotheke", "Architekturbüro", "Bank", "Buchhandlung", "Bäckerei", "Café", "Coiffeur", "Drogerie", "Druckerei", "Garage", "Gasthaus",
        "Gasthof", "Gemeinde", "Gärtnerei", "Hotel", "Ingenieurbüro", "Kanton", "Kanzlei", "Kindergarten", "Kirche", "Kirchgemeinde", "Kita", "Klinik", "Metzgerei",
        "Pension", "Pfarrei", "Pflegeheim", "Praxis", "Reisebüro", "Restaurant", "Schreinerei", "Schule", "Spital", "Stadt", "Stiftung", "Treuhand", "Treuhandbüro",
        "Verein", "Versicherung", "Versicherungen", "Werkstatt",
        "Association", "Assurance", "Assurances", "Atelier", "Auberge", "Banque", "Boucherie", "Boulangerie", "Cabinet", "Canton", "Clinique", "Commune", "Fondation",
        "Hôpital", "Hôtel", "Librairie", "Mairie", "Office", "Pharmacie", "Ville", "École", "Église",
        "Albergo", "Assicurazione", "Assicurazioni", "Associazione", "Banca", "Cantone", "Chiesa", "Città", "Clinica", "Comune", "Farmacia", "Fondazione", "Libreria",
        "Officina", "Ospedale", "Panetteria", "Ristorante", "Scuola", "Studio", "Ufficio",
        "Bakery", "Church", "City", "Clinic", "Foundation", "Hospital", "Insurance", "Pharmacy", "School",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
}
