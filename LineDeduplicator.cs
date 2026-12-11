namespace LineUniq;

public sealed record DedupOptions(bool IgnoreCase = false, bool TrimKeys = false);
public sealed record DedupStats(long Read, long Written)
{
    public long Duplicates => Read - Written;
}

/// <summary>Streaming first-occurrence line deduplication. Stores keys, never rewrites input.</summary>
public static class LineDeduplicator
{
    public static DedupStats Process(TextReader input, TextWriter output, DedupOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        options ??= new DedupOptions();
        var keys = new HashSet<string>(options.IgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        long read = 0;
        long written = 0;
        string? line;
        while ((line = input.ReadLine()) is not null)
        {
            read++;
            var key = options.TrimKeys ? line.Trim() : line;
            if (!keys.Add(key)) continue;
            output.WriteLine(line);
            written++;
        }
        return new DedupStats(read, written);
    }
}
