// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Checks the <c>slides</c> field of a PowerPoint answer strictly: every slide names one of six layouts and has a title; a member a
/// layout does not have (for example <c>bullets</c> on a section slide) is an error, never silently dropped; a bullet is a string or
/// <c>{"text", "level": 0|1}</c> and is stored as an object; table cells are text or <c>null</c> (a JSON number is refused, the model
/// writes numbers as formatted text); a title slide may only be first and a closing slide only last, each once. When the first slide is
/// not a title slide, one is put in front from the deck <c>title</c> and <c>subtitle</c>. Every text is cleaned with
/// <see cref="SafeText.Clean"/> and checked against <see cref="SlideLimits"/>. Unknown keys are dropped. A violation throws
/// <see cref="FormatException"/> with an English message for the model's retry.
/// </summary>
public static class SlidesAnswerReader
{
    private const string LineFeed = "\n";

    private static readonly IReadOnlyDictionary<string, SlideLayout> Layouts = Enum.GetValues<SlideLayout>()
        .ToDictionary(layout => JsonNamingPolicy.CamelCase.ConvertName(layout.ToString()), layout => layout, StringComparer.Ordinal);

    private static readonly IReadOnlyDictionary<string, SlideLayout[]> AllowedOn = new Dictionary<string, SlideLayout[]>(StringComparer.Ordinal)
    {
        [TemplateFieldNames.SlideSubtitle] = [SlideLayout.Title, SlideLayout.Section, SlideLayout.Closing],
        [TemplateFieldNames.SlideBullets] = [SlideLayout.Bullets],
        [TemplateFieldNames.SlideLeft] = [SlideLayout.TwoColumn],
        [TemplateFieldNames.SlideRight] = [SlideLayout.TwoColumn],
        [TemplateFieldNames.SlideColumns] = [SlideLayout.Table],
        [TemplateFieldNames.SlideRows] = [SlideLayout.Table],
    };

    /// <param name="fields">The <c>fields</c> object of the answer</param>
    /// <returns>The checked slides, a title slide in front when the answer had none; null when the answer has no slides</returns>
    public static IReadOnlyList<SlidePlan>? Read(JsonElement fields)
    {
        if (fields.ValueKind != JsonValueKind.Object
            || !fields.TryGetProperty(TemplateFieldNames.Slides, out var array)
            || array.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() == 0 || array.GetArrayLength() > SlideLimits.MaxSlides)
        {
            throw new FormatException($"\"slides\" must be an array of 1 to {SlideLimits.MaxSlides} objects.");
        }

        var slides = new List<SlidePlan>();
        foreach (var item in array.EnumerateArray())
        {
            slides.Add(ReadSlide(item, slides.Count + 1));
        }

        CheckOrder(slides);
        if (slides[0].Layout != SlideLayout.Title)
        {
            var title = Text(fields, TemplateFieldNames.Title, SlideLimits.TitleMaxLength, "The deck")
                ?? throw new FormatException("The template \"slides\" needs the field \"title\" in \"fields\", not empty.");
            var subtitle = Text(fields, TemplateFieldNames.Subtitle, SlideLimits.SubtitleMaxLength, "The deck");
            slides.Insert(0, new SlidePlan(SlideLayout.Title, title, subtitle));
            if (slides.Count > SlideLimits.MaxSlides)
            {
                throw new FormatException(
                    $"The deck has more than {SlideLimits.MaxSlides} slides with the title slide the application puts in front. Start with a title slide or use fewer slides.");
            }
        }

        return slides;
    }

    /// <param name="fields">The <c>fields</c> object of the answer</param>
    /// <param name="name">The deck field (<c>title</c> or <c>subtitle</c>)</param>
    /// <param name="maxLength">Its limit</param>
    public static string? DeckText(JsonElement fields, string name, int maxLength) =>
        fields.ValueKind == JsonValueKind.Object ? Text(fields, name, maxLength, "The deck") : null;

