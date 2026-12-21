// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Tests.Llm;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

/// <summary>
/// The typed JSON of a PowerPoint answer: every layout, members on a wrong layout, missing members, the bullet shorthand, the order
/// of title and closing slides, the title slide put in front, every limit at and over its edge, text-only table cells, dropped unknown
/// keys, cleaned control characters, and that a stored deck reads back exactly like the model's answer.
/// </summary>
[TestFixture]
public class SlidesAnswerReaderTests
{
    [Test]
    public void A_slides_answer_gives_every_layout_normalised_and_no_body()
    {
        var draft = PlanAnswerParser.Parse(PlanAnswers.Slides, "de").Plan!.Draft!;

        draft.TemplateKey.ShouldBe("slides");
        draft.Body.ShouldBeEmpty();
        draft.Fields.Title.ShouldBe("Ergebnisse Q4 2026");
        draft.Fields.Subtitle.ShouldBe("Team-Meeting, 12. Januar 2027");
        var slides = draft.Fields.Slides!;
        slides.Select(slide => slide.Layout).ShouldBe(
            [SlideLayout.Title, SlideLayout.Section, SlideLayout.Bullets, SlideLayout.TwoColumn, SlideLayout.Table, SlideLayout.Closing]);
        slides[0].Notes.ShouldBe("Begrüssung, Ziel der Sitzung.");
        slides[2].Bullets.ShouldBe([new SlideBullet("Umsatz über Plan", 0), new SlideBullet("+8 % gegenüber Q3", 1), new SlideBullet("Zwei neue Kunden", 0)]);
        slides[3].Left!.Heading.ShouldBe("Vorher");
        slides[3].Right!.Bullets.ShouldBe([new SlideBullet("Automatische Vorschläge", 0)]);
        slides[4].Columns.ShouldBe(["Monat", "Umsatz", "Kunden"]);
        slides[4].Rows![1].ShouldBe(["November", "CHF 131'500", null]);
        slides[5].Subtitle.ShouldBe("Fragen?");
    }

    [Test]
    public void A_stored_deck_reads_back_like_the_model_answer()
    {
        var fields = PlanAnswerParser.Parse(Answer("""[{"layout":"bullets","title":"A","bullets":["x",{"text":"y","level":1}]}]"""), "de").Plan!.Draft!.Fields;

        var stored = DraftFieldsJson.Write(fields);
        stored.ShouldContain("\"layout\":\"title\"");
        stored.ShouldContain("\"layout\":\"bullets\"");
        stored.ShouldContain("{\"text\":\"x\",\"level\":0}");
        var again = PlanAnswerParser.Parse($$$"""{"action":"draft","templateKey":"slides","fields":{{{stored}}}}""", "de").Plan!.Draft!.Fields;

        Json(again.Slides).ShouldBe(Json(fields.Slides));
        Json(DraftFieldsJson.Read(stored).Slides).ShouldBe(Json(fields.Slides));
        again.Slides!.Count.ShouldBe(2);
    }

    [Test]
    public void A_deck_without_a_title_slide_gets_one_from_the_deck_title_and_subtitle()
    {
        var slides = Slides("""[{"layout":"bullets","title":"Inhalt","bullets":["a"]}]""");

        slides.Count.ShouldBe(2);
        slides[0].ShouldBe(new SlidePlan(SlideLayout.Title, "Test", "Untertitel"));
    }

    [Test]
    public void Twenty_slides_without_a_title_slide_are_too_many_with_the_one_put_in_front()
    {
        var twenty = "[" + string.Join(",", Enumerable.Repeat("""{"layout":"section","title":"S"}""", SlideLimits.MaxSlides)) + "]";
        var nineteen = "[" + string.Join(",", Enumerable.Repeat("""{"layout":"section","title":"S"}""", SlideLimits.MaxSlides - 1)) + "]";

        Error(Answer(twenty)).ShouldContain("more than 20 slides");
        Slides(nineteen).Count.ShouldBe(SlideLimits.MaxSlides);
        Error(Answer("[" + string.Join(",", Enumerable.Repeat("""{"layout":"section","title":"S"}""", SlideLimits.MaxSlides + 1)) + "]"))
            .ShouldContain("1 to 20");
    }

