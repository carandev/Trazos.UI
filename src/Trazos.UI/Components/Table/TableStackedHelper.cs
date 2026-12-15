using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;

namespace Trazos.UI.Components;

// BL0006 warns against inspecting RenderTreeFrame/RenderTreeBuilder.GetFrames directly.
// We suppress it here because TableStackedHelper only runs when Stacked != TableStackedMode.Never
// to derive data-label text from TableHeader and inject stacked ARIA roles without JS.
#pragma warning disable BL0006
internal static partial class TableStackedHelper
{
    [GeneratedRegex(@"<th(\b[^>]*)>(.*?)</th>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex HeaderMarkupRegex();

    [GeneratedRegex(@"\bcolspan\s*=\s*[""']?(\d+)[""']?", RegexOptions.IgnoreCase)]
    private static partial Regex ColspanAttrRegex();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"<(td|th|tr)(\b[^>]*)>", RegexOptions.IgnoreCase)]
    private static partial Regex CellOrRowOpenTagRegex();

    public static IReadOnlyList<string?> ExtractHeaderLabels(RenderFragment? header)
    {
        if (header is null)
        {
            return Array.Empty<string?>();
        }

        var builder = new RenderTreeBuilder();
        header(builder);
        var frames = builder.GetFrames();
        var labels = new List<string?>();
        CollectHeaderLabels(frames.Array, 0, frames.Count, labels);
        return labels;
    }

    public static bool HasSortHeader(RenderFragment? header)
    {
        if (header is null)
        {
            return false;
        }

        var builder = new RenderTreeBuilder();
        header(builder);
        var frames = builder.GetFrames();
        return ContainsSortHeader(frames.Array, 0, frames.Count);
    }

    private static bool ContainsSortHeader(RenderTreeFrame[] frames, int start, int end)
    {
        int i = start;
        while (i < end)
        {
            ref readonly var frame = ref frames[i];
            switch (frame.FrameType)
            {
                case RenderTreeFrameType.Component:
                {
                    int subtreeEnd = i + frame.ComponentSubtreeLength;
                    if (frame.ComponentType == typeof(SortHeader))
                    {
                        return true;
                    }

                    for (int j = i + 1; j < subtreeEnd; j++)
                    {
                        if (frames[j].FrameType == RenderTreeFrameType.Attribute &&
                            string.Equals(frames[j].AttributeName, "ChildContent", StringComparison.Ordinal) &&
                            frames[j].AttributeValue is RenderFragment childContent &&
                            HasSortHeader(childContent))
                        {
                            return true;
                        }
                    }

                    i = subtreeEnd;
                    break;
                }
                case RenderTreeFrameType.Element:
                {
                    int subtreeEnd = i + frame.ElementSubtreeLength;
                    if (string.Equals(frame.ElementName, "th", StringComparison.OrdinalIgnoreCase))
                    {
                        int attrIdx = i + 1;
                        while (attrIdx < subtreeEnd && frames[attrIdx].FrameType == RenderTreeFrameType.Attribute)
                        {
                            if (string.Equals(frames[attrIdx].AttributeName, "class", StringComparison.OrdinalIgnoreCase) &&
                                frames[attrIdx].AttributeValue?.ToString() is { } cls &&
                                cls.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("trazos-sort-header", StringComparer.Ordinal))
                            {
                                return true;
                            }

                            attrIdx++;
                        }
                    }

                    if (ContainsSortHeader(frames, i + 1, subtreeEnd))
                    {
                        return true;
                    }

                    i = subtreeEnd;
                    break;
                }
                case RenderTreeFrameType.Region:
                {
                    int subtreeEnd = i + frame.RegionSubtreeLength;
                    if (ContainsSortHeader(frames, i + 1, subtreeEnd))
                    {
                        return true;
                    }

                    i = subtreeEnd;
                    break;
                }
                case RenderTreeFrameType.Markup:
                {
                    if (frame.MarkupContent.Contains("trazos-sort-header", StringComparison.Ordinal))
                    {
                        return true;
                    }

                    i++;
                    break;
                }
                default:
                    i++;
                    break;
            }
        }

        return false;
    }

