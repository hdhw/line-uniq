# line-uniq

Deduplicate text lines while keeping the first occurrence and original order. Useful for URL lists, log extracts, names, and pasted data that is too annoying to clean by hand.

Written in C# for **.NET 8**, with no NuGet dependencies. Streams input; only distinct comparison keys stay in memory. Input files are never modified.

## Build and run

```sh
git clone https://github.com/hdhw/line-uniq.git
cd line-uniq
dotnet build --configuration Release
dotnet bin/Release/net8.0/line-uniq.dll --help
dotnet bin/Release/net8.0/line-uniq.dll input.txt > unique.txt
```

You need the .NET 8 SDK to build. The checked-in SDK selection accepts installed .NET 8 feature updates. The package-source configuration is empty because all dependencies come with the SDK.

No filename, or `-`, reads standard input:

```sh
cat input.txt | dotnet bin/Release/net8.0/line-uniq.dll --ignore-case --trim --stats
```

PowerShell can use `Get-Content input.txt` in place of `cat input.txt`. For direct UTF-8 file decoding, pass the filename instead of piping through a shell.

With this input:

```text
  Alpha
alpha
BETA
beta
```

`--ignore-case --trim` emits:

```text
  Alpha
BETA
```

The first line's spaces are preserved. `--stats` writes `read=4 unique=2 duplicates=2` to stderr; stdout contains only unique lines.

| Option | Meaning |
| --- | --- |
| `--ignore-case` | Compare using ordinal, culture-independent case rules |
| `--trim` | Trim Unicode whitespace from comparison keys |
| `--stats` | Print read, unique, and duplicate counts to stderr |
| `--help`, `-h` | Show usage |
| `--` | Stop option parsing; e.g. `-- --stats` reads a file named `--stats` |

Options can appear before or after the one input path. Exit **0** means successful processing; exit **2** means invalid arguments, decoding failure, or I/O failure. Errors go to stderr. A read or write error can leave partial stdout.

## Text semantics and limits

- Case and whitespace comparisons are exact unless the corresponding option is enabled. Keys are never Unicode-normalized; composed and decomposed accents remain different.
- Blank lines participate in deduplication. Empty input emits nothing. CR, LF, and CRLF are accepted as input terminators.
- Output uses the operating system's newline and ends each emitted line with a newline, including an unterminated final input line. Original line content is preserved, rather than the original terminator bytes.
- File input defaults to strict UTF-8 and detects UTF BOMs. Standard input/output use UTF-8; stdout has no BOM. Shell redirection encoding can vary, especially in older Windows PowerShell.
- Memory grows with the total size of unique keys. This does not sort, approximate, or spill to disk; a huge distinct-line set needs enough RAM.
- It is a text utility, so binary data and records with embedded newlines are outside its scope.

Redirect output to a different path from the input: a shell opens its redirection target before this program can read it.

## Development

```sh
dotnet run --project tests/LineUniq.Tests.csproj
dotnet format whitespace --folder --include LineDeduplicator.cs CommandLine.cs Program.cs tests/Program.cs
```

The standalone console harness needs no test packages. Its 15 regressions cover order, blank lines, line endings, Unicode/culture, BOMs, invalid UTF-8, file preservation, CLI errors, option-looking filenames, and a real subprocess's stdout/stderr. CI runs on Linux and Windows with .NET 8.

MIT licensed, copyright 2026 bymire. See [LICENSE](LICENSE).
