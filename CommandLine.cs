using System.Text;

namespace LineUniq;

public static class CommandLine
{
    public const string Help = """
        line-uniq — keep the first occurrence of each text line

        Usage: line-uniq [--ignore-case] [--trim] [--stats] [file|-]

          --ignore-case  Compare keys using ordinal, culture-independent case folding
          --trim         Trim leading/trailing whitespace from comparison keys
          --stats        Print read/unique/duplicate counts to stderr
          --help, -h     Show this help
          --             Stop option parsing for filenames beginning with '-'

        No file, or '-' reads stdin. Unique original lines go to stdout.
        No input file is modified. Exit 0: success; exit 2: usage or I/O error.
        """;

    public static int Run(string[] args, TextReader input, TextWriter output, TextWriter errors)
    {
        try
        {
            bool ignoreCase = false, trim = false, stats = false, afterSeparator = false;
            string? filename = null;
            foreach (var arg in args)
            {
                if (!afterSeparator)
                {
                    switch (arg)
                    {
                        case "--help":
                        case "-h": output.WriteLine(Help); return 0;
                        case "--ignore-case": ignoreCase = true; continue;
                        case "--trim": trim = true; continue;
                        case "--stats": stats = true; continue;
                        case "--": afterSeparator = true; continue;
                    }
                    if (arg.StartsWith('-') && arg != "-") throw new ArgumentException($"Unknown option: {arg}");
                }
                if (filename is not null) throw new ArgumentException("Provide one input file, or omit it to read stdin.");
                filename = arg;
            }

            var options = new DedupOptions(ignoreCase, trim);
            DedupStats counts;
            if (filename is null or "-") counts = LineDeduplicator.Process(input, output, options);
            else
            {
                using var file = new StreamReader(filename, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true);
                counts = LineDeduplicator.Process(file, output, options);
            }
            output.Flush();
            if (stats) errors.WriteLine($"read={counts.Read} unique={counts.Written} duplicates={counts.Duplicates}");
            return 0;
        }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"line-uniq: {error.Message}");
            return 2;
        }
    }
}