    private static SlidePlan ReadSlide(JsonElement item, int number)
    {
        var where = $"Slide {number}";
        if (item.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException($"{where} must be a JSON object.");
        }

        var layoutName = item.TryGetProperty(TemplateFieldNames.SlideLayout, out var layoutValue) && layoutValue.ValueKind == JsonValueKind.String
            ? layoutValue.GetString()!
            : null;
        if (layoutName is null || !Layouts.TryGetValue(layoutName, out var layout))
        {
            throw new FormatException($"{where} needs \"layout\", one of: {string.Join(", ", Layouts.Keys)}.");
        }

        foreach (var (member, layouts) in AllowedOn)
        {
            if (Present(item, member) && !layouts.Contains(layout))
            {
                throw new FormatException(
                    $"{where} has the layout \"{layoutName}\", which has no \"{member}\". Use the layout that has it or leave \"{member}\" out.");
            }
        }

        var title = Text(item, TemplateFieldNames.SlideTitle, SlideLimits.TitleMaxLength, where)
            ?? throw new FormatException($"{where} needs \"title\", a non-empty string.");
        var subtitle = Text(item, TemplateFieldNames.SlideSubtitle, SlideLimits.SubtitleMaxLength, where);
        var notes = Text(item, TemplateFieldNames.SlideNotes, SlideLimits.NotesMaxLength, where);
        return layout switch
        {
            SlideLayout.Bullets => new SlidePlan(
                layout, title,
                Bullets: Bullets(Required(item, TemplateFieldNames.SlideBullets, where), SlideLimits.MaxBullets, SlideLimits.BulletMaxLength, where),
                Notes: notes),
            SlideLayout.TwoColumn => new SlidePlan(
                layout, title,
                Left: Column(Required(item, TemplateFieldNames.SlideLeft, where), $"{where}, \"left\""),
                Right: Column(Required(item, TemplateFieldNames.SlideRight, where), $"{where}, \"right\""),
                Notes: notes),
            SlideLayout.Table => Table(item, title, notes, where),
            _ => new SlidePlan(layout, title, subtitle, Notes: notes),
        };
    }

    private static void CheckOrder(IReadOnlyList<SlidePlan> slides)
    {
        for (var index = 0; index < slides.Count; index++)
        {
            if (slides[index].Layout == SlideLayout.Title && index != 0)
            {
                throw new FormatException($"Slide {index + 1} is a \"title\" slide: only the first slide may be one.");
            }

            if (slides[index].Layout == SlideLayout.Closing && index != slides.Count - 1)
            {
                throw new FormatException($"Slide {index + 1} is a \"closing\" slide: only the last slide may be one.");
            }
        }
    }

    private static List<SlideBullet> Bullets(JsonElement array, int maxCount, int maxLength, string where)
    {
        if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() == 0 || array.GetArrayLength() > maxCount)
        {
            throw new FormatException($"{where}: \"bullets\" must be an array of 1 to {maxCount} bullets.");
        }

        var bullets = new List<SlideBullet>();
        foreach (var item in array.EnumerateArray())
        {
            var at = $"{where}, bullet {bullets.Count + 1}";
            if (item.ValueKind == JsonValueKind.String)
            {
                bullets.Add(new SlideBullet(
                    Clean(item.GetString()!, maxLength, at) is { Length: > 0 } shorthand
                        ? shorthand
                        : throw new FormatException($"{at} is empty."),
                    0));
                continue;
            }

            if (item.ValueKind != JsonValueKind.Object)
            {
                throw new FormatException($"{at} must be a string or an object with \"text\" and \"level\" (0 or 1).");
            }

            var text = Text(item, TemplateFieldNames.BulletText, maxLength, at)
                ?? throw new FormatException($"{at} needs \"text\", a non-empty string.");
            bullets.Add(new SlideBullet(text, Level(item, at)));
        }

