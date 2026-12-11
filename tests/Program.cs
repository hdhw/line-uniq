using System.Diagnostics;
using System.Globalization;
using System.Text;
using LineUniq;

var passed = 0;
var failed = 0;
void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
}
void Check(string name, Action test)
{
    try { test(); passed++; Console.WriteLine($"PASS {name}"); }
    catch (Exception error) { failed++; Console.Error.WriteLine($"FAIL {name}: {error}"); }
}
(int Exit, string Output, string Error) Run(string text, params string[] args)
{
    using var output = new StringWriter { NewLine = "\n" };
    using var errors = new StringWriter { NewLine = "\n" };
    var code = CommandLine.Run(args, new StringReader(text), output, errors);
    return (code, output.ToString(), errors.ToString());
}

Check("keeps first occurrence and preserves order", () =>
{
    var result = Run("red\nblue\nred\ngreen\nblue\n");
    Equal(0, result.Exit);
    Equal("red\nblue\ngreen\n", result.Output);
    Equal("", result.Error);
});
Check("empty input has no phantom blank line", () => Equal("", Run("").Output));
Check("CRLF, CR, and final unterminated lines normalize output", () => Equal("a\nb\nc\n", Run("a\r\nb\ra\nc").Output));
Check("blank lines deduplicate independently of other lines", () => Equal("\n \na\n", Run("\n \n\na\na\n").Output));
Check("trim and case flags change keys while preserving first original line", () =>
{
    var result = Run("  Alpha  \nalpha\nBETA\nbeta \n", "--ignore-case", "--trim", "--stats");
    Equal("  Alpha  \nBETA\n", result.Output);
    Equal("read=4 unique=2 duplicates=2\n", result.Error);
});
Check("default case and whitespace comparisons are exact", () => Equal("A\na\n A\n", Run("A\na\n A\nA\n").Output));
Check("ordinal comparison is independent of Turkish culture", () =>
{
    var previous = CultureInfo.CurrentCulture;
    try { CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR"); Equal("I\n\u0131\n\u0130\n", Run("I\ni\n\u0131\n\u0130\n", "--ignore-case").Output); }
    finally { CultureInfo.CurrentCulture = previous; }
});
Check("unicode whitespace trimming preserves original unicode text", () => Equal("\u2003caf\u00e9\u2003\n", Run("\u2003caf\u00e9\u2003\ncaf\u00e9\n", "--trim").Output));
Check("stdin dash and help", () =>
{
    Equal("x\n", Run("x\nx", "-").Output);
    var help = Run("not consumed", "--help");
    Equal(0, help.Exit);
    Equal(true, help.Output.Contains("Usage:"));
});
Check("unknown options and extra inputs fail before producing output", () =>
{
    foreach (var args in new[] { new[] { "--wat" }, new[] { "one", "two" } })
    {
        var result = Run("x", args);
        Equal(2, result.Exit);
        Equal("", result.Output);
    }
});
var temporary = Path.Combine(Path.GetTempPath(), "line-uniq-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temporary);
try
{
    Check("file inputs preserve source bytes and UTF-8 text", () =>
    {
        var file = Path.Combine(temporary, "lines.txt");
        var bytes = Encoding.UTF8.GetBytes("\u732b\r\ncat\r\n\u732b");
        File.WriteAllBytes(file, bytes);
        Equal("\u732b\ncat\n", Run("ignored", file).Output);
        Equal(true, bytes.SequenceEqual(File.ReadAllBytes(file)));
    });
    Check("UTF-8 BOM is detected and does not enter the first key", () =>
    {
        var file = Path.Combine(temporary, "bom.txt");
        File.WriteAllBytes(file, [0xef, 0xbb, 0xbf, (byte)'a', 10, (byte)'a']);
        Equal("a\n", Run("", file).Output);
    });
    Check("missing input and invalid UTF-8 return exit 2", () =>
    {
        Equal(2, Run("", Path.Combine(temporary, "missing")).Exit);
        var file = Path.Combine(temporary, "invalid.txt");
        File.WriteAllBytes(file, [0xff, 0xff, 0xff]);
        Equal(2, Run("", file).Exit);
    });
    Check("separator permits an option-looking filename", () =>
    {
        var previous = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = temporary;
            File.WriteAllText("--stats", "z\nz");
            Equal("z\n", Run("", "--", "--stats").Output);
        }
        finally { Environment.CurrentDirectory = previous; }
    });
    Check("real CLI redirects clean UTF-8 stdout and separate statistics", () =>
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            UseShellExecute = false
        };
        start.ArgumentList.Add(typeof(LineDeduplicator).Assembly.Location);
        start.ArgumentList.Add("--stats");
        using var child = Process.Start(start) ?? throw new Exception("Could not launch CLI");
        var outputTask = child.StandardOutput.ReadToEndAsync();
        var errorTask = child.StandardError.ReadToEndAsync();
        child.StandardInput.Write("caf\u00e9\ncaf\u00e9\n\u732b\n");
        child.StandardInput.Close();
        if (!child.WaitForExit(15000)) { child.Kill(true); throw new Exception("CLI timed out"); }
        Equal(0, child.ExitCode);
        Equal($"caf\u00e9{Environment.NewLine}\u732b{Environment.NewLine}", outputTask.GetAwaiter().GetResult());
        Equal($"read=3 unique=2 duplicates=1{Environment.NewLine}", errorTask.GetAwaiter().GetResult());
    });
}
finally { Directory.Delete(temporary, recursive: true); }

Console.WriteLine($"{passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
