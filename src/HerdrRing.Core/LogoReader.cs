using System.Collections.Concurrent;
using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace HerdrRing.Core;

/// <summary>Reads a logo that belongs to Herdr or to a mod and fits it into 100 x 100.</summary>
public static class LogoReader
{
    private const int MaxBytes = 200_000;

    private static readonly ConcurrentDictionary<string, (DateTime Written, string? Logo)> Cache = new();

    /// <summary>An SVG group, or null when the file is missing, broken, too big or reaches outside itself.</summary>
    public static string? Read(string path)
    {
        var file = new FileInfo(path);
        if (!file.Exists || file.Length > MaxBytes)
        {
            return null;
        }

        if (Cache.TryGetValue(path, out var known) && known.Written == file.LastWriteTimeUtc)
        {
            return known.Logo;
        }

        string? logo;
        try
        {
            using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            logo = Fit(XElement.Load(reader));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or XmlException or FormatException)
        {
            logo = null;
        }

        Cache[path] = (file.LastWriteTimeUtc, logo);
        return logo;
    }

    private static string? Fit(XElement svg)
    {
        var box = (svg.Attribute("viewBox")?.Value ?? "").Split([' ', ','], StringSplitOptions.RemoveEmptyEntries)
            .Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray();
        if (box.Length != 4 || box[2] <= 0 || box[3] <= 0 || svg.DescendantsAndSelf().Any(ReachesOutside))
        {
            return null;
        }

        var parts = svg.Elements().Where(e => e.Name.LocalName is not ("title" or "desc" or "metadata")).ToList();
        if (parts.Count > 1 && IsWhite(parts[0]) && parts.Skip(1).Any(e => e.Attribute("fill") is not null && !IsWhite(e)))
        {
            parts.RemoveAt(0); // a white tile under a coloured mark is a background, not part of the logo
        }

        var size = Math.Max(box[2], box[3]);
        var group = new XElement(
            svg.Name.Namespace + "g",
            new XAttribute("transform", FormattableString.Invariant($"scale({100 / size}) translate({-box[0] + ((size - box[2]) / 2)} {-box[1] + ((size - box[3]) / 2)})")),
            svg.Attributes().Where(a => a.Name.LocalName is "fill" or "fill-rule" or "clip-rule" || a.Name.LocalName.StartsWith("stroke", StringComparison.Ordinal)));
        if (group.Attribute("fill") is null)
        {
            group.SetAttributeValue("fill", RingArt.Ivory);
        }

        group.Add(parts);
        return group.ToString(SaveOptions.DisableFormatting).Replace("currentColor", RingArt.Ivory);
    }

    private static bool IsWhite(XElement e) => e.Attribute("fill")?.Value.ToLowerInvariant() is "#fff" or "#ffffff" or "white";

    private static bool ReachesOutside(XElement e) =>
        e.Name.LocalName is "script" or "image" or "foreignObject"
        || (e.Name.LocalName == "style" && (e.Value.Contains("@import", StringComparison.OrdinalIgnoreCase) || HasOutsideUrl(e.Value)))
        || e.Attributes().Any(a => (a.Name.LocalName == "href" && !a.Value.StartsWith('#')) || HasOutsideUrl(a.Value));

    private static bool HasOutsideUrl(string value)
    {
        for (var i = value.IndexOf("url(", StringComparison.OrdinalIgnoreCase); i >= 0; i = value.IndexOf("url(", i + 4, StringComparison.OrdinalIgnoreCase))
        {
            if (!value[(i + 4)..].TrimStart(' ', '"', '\'').StartsWith('#'))
            {
                return true;
            }
        }

        return false;
    }
}
