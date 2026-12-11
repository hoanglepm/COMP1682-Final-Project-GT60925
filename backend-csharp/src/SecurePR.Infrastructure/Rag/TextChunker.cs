namespace SecurePR.Infrastructure.Rag;

public record ChunkResult(string Text, int Index, int TotalChunks);

public static class TextChunker
{
    public static List<ChunkResult> ChunkText(string text, int chunkSize = 1200, int overlap = 200)
    {
        text = (text ?? "").Trim();
        if (string.IsNullOrEmpty(text)) return [];
        if (text.Length <= chunkSize) return [new ChunkResult(text, 0, 1)];

        var segments = FlattenSegments(SplitSegments(text), chunkSize);
        if (segments.Count == 0) return [];

        var chunks = new List<string>();
        var currentParts = new List<string>();
        int currentLen = 0;

        foreach (var seg in segments)
        {
            int addLen = currentLen > 0 ? seg.Length + 1 : seg.Length;
            if (currentLen + addLen > chunkSize && currentParts.Count > 0)
            {
                chunks.Add(string.Join("\n", currentParts));
                var overlapParts = BuildOverlapParts(currentParts, overlap);
                currentParts = [..overlapParts, seg];
                currentLen = currentParts.Sum(p => p.Length) + currentParts.Count - 1;
            }
            else
            {
                currentParts.Add(seg);
                currentLen += addLen;
            }
        }
        if (currentParts.Count > 0) chunks.Add(string.Join("\n", currentParts));

        int total = chunks.Count;
        return chunks.Select((t, i) => new ChunkResult(t, i, total)).ToList();
    }

    private static List<string> SplitSegments(string text) =>
        BlocksToSegments(SplitIntoBlocks(text));

    private static List<string> SplitIntoBlocks(string text)
    {
        var lines = text.Split('\n');
        var blocks = new List<string>();
        var current = new List<string>();
        bool inFence = false;
        char fenceChar = '`';

        void Flush()
        {
            if (current.Count > 0)
            {
                var b = string.Join("\n", current).Trim();
                if (!string.IsNullOrEmpty(b)) blocks.Add(b);
                current.Clear();
            }
        }

        foreach (var line in lines)
        {
            if (!inFence && (line.StartsWith("```") || line.StartsWith("~~~")))
            {
                Flush(); current.Add(line);
                fenceChar = line[0]; inFence = true;
            }
            else if (inFence)
            {
                current.Add(line);
                if (line.TrimStart().StartsWith(new string(fenceChar, 3)))
                { blocks.Add(string.Join("\n", current)); current.Clear(); inFence = false; }
            }
            else if (System.Text.RegularExpressions.Regex.IsMatch(line, @"^#{1,6}\s"))
            { Flush(); current.Add(line); }
            else if (string.IsNullOrWhiteSpace(line)) Flush();
            else current.Add(line);
        }
        Flush();
        return blocks;
    }

    private static List<string> BlocksToSegments(List<string> blocks)
    {
        var segs = new List<string>();
        foreach (var block in blocks)
        {
            if (block.StartsWith("```") || block.StartsWith("~~~") || block.Length <= 300)
                segs.Add(block);
            else
                segs.AddRange(SplitSentences(block));
        }
        return segs;
    }

    private static List<string> SplitSentences(string text)
    {
        var parts = System.Text.RegularExpressions.Regex.Split(
            text, @"(?<=[.!?])\s+(?=[A-Z])");
        return parts.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList();
    }

    private static List<string> FlattenSegments(List<string> segs, int chunkSize)
    {
        var flat = new List<string>();
        foreach (var seg in segs)
        {
            if (seg.Length > chunkSize) flat.AddRange(HardSplit(seg, chunkSize));
            else flat.Add(seg);
        }
        return flat;
    }

    private static List<string> HardSplit(string text, int maxLen)
    {
        var words = text.Split(' ');
        var pieces = new List<string>();
        var buf = "";
        foreach (var word in words)
        {
            var candidate = buf.Length > 0 ? buf + " " + word : word;
            if (candidate.Length > maxLen && buf.Length > 0) { pieces.Add(buf); buf = word; }
            else buf = candidate;
        }
        if (buf.Length > 0) pieces.Add(buf);
        return pieces;
    }

    private static List<string> BuildOverlapParts(List<string> parts, int maxOverlap)
    {
        if (parts.Count == 0 || maxOverlap <= 0) return [];
        var result = new List<string>();
        int len = 0;
        for (int j = parts.Count - 1; j >= 0; j--)
        {
            int addLen = parts[j].Length + (result.Count > 0 ? 1 : 0);
            if (len + addLen > maxOverlap && result.Count > 0) break;
            result.Insert(0, parts[j]);
            len += addLen;
        }
        return result;
    }
}
