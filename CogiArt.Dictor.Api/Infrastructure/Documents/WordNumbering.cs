// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using DocumentFormat.OpenXml.Wordprocessing;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// Hands out numbering ids for the lists of one document and builds the numbering definitions: one bullet definition shared by all
/// bullet lists, and for every numbered list its own instance that restarts at the list's first number.
/// </summary>
internal sealed class WordNumbering
{
    private const int BulletAbstractId = 1;
    private const int NumberedAbstractId = 2;
    private const int BulletInstanceId = 1;
    private const int FirstNumberedInstanceId = 2;
    private const int FirstLevel = 0;
    private const int FirstNumber = 1;

    private readonly List<(int Id, int Start)> _numberedInstances = [];

    /// <param name="kind">The kind of the list that needs an id</param>
    /// <param name="start">The first number of a numbered list</param>
    /// <returns>The numbering instance id for all items of that list</returns>
    internal int NextInstanceId(ListKind kind, int start)
    {
        if (kind == ListKind.Bullet)
        {
            return BulletInstanceId;
        }

        var id = FirstNumberedInstanceId + _numberedInstances.Count;
        _numberedInstances.Add((id, start));
        return id;
    }

    internal static NumberingProperties ItemProperties(int instanceId) =>
        new(new NumberingLevelReference { Val = FirstLevel }, new NumberingId { Val = instanceId });

    internal Numbering Build()
    {
        var numbering = new Numbering(
            AbstractDefinition(BulletAbstractId, NumberFormatValues.Bullet, WordLayout.BulletSymbol),
            AbstractDefinition(NumberedAbstractId, NumberFormatValues.Decimal, WordLayout.NumberedLevelText),
            new NumberingInstance(new AbstractNumId { Val = BulletAbstractId }) { NumberID = BulletInstanceId });

        foreach (var (id, start) in _numberedInstances)
        {
            numbering.Append(new NumberingInstance(
                new AbstractNumId { Val = NumberedAbstractId },
                new LevelOverride(new StartOverrideNumberingValue { Val = start }) { LevelIndex = FirstLevel })
            {
                NumberID = id,
            });
        }

        return numbering;
    }

    private static AbstractNum AbstractDefinition(int abstractId, NumberFormatValues format, string levelText) =>
        new(
            new MultiLevelType { Val = MultiLevelValues.SingleLevel },
            new Level(
                new StartNumberingValue { Val = FirstNumber },
                new NumberingFormat { Val = format },
                new LevelText { Val = levelText },
                new LevelJustification { Val = LevelJustificationValues.Left },
                new PreviousParagraphProperties(
                    new Indentation
                    {
                        Left = WordLayout.ListIndentTwips.ToString(),
                        Hanging = WordLayout.ListHangingTwips.ToString(),
                    }))
            {
                LevelIndex = FirstLevel,
            })
        {
            AbstractNumberId = abstractId,
        };
}
