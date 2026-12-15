using System.IO;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Outline;

namespace LunarisPDF.Services;

public sealed class OutlineEntry
{
    public string Title { get; init; } = string.Empty;
    public int PageNumber { get; init; } = 1;
    public int Depth { get; init; } = 0;
    public bool IsUserBookmark { get; init; } = false;
    public string DisplayTitle => new string(' ', Math.Min(Depth, 4) * 3) + Title;
    public string PageLabel => $"p. {PageNumber}";
}

/// <summary>
/// Safely extracts hierarchical PDF Table of Contents (Bookmarks) offline using PdfPig.
/// Caps recursion depth and node count to guard against malformed or cyclic PDF outlines.
/// </summary>
public static class PdfOutlineService
{
    private const int MaxDepth = 6;
    private const int MaxNodes = 2000;

    public static List<OutlineEntry> ExtractOutline(string filePath, int pageCount)
    {
        var result = new List<OutlineEntry>();
        try
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath)) return result;
            using var doc = PdfDocument.Open(filePath);
            if (!doc.TryGetBookmarks(out var bookmarks) || bookmarks == null) return result;
            foreach (var root in bookmarks.Roots)
            {
                WalkNode(root, 0, pageCount, result);
                if (result.Count >= MaxNodes) break;
            }
        }
        catch { }
        return result;
    }

    private static void WalkNode(BookmarkNode node, int depth, int pageCount, List<OutlineEntry> output)
    {
        if (depth > MaxDepth || output.Count >= MaxNodes) return;
        string title = (node.Title ?? string.Empty).Trim();
        int page = 1;
        if (node is DocumentBookmarkNode docNode)
            page = Math.Clamp(docNode.PageNumber, 1, Math.Max(1, pageCount));

        if (!string.IsNullOrWhiteSpace(title))
            output.Add(new OutlineEntry { Title = title, PageNumber = page, Depth = depth });

        if (node.Children != null)
        {
            foreach (var child in node.Children)
            {
                WalkNode(child, depth + 1, pageCount, output);
                if (output.Count >= MaxNodes) break;
            }
        }
    }
}
