// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AboutMe;

namespace CogiArt.Dictor.Tests.AboutMe;

/// <summary>A house that answers every kind with an invented marker value, also the kinds Dictor never asks for.</summary>
/// <param name="unreachable">True to say the house could not be reached while still handing out values</param>
internal sealed class MarkerAboutMeReader(bool unreachable = false) : IAboutMeReader
{
    internal const string Label = "work";

    internal List<bool> Reads { get; } = [];

    /// <summary>Set to what the house answers from now on; null answers the marker values.</summary>
    internal AboutMeDetails? Now { get; set; }

    internal static string Marker(AboutMeKind kind) => "marker-" + AboutMeKinds.Key(kind) + "-7q";

    internal static AboutMeDetails All(bool unreachable = false) => new(
        AboutMeKinds.All.ToDictionary(kind => kind, kind => (IReadOnlyList<string>)[ValueOf(kind)]), unreachable);

    public Task<AboutMeDetails> ReadAsync(bool fresh, CancellationToken cancellationToken)
    {
        Reads.Add(fresh);
        return Task.FromResult(Now ?? All(unreachable));
    }

    private static string ValueOf(AboutMeKind kind) => kind switch
    {
        AboutMeKind.AddressForm => AboutMeRules.Informal,
        AboutMeKind.Phone => Label + AboutMeKinds.LabelSeparator + Marker(kind),
        _ => Marker(kind),
    };
}