    private static void CollectHeaderLabels(RenderTreeFrame[] frames, int start, int end, List<string?> labels)
    {
        int i = start;
        while (i < end)
        {
            ref readonly var frame = ref frames[i];
            switch (frame.FrameType)
            {
                case RenderTreeFrameType.Element:
                {
                    int subtreeEnd = i + frame.ElementSubtreeLength;
                    if (string.Equals(frame.ElementName, "th", StringComparison.OrdinalIgnoreCase))
                    {
                        int span = 1;
                        int attrIdx = i + 1;
                        while (attrIdx < subtreeEnd && frames[attrIdx].FrameType == RenderTreeFrameType.Attribute)
                        {
                            if (string.Equals(frames[attrIdx].AttributeName, "colspan", StringComparison.OrdinalIgnoreCase) &&
                                int.TryParse(frames[attrIdx].AttributeValue?.ToString(), out int parsedSpan) &&
                                parsedSpan > 1)
                            {
                                span = parsedSpan;
                            }

                            attrIdx++;
                        }

                        var sb = new StringBuilder();
                        CollectText(frames, i + 1, subtreeEnd, sb);
                        labels.Add(NormalizeLabel(sb.ToString()));
                        for (int s = 1; s < span; s++)
                        {
                            labels.Add(null);
                        }
                    }
                    else
                    {
                        CollectHeaderLabels(frames, i + 1, subtreeEnd, labels);
                    }

                    i = subtreeEnd;
                    break;
                }
                case RenderTreeFrameType.Component:
                {
                    int subtreeEnd = i + frame.ComponentSubtreeLength;
                    if (frame.ComponentType == typeof(SortHeader))
                    {
                        string? text = null;
                        for (int j = i + 1; j < subtreeEnd; j++)
                        {
                            if (frames[j].FrameType == RenderTreeFrameType.Attribute &&
                                string.Equals(frames[j].AttributeName, "ChildContent", StringComparison.Ordinal) &&
                                frames[j].AttributeValue is RenderFragment childContent)
                            {
                                text = ExtractFragmentText(childContent);
                                break;
                            }
                        }

                        labels.Add(NormalizeLabel(text));
                    }
                    else
                    {
                        for (int j = i + 1; j < subtreeEnd; j++)
                        {
                            if (frames[j].FrameType == RenderTreeFrameType.Attribute &&
                                string.Equals(frames[j].AttributeName, "ChildContent", StringComparison.Ordinal) &&
                                frames[j].AttributeValue is RenderFragment childContent)
                            {
                                var childBuilder = new RenderTreeBuilder();
                                childContent(childBuilder);
                                var childFrames = childBuilder.GetFrames();
                                CollectHeaderLabels(childFrames.Array, 0, childFrames.Count, labels);
                            }
                        }
                    }

                    i = subtreeEnd;
                    break;
                }
                case RenderTreeFrameType.Region:
                {
                    int subtreeEnd = i + frame.RegionSubtreeLength;
                    CollectHeaderLabels(frames, i + 1, subtreeEnd, labels);
                    i = subtreeEnd;
                    break;
                }
                case RenderTreeFrameType.Markup:
                {
                    var matches = HeaderMarkupRegex().Matches(frame.MarkupContent);
                    foreach (Match match in matches)
                    {
                        int span = ParseColspan(match.Groups[1].Value);
                        var plain = WebUtility.HtmlDecode(HtmlTagRegex().Replace(match.Groups[2].Value, string.Empty));
                        labels.Add(NormalizeLabel(plain));
                        for (int s = 1; s < span; s++)
                        {
                            labels.Add(null);
                        }
                    }

                    i++;
                    break;
                }
                default:
                    i++;
                    break;
            }
        }
    }

    private static string ExtractFragmentText(RenderFragment fragment)
    {
        var builder = new RenderTreeBuilder();
        fragment(builder);
        var frames = builder.GetFrames();
        var sb = new StringBuilder();
        CollectText(frames.Array, 0, frames.Count, sb);
        return sb.ToString();
    }

    private static void CollectText(RenderTreeFrame[] frames, int start, int end, StringBuilder sb)
    {
        int i = start;
        while (i < end)
        {
            ref readonly var frame = ref frames[i];
            switch (frame.FrameType)
            {
                case RenderTreeFrameType.Text:
                    sb.Append(frame.TextContent);
                    i++;
                    break;
                case RenderTreeFrameType.Markup:
                    sb.Append(WebUtility.HtmlDecode(HtmlTagRegex().Replace(frame.MarkupContent, string.Empty)));
                    i++;
                    break;
                case RenderTreeFrameType.Component:
                {
                    int subtreeEnd = i + frame.ComponentSubtreeLength;
                    for (int j = i + 1; j < subtreeEnd; j++)
                    {
                        if (frames[j].FrameType == RenderTreeFrameType.Attribute &&
                            string.Equals(frames[j].AttributeName, "ChildContent", StringComparison.Ordinal) &&
                            frames[j].AttributeValue is RenderFragment childContent)
                        {
                            sb.Append(ExtractFragmentText(childContent));
                        }
                    }

                    i = subtreeEnd;
                    break;
                }
                default:
                    i++;
                    break;
            }
        }
    }

