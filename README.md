# LogLens

Count repeated messages in a local log file and see which ones show up most often. One C# file, no packages.

## Run it

With the .NET 10 SDK:

```sh
dotnet run --file LogLens.cs -- sample.log --level error --top 3
```

```text
    3  Connection timed out
    1  Queue is full
```

Each line uses `timestamp | level | message`. The timestamp is read as text, not parsed. Any further pipes stay in the message. Blank lines are ignored, and malformed lines are counted on standard error.

Omit `--level` to count all levels together. Levels match without regard to case; messages match exactly after trimming. The default `--top` is 10. Ties are sorted by message.

LogLens reads the file one line at a time, keeps one dictionary entry per distinct message, then sorts the counts. It never writes to the log.