        return bullets;
    }

    private static int Level(JsonElement item, string where)
    {
        if (!item.TryGetProperty(TemplateFieldNames.BulletLevel, out var value) || value.ValueKind == JsonValueKind.Null)
        {
            return 0;
        }

        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var level) || level < 0 || level > SlideLimits.MaxBulletLevel)
        {
            throw new FormatException($"{where}: \"level\" must be 0 or 1.");
        }

        return level;
    }

    private static SlideColumn Column(JsonElement column, string where)
    {
        if (column.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException($"{where} must be an object with \"heading\" (optional) and \"bullets\".");
        }

        var heading = Text(column, TemplateFieldNames.ColumnHeading, SlideLimits.ColumnHeadingMaxLength, where);
        var bullets = Bullets(
            Required(column, TemplateFieldNames.SlideBullets, where), SlideLimits.MaxColumnBullets, SlideLimits.ColumnBulletMaxLength, where);
        return new SlideColumn(heading, bullets);
    }

    private static SlidePlan Table(JsonElement item, string title, string? notes, string where)
    {
        var headerArray = Required(item, TemplateFieldNames.SlideColumns, where);
        if (headerArray.ValueKind != JsonValueKind.Array
            || headerArray.GetArrayLength() < SlideLimits.MinTableColumns
            || headerArray.GetArrayLength() > SlideLimits.MaxTableColumns)
        {
            throw new FormatException(
                $"{where}: \"columns\" must be an array of {SlideLimits.MinTableColumns} to {SlideLimits.MaxTableColumns} header texts.");
        }

        var headers = new List<string>();
        foreach (var header in headerArray.EnumerateArray())
        {
            var at = $"{where}, column {headers.Count + 1}";
            if (header.ValueKind != JsonValueKind.String || Clean(header.GetString()!, SlideLimits.TableHeaderMaxLength, at) is not { Length: > 0 } text)
            {
                throw new FormatException($"{at} must be a non-empty header text.");
            }

            headers.Add(text);
        }

        var rowArray = Required(item, TemplateFieldNames.SlideRows, where);
        if (rowArray.ValueKind != JsonValueKind.Array
            || rowArray.GetArrayLength() < SlideLimits.MinTableRows
            || rowArray.GetArrayLength() > SlideLimits.MaxTableRows)
        {
            throw new FormatException($"{where}: \"rows\" must be an array of {SlideLimits.MinTableRows} to {SlideLimits.MaxTableRows} rows.");
        }

        var rows = new List<IReadOnlyList<string?>>();
        foreach (var row in rowArray.EnumerateArray())
        {
            rows.Add(Row(row, headers.Count, $"{where}, row {rows.Count + 1}"));
        }

        return new SlidePlan(SlideLayout.Table, title, Columns: headers, Rows: rows, Notes: notes);
    }

    private static List<string?> Row(JsonElement row, int columns, string where)
    {
        if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() != columns)
        {
            throw new FormatException($"{where} must be an array of exactly {columns} cells, one per column (null for an empty cell).");
        }

        var cells = new List<string?>();
        foreach (var cell in row.EnumerateArray())
        {
            var at = $"{where}, cell {cells.Count + 1}";
            cells.Add(cell.ValueKind switch
            {
                JsonValueKind.Null => null,
                JsonValueKind.String => Clean(cell.GetString()!, SlideLimits.TableCellMaxLength, at) is { Length: > 0 } text ? text : null,
                JsonValueKind.Number => throw new FormatException(
                    $"{at} is a number. Table cells are text: write numbers as formatted text, for example \"CHF 1'200\"."),
                _ => throw new FormatException($"{at} must be a string or null."),
            });
        }

        return cells;
    }

    private static bool Present(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null;

    private static JsonElement Required(JsonElement item, string name, string where) =>
        item.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null
            ? value
            : throw new FormatException($"{where} needs \"{name}\".");

    private static string? Text(JsonElement item, string name, int maxLength, string where)
    {
        if (!item.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw new FormatException($"{where}: \"{name}\" must be a string.");
        }

        var text = Clean(value.GetString()!, maxLength, $"{where}, \"{name}\"");
        return text.Length == 0 ? null : text;
    }

    private static string Clean(string raw, int maxLength, string where)
    {
        var text = SafeText.Clean(raw.ReplaceLineEndings(LineFeed)).Trim();
        if (text.Length > maxLength)
        {
            throw new FormatException($"{where} is longer than {maxLength} characters.");
        }

        return text;
    }
}