    [TestCase("""{"layout":"section","title":"S","bullets":["a"]}""", "\"bullets\"")]
    [TestCase("""{"layout":"bullets","title":"S","bullets":["a"],"subtitle":"x"}""", "\"subtitle\"")]
    [TestCase("""{"layout":"bullets","title":"S","bullets":["a"],"columns":["a","b"]}""", "\"columns\"")]
    [TestCase("""{"layout":"table","title":"S","columns":["a","b"],"rows":[["a","b"]],"left":{"bullets":["a"]}}""", "\"left\"")]
    [TestCase("""{"layout":"twoColumn","title":"S","left":{"bullets":["a"]},"right":{"bullets":["b"]},"rows":[]}""", "\"rows\"")]
    [TestCase("""{"layout":"closing","title":"S","right":{"bullets":["b"]}}""", "\"right\"")]
    public void A_member_on_a_layout_that_has_none_is_an_error(string slide, string member)
    {
        Error(Answer($"[{slide}]")).ShouldContain($"which has no {member}");
    }

    [TestCase("""{"layout":"bullets","title":"S"}""", "needs \"bullets\"")]
    [TestCase("""{"layout":"bullets","title":"S","bullets":[]}""", "1 to 6 bullets")]
    [TestCase("""{"layout":"twoColumn","title":"S","left":{"bullets":["a"]}}""", "needs \"right\"")]
    [TestCase("""{"layout":"twoColumn","title":"S","left":{"heading":"H"},"right":{"bullets":["a"]}}""", "needs \"bullets\"")]
    [TestCase("""{"layout":"table","title":"S","columns":["a","b"]}""", "needs \"rows\"")]
    [TestCase("""{"layout":"table","title":"S","rows":[["a"]]}""", "needs \"columns\"")]
    [TestCase("""{"layout":"bullets","bullets":["a"]}""", "needs \"title\"")]
    [TestCase("""{"title":"S"}""", "needs \"layout\"")]
    [TestCase("""{"layout":"chart","title":"S"}""", "needs \"layout\"")]
    public void A_missing_or_unknown_member_is_an_error(string slide, string message)
    {
        Error(Answer($"[{slide}]")).ShouldContain(message);
    }

    [TestCase("""{"text":"a","level":2}""")]
    [TestCase("""{"text":"a","level":-1}""")]
    [TestCase("""{"text":"a","level":0.5}""")]
    [TestCase("""{"text":"a","level":"1"}""")]
    public void A_bullet_level_other_than_0_or_1_is_refused(string bullet)
    {
        Error(Answer($$"""[{"layout":"bullets","title":"S","bullets":[{{bullet}}]}]""")).ShouldContain("\"level\" must be 0 or 1");
    }

    [Test]
    public void An_empty_or_non_text_bullet_is_refused()
    {
        Error(Answer("""[{"layout":"bullets","title":"S","bullets":[""]}]""")).ShouldContain("is empty");
        Error(Answer("""[{"layout":"bullets","title":"S","bullets":[5]}]""")).ShouldContain("must be a string or an object");
        Error(Answer("""[{"layout":"bullets","title":"S","bullets":[{"level":1}]}]""")).ShouldContain("needs \"text\"");
    }

