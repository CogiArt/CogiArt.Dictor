// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using Klacks.Pennino.Api.Application.Services;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// The system prompt of the planning call: the rules embedded from <c>Knowledge/plan-order.md</c>, followed by the template
/// catalogue (key, format, description and required fields of every template), so prompt and validation share one source.
/// </summary>
public static class PlanPrompt
{
    public const string ResourceName = "Pennino.Knowledge.plan-order.md";

    private const string CatalogueHeading = "\n\n## Templates (the only allowed values of templateKey)\n";
    private const string EntryFormat = "\n- `{0}` ({1}): {2} Required fields: {3}.";
    private const string NoFields = "none";
    private const string Separator = ", ";

    private static readonly Lazy<string> Content = new(Load);

    public static string Text => Content.Value;

    private static string Load()
    {
        using var stream = typeof(PlanPrompt).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The embedded prompt '{ResourceName}' is missing.");
        using var reader = new StreamReader(stream);
        var text = new StringBuilder(reader.ReadToEnd().TrimEnd()).Append(CatalogueHeading);
        foreach (var template in TemplateCatalog.All)
        {
            text.AppendFormat(
                System.Globalization.CultureInfo.InvariantCulture,
                EntryFormat,
                template.Key,
                template.Format,
                template.ModelDescription,
                template.RequiredFields.Count == 0 ? NoFields : string.Join(Separator, template.RequiredFields));
        }

        return text.ToString();
    }
}
