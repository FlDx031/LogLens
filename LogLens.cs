using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

const string usage = "Usage: LogLens <file> [--level <level>] [--top <count>]";

if (args.Length == 1 && args[0] is "--help" or "-h")
{
    Console.WriteLine(usage);
    return 0;
}

if (args.Length == 0 || args[0].StartsWith("--", StringComparison.Ordinal))
    return Fail(usage, 2);

string path = args[0];
string? level = null;
int top = 10;

for (int i = 1; i < args.Length; i += 2)
{
    if (i + 1 == args.Length)
        return Fail($"Missing value for {args[i]}.", 2);

    string value = args[i + 1].Trim();
    switch (args[i])
    {
        case "--level" when value.Length > 0 && !value.StartsWith("--", StringComparison.Ordinal):
            level = value;
            break;
        case "--level":
            return Fail("--level needs a name, such as ERROR.", 2);
        case "--top" when int.TryParse(value, out top) && top > 0:
            break;
        case "--top":
            return Fail("--top must be a positive integer.", 2);
        default:
            return Fail($"Unknown option: {args[i]}.", 2);
    }
}

var counts = new Dictionary<string, long>(StringComparer.Ordinal);
long skipped = 0;

try
{
    foreach (string line in File.ReadLines(path))
    {
        if (string.IsNullOrWhiteSpace(line))
            continue;

        var fields = line.Split('|', 3, StringSplitOptions.TrimEntries);
        if (fields.Length != 3 || fields.Any(string.IsNullOrEmpty))
        {
            skipped++;
            continue;
        }

        if (level != null && !level.Equals(fields[1], StringComparison.OrdinalIgnoreCase))
            continue;

        counts.TryGetValue(fields[2], out long count);
        counts[fields[2]] = count + 1;
    }
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
{
    return Fail($"Could not read log: {error.Message}", 1);
}

foreach (var entry in counts.OrderByDescending(pair => pair.Value)
                            .ThenBy(pair => pair.Key, StringComparer.Ordinal).Take(top))
    Console.WriteLine($"{entry.Value,5}  {entry.Key}");

if (counts.Count == 0)
    Console.WriteLine("No matching log entries.");
if (skipped > 0)
    Console.Error.WriteLine($"Skipped {skipped} malformed line(s).");

return 0;

static int Fail(string message, int exitCode)
{
    Console.Error.WriteLine(message);
    return exitCode;
}