    [Test]
    public void A_title_slide_must_be_first_and_a_closing_slide_last_each_once()
    {
        Error(Answer("""[{"layout":"section","title":"S"},{"layout":"title","title":"T"}]""")).ShouldContain("Slide 2 is a \"title\" slide");
        Error(Answer("""[{"layout":"title","title":"T"},{"layout":"title","title":"T"}]""")).ShouldContain("Slide 2 is a \"title\" slide");
        Error(Answer("""[{"layout":"closing","title":"C"},{"layout":"section","title":"S"}]""")).ShouldContain("Slide 1 is a \"closing\" slide");
        Error(Answer("""[{"layout":"title","title":"T"},{"layout":"closing","title":"C"},{"layout":"closing","title":"C"}]"""))
            .ShouldContain("Slide 2 is a \"closing\" slide");
        Slides("""[{"layout":"title","title":"T"},{"layout":"closing","title":"C"}]""").Count.ShouldBe(2);
    }

    [Test]
    public void Every_text_limit_holds_at_its_edge_and_fails_one_over()
    {
        Accepts(Bullets(Text(SlideLimits.BulletMaxLength))).ShouldBeTrue();
        Error(Answer(Bullets(Text(SlideLimits.BulletMaxLength + 1)))).ShouldContain("longer than 160");
        Accepts($$"""[{"layout":"section","title":"{{Text(SlideLimits.TitleMaxLength)}}","subtitle":"{{Text(SlideLimits.SubtitleMaxLength)}}","notes":"{{Text(SlideLimits.NotesMaxLength)}}"}]""").ShouldBeTrue();
        Error(Answer($$"""[{"layout":"section","title":"{{Text(SlideLimits.TitleMaxLength + 1)}}"}]""")).ShouldContain("longer than 80");
        Error(Answer($$"""[{"layout":"section","title":"S","subtitle":"{{Text(SlideLimits.SubtitleMaxLength + 1)}}"}]""")).ShouldContain("longer than 160");
        Error(Answer($$"""[{"layout":"section","title":"S","notes":"{{Text(SlideLimits.NotesMaxLength + 1)}}"}]""")).ShouldContain("longer than 800");
        Accepts(Columns(Text(SlideLimits.ColumnHeadingMaxLength), Text(SlideLimits.ColumnBulletMaxLength), SlideLimits.MaxColumnBullets)).ShouldBeTrue();
        Error(Answer(Columns(Text(SlideLimits.ColumnHeadingMaxLength + 1), "a", 1))).ShouldContain("longer than 60");
        Error(Answer(Columns("H", Text(SlideLimits.ColumnBulletMaxLength + 1), 1))).ShouldContain("longer than 120");
        Error(Answer(Columns("H", "a", SlideLimits.MaxColumnBullets + 1))).ShouldContain("1 to 5 bullets");
        Accepts(Table(SlideLimits.MaxTableColumns, SlideLimits.MaxTableRows, Text(SlideLimits.TableCellMaxLength))).ShouldBeTrue();
        Error(Answer(Table(SlideLimits.MaxTableColumns + 1, 1, "a"))).ShouldContain("2 to 5 header texts");
        Error(Answer(Table(SlideLimits.MinTableColumns - 1, 1, "a"))).ShouldContain("2 to 5 header texts");
        Error(Answer(Table(2, SlideLimits.MaxTableRows + 1, "a"))).ShouldContain("1 to 6 rows");
        Error(Answer(Table(2, 1, Text(SlideLimits.TableCellMaxLength + 1)))).ShouldContain("longer than 40");
        Accepts(Bullets("a", SlideLimits.MaxBullets)).ShouldBeTrue();
        Error(Answer(Bullets("a", SlideLimits.MaxBullets + 1))).ShouldContain("1 to 6 bullets");
        Error(Answer($$"""[{"layout":"table","title":"S","columns":["{{Text(SlideLimits.TableHeaderMaxLength + 1)}}","b"],"rows":[["a","b"]]}]"""))
            .ShouldContain("longer than 40");
    }

