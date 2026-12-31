// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Preferences;

namespace CogiArt.Dictor.Api.Application.Confirm;

/// <summary>
/// The fixed texts of Dictor's confirmations in one UI language.
/// </summary>
/// <param name="ReleaseTitle">The question before a release</param>
/// <param name="ReleaseNote">What a release does</param>
/// <param name="PlaceholdersLeft">Comes before the placeholders still open in the draft</param>
/// <param name="ValuesTitle">The question before a revision of a draft with values typed in</param>
/// <param name="ValuesNote">What the consent allows, once</param>
/// <param name="Subject">Label of the subject</param>
/// <param name="Recipient">Label of the recipient</param>
/// <param name="Content">Label above the text of the draft</param>
/// <param name="Culture">The .NET culture dates are written in</param>
/// <param name="DayFormat">How a calendar day is written in that culture: day, month name and year, in German in digits</param>
public sealed record ConfirmTexts(
    string ReleaseTitle,
    string ReleaseNote,
    string PlaceholdersLeft,
    string ValuesTitle,
    string ValuesNote,
    string Subject,
    string Recipient,
    string Content,
    string Culture,
    string DayFormat)
{
    private static readonly ConfirmTexts English = new(
        "Release this draft?",
        "Releasing files exactly this file; after that the order is closed and the file can be downloaded. Dictor sends nothing.",
        "The draft still holds placeholders:",
        "Hand the values you filled in to the AI model?",
        "This draft holds real values you filled in. With your yes the next revision may hand the draft below, with these values, to the AI model. It holds once and for a few minutes.",
        "Subject",
        "Recipient",
        "Content",
        UiLanguages.En,
        "MMM d, yyyy");

    private static readonly Dictionary<string, ConfirmTexts> ByLanguage = new(StringComparer.Ordinal)
    {
        [UiLanguages.De] = new(
            "Diesen Entwurf freigeben?",
            "Beim Freigeben wird genau diese Datei abgelegt; danach ist der Auftrag abgeschlossen und die Datei lässt sich herunterladen. Dictor verschickt nichts.",
            "Der Entwurf enthält noch Platzhalter:",
            "Eingesetzte Werte an das KI-Modell geben?",
            "Dieser Entwurf enthält echte Werte, die du eingesetzt hast. Mit deinem Ja darf die nächste Überarbeitung den Entwurf unten mit diesen Werten an das KI-Modell geben. Das gilt einmal und für wenige Minuten.",
            "Betreff",
            "Empfänger",
            "Inhalt",
            UiLanguages.De,
            "dd.MM.yyyy"),
        [UiLanguages.En] = English,
        [UiLanguages.Fr] = new(
            "Valider ce brouillon ?",
            "La validation classe exactement ce fichier ; ensuite, la commande est close et le fichier peut être téléchargé. Dictor n’envoie rien.",
            "Le brouillon contient encore des marqueurs :",
            "Transmettre les valeurs saisies au modèle d’IA ?",
            "Ce brouillon contient de vraies valeurs que vous avez saisies. Avec votre oui, la prochaine révision peut transmettre le brouillon ci-dessous, avec ces valeurs, au modèle d’IA. Cela vaut une seule fois et pour quelques minutes.",
            "Objet",
            "Destinataire",
            "Contenu",
            UiLanguages.Fr,
            "d MMM yyyy"),
        [UiLanguages.It] = new(
            "Approvare questa bozza?",
            "Con l’approvazione viene archiviato esattamente questo file; poi l’ordine è chiuso e il file può essere scaricato. Dictor non invia nulla.",
            "La bozza contiene ancora segnaposto:",
            "Passare i valori inseriti al modello di IA?",
            "Questa bozza contiene valori reali che hai inserito. Con il tuo sì, la prossima revisione può passare la bozza qui sotto, con questi valori, al modello di IA. Vale una sola volta e per pochi minuti.",
            "Oggetto",
            "Destinatario",
            "Contenuto",
            UiLanguages.It,
            "d MMM yyyy"),
    };

    /// <param name="language">The UI language of the owner; null or unknown gives English</param>
    public static ConfirmTexts Of(string? language) =>
        language is not null && ByLanguage.TryGetValue(language, out var texts) ? texts : English;
}