    private static string? NormalizeLabel(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }

    public static RenderFragment WithStackedHeaderRoles(RenderFragment header) => target =>
    {
        var source = new RenderTreeBuilder();
        header(source);
        var frames = source.GetFrames();
        target.OpenRegion(0);
        int seq = 0;
        int col = 0;
        ReplayRange(frames.Array, 0, frames.Count, target, ref seq, ref col, Array.Empty<string?>(), injectDataLabel: false, injectRoles: true);
        target.CloseRegion();
    };

    public static RenderFragment WithStackedRowAttributes(RenderFragment row, IReadOnlyList<string?> labels, bool injectDataLabel) => target =>
    {
        var source = new RenderTreeBuilder();
        row(source);
        var frames = source.GetFrames();
        target.OpenRegion(0);
        int seq = 0;
        int col = 0;
        ReplayRange(frames.Array, 0, frames.Count, target, ref seq, ref col, labels, injectDataLabel, injectRoles: true);
        target.CloseRegion();
    };

    private static void ReplayRange(
        RenderTreeFrame[] frames,
        int start,
        int end,
        RenderTreeBuilder target,
        ref int seq,
        ref int col,
        IReadOnlyList<string?> labels,
        bool injectDataLabel,
        bool injectRoles)
    {
        int i = start;
        while (i < end)
        {
            ref readonly var frame = ref frames[i];
            switch (frame.FrameType)
            {
                case RenderTreeFrameType.Element:
                {
                    int subtreeEnd = i + frame.ElementSubtreeLength;
                    string tag = frame.ElementName;
                    bool isTd = string.Equals(tag, "td", StringComparison.OrdinalIgnoreCase);
                    bool isTh = string.Equals(tag, "th", StringComparison.OrdinalIgnoreCase);
                    bool isTr = string.Equals(tag, "tr", StringComparison.OrdinalIgnoreCase);

                    target.OpenElement(seq++, tag);

                    bool hasDataLabel = false;
                    bool hasRole = false;
                    int span = 1;
                    int attrEnd = i + 1;
                    while (attrEnd < subtreeEnd && frames[attrEnd].FrameType == RenderTreeFrameType.Attribute)
                    {
                        ref readonly var attr = ref frames[attrEnd];
                        if (string.Equals(attr.AttributeName, "data-label", StringComparison.OrdinalIgnoreCase))
                        {
                            hasDataLabel = true;
                        }
                        else if (string.Equals(attr.AttributeName, "role", StringComparison.OrdinalIgnoreCase))
                        {
                            hasRole = true;
                        }
                        else if (string.Equals(attr.AttributeName, "colspan", StringComparison.OrdinalIgnoreCase) &&
                                 int.TryParse(attr.AttributeValue?.ToString(), out int parsedSpan) &&
                                 parsedSpan > 1)
                        {
                            span = parsedSpan;
                        }

                        target.AddAttribute(seq++, attr.AttributeName, attr.AttributeValue);
                        attrEnd++;
                    }

                    if (injectRoles && !hasRole)
                    {
                        if (isTd)
                        {
                            target.AddAttribute(seq++, "role", "cell");
                        }
                        else if (isTh)
                        {
                            target.AddAttribute(seq++, "role", "columnheader");
                        }
                        else if (isTr)
                        {
                            target.AddAttribute(seq++, "role", "row");
                        }
                    }

                    if (injectDataLabel && isTd && !hasDataLabel && col < labels.Count)
                    {
                        string? label = labels[col];
                        if (!string.IsNullOrEmpty(label))
                        {
                            target.AddAttribute(seq++, "data-label", label);
                        }
                    }

                    if (isTd)
                    {
                        col += span;
                    }

                    int childCol = 0;
                    ReplayRange(frames, attrEnd, subtreeEnd, target, ref seq, ref childCol, labels, injectDataLabel: false, injectRoles: injectRoles);
                    target.CloseElement();
                    i = subtreeEnd;
                    break;
                }
                case RenderTreeFrameType.Component:
                {
                    int subtreeEnd = i + frame.ComponentSubtreeLength;
                    bool isTableCell = frame.ComponentType == typeof(TableCell);

                    target.OpenComponent(seq++, frame.ComponentType);
                    bool hasExplicitLabel = false;
                    int span = 1;
                    int attrEnd = i + 1;
                    while (attrEnd < subtreeEnd && frames[attrEnd].FrameType == RenderTreeFrameType.Attribute)
                    {
                        ref readonly var attr = ref frames[attrEnd];
                        if (string.Equals(attr.AttributeName, "Label", StringComparison.Ordinal) ||
                            string.Equals(attr.AttributeName, "data-label", StringComparison.OrdinalIgnoreCase))
                        {
                            hasExplicitLabel = attr.AttributeValue is string s && !string.IsNullOrEmpty(s);
                        }
                        else if (string.Equals(attr.AttributeName, "colspan", StringComparison.OrdinalIgnoreCase) &&
                                 int.TryParse(attr.AttributeValue?.ToString(), out int parsedSpan) &&
                                 parsedSpan > 1)
                        {
                            span = parsedSpan;
                        }

                        target.AddAttribute(seq++, attr.AttributeName, attr.AttributeValue);
                        attrEnd++;
                    }

                    if (injectDataLabel && isTableCell && !hasExplicitLabel && col < labels.Count)
                    {
                        string? label = labels[col];
                        if (!string.IsNullOrEmpty(label))
                        {
                            target.AddAttribute(seq++, "data-label", label);
                        }
                    }

                    if (isTableCell)
                    {
                        col += span;
                    }

                    target.CloseComponent();
                    i = subtreeEnd;
                    break;
                }
                case RenderTreeFrameType.Region:
                {
                    int subtreeEnd = i + frame.RegionSubtreeLength;
                    target.OpenRegion(seq++);
                    ReplayRange(frames, i + 1, subtreeEnd, target, ref seq, ref col, labels, injectDataLabel, injectRoles);
                    target.CloseRegion();
                    i = subtreeEnd;
                    break;
                }
                case RenderTreeFrameType.Text:
                    target.AddContent(seq++, frame.TextContent);
                    i++;
                    break;
                case RenderTreeFrameType.Markup:
                {
                    string markup = frame.MarkupContent;
                    if (injectRoles || injectDataLabel)
                    {
                        int localCol = col;
                        markup = CellOrRowOpenTagRegex().Replace(markup, match =>
                        {
                            string tag = match.Groups[1].Value;
                            string attrs = match.Groups[2].Value;
                            var extra = new StringBuilder();
                            bool isTd = tag.Equals("td", StringComparison.OrdinalIgnoreCase);
                            bool isTh = tag.Equals("th", StringComparison.OrdinalIgnoreCase);
                            bool isTr = tag.Equals("tr", StringComparison.OrdinalIgnoreCase);

                            if (injectRoles && !attrs.Contains("role=", StringComparison.OrdinalIgnoreCase))
                            {
                                if (isTd) extra.Append(" role=\"cell\"");
                                else if (isTh) extra.Append(" role=\"columnheader\"");
                                else if (isTr) extra.Append(" role=\"row\"");
                            }

                            if (injectDataLabel && isTd)
                            {
                                if (!attrs.Contains("data-label=", StringComparison.OrdinalIgnoreCase) &&
                                    localCol < labels.Count &&
                                    !string.IsNullOrEmpty(labels[localCol]))
                                {
                                    extra.Append(" data-label=\"");
                                    extra.Append(WebUtility.HtmlEncode(labels[localCol]));
                                    extra.Append('"');
                                }

                                localCol += ParseColspan(attrs);
                            }

                            return extra.Length == 0 ? match.Value : $"<{tag}{attrs}{extra}>";
                        });
                        col = localCol;
                    }

                    target.AddMarkupContent(seq++, markup);
                    i++;
                    break;
                }
                default:
                    i++;
                    break;
            }
        }
    }

    private static int ParseColspan(string attrs)
    {
        var match = ColspanAttrRegex().Match(attrs);
        return match.Success && int.TryParse(match.Groups[1].Value, out int parsed) && parsed > 1 ? parsed : 1;
    }
}
#pragma warning restore BL0006