    [Test]
    public void The_deck_title_and_subtitle_have_the_slide_limits()
    {
        var longTitle = $$$"""{"action":"draft","templateKey":"slides","fields":{"title":"{{{Text(SlideLimits.TitleMaxLength + 1)}}}","slides":[{"layout":"title","title":"T"}]}}""";
        var longSubtitle = $$$"""{"action":"draft","templateKey":"slides","fields":{"title":"T","subtitle":"{{{Text(SlideLimits.SubtitleMaxLength + 1)}}}","slides":[{"layout":"title","title":"T"}]}}""";

        Error(longTitle).ShouldContain("longer than 80");
        Error(longSubtitle).ShouldContain("longer than 160");
        Error("""{"action":"draft","templateKey":"slides","fields":{"slides":[{"layout":"title","title":"T"}]}}""").ShouldContain("\"title\"");
        Error("""{"action":"draft","templateKey":"slides","fields":{"title":"T"}}""").ShouldContain("\"slides\"");
    }

    [Test]
    public void A_table_row_must_have_one_text_or_null_per_column_and_numbers_are_refused()
    {
        Error(Answer("""[{"layout":"table","title":"S","columns":["a","b"],"rows":[["a"]]}]""")).ShouldContain("exactly 2 cells");
        Error(Answer("""[{"layout":"table","title":"S","columns":["a","b"],"rows":[["a",1200]]}]""")).ShouldContain("\"CHF 1'200\"");
        Error(Answer("""[{"layout":"table","title":"S","columns":["a","b"],"rows":[["a",true]]}]""")).ShouldContain("string or null");
        Slides("""[{"layout":"table","title":"S","columns":["a","b"],"rows":[["a",null]]}]""")[1].Rows![0].ShouldBe(["a", null]);
    }

    [Test]
    public void Unknown_keys_are_dropped_and_control_characters_removed()
    {
        var slides = Slides("""[{"layout":"bullets","title":"A\u0007‮b","bullets":[{"text":"x\u0000y","level":0,"href":"https://example.com"}],"link":"x","image":"y"}]""");

        slides[1].Title.ShouldBe("Ab");
        slides[1].Bullets!.Single().ShouldBe(new SlideBullet("xy", 0));
        Json(slides[1]).ShouldNotContain("example.com");
    }

    [Test]
    public void Markdown_in_slide_texts_stays_literal()
    {
        Slides("""[{"layout":"bullets","title":"**Fett**","bullets":["[x](https://example.com) # y"]}]""")[1].Bullets!.Single().Text
            .ShouldBe("[x](https://example.com) # y");
    }

    private static string Text(int length) => new('a', length);

    private static string Bullets(string text, int count = 1) =>
        $$"""[{"layout":"bullets","title":"S","bullets":[{{string.Join(",", Enumerable.Repeat($"\"{text}\"", count))}}]}]""";

    private static string Columns(string heading, string bullet, int count) =>
        $$$"""[{"layout":"twoColumn","title":"S","left":{"heading":"{{{heading}}}","bullets":[{{{string.Join(",", Enumerable.Repeat($"\"{bullet}\"", count))}}}]},"right":{"bullets":["b"]}}]""";

    private static string Table(int columns, int rows, string cell)
    {
        var headers = string.Join(",", Enumerable.Range(1, columns).Select(index => $"\"H{index}\""));
        var row = "[" + string.Join(",", Enumerable.Repeat($"\"{cell}\"", columns)) + "]";
        return $$"""[{"layout":"table","title":"S","columns":[{{headers}}],"rows":[{{string.Join(",", Enumerable.Repeat(row, rows))}}]}]""";
    }

    private static string Answer(string slides) =>
        $$$"""{"action":"draft","templateKey":"slides","language":"de","fields":{"title":"Test","subtitle":"Untertitel","slides":{{{slides}}}}}""";

    private static IReadOnlyList<SlidePlan> Slides(string slides)
    {
        var result = PlanAnswerParser.Parse(Answer(slides), "de");
        result.Error.ShouldBeNull();
        return result.Plan!.Draft!.Fields.Slides!;
    }

    private static bool Accepts(string slides) => Error(Answer(slides)) is null;

    private static string? Error(string answer) => PlanAnswerParser.Parse(answer, "de").Error;

    private static string Json<T>(T value) => JsonSerializer.Serialize(value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
}
