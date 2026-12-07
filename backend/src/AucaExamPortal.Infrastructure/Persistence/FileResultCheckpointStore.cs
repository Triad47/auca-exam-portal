using System.Globalization;
using System.Text;
using AucaExamPortal.Application.Results;

namespace AucaExamPortal.Infrastructure.Persistence;

public sealed class FileResultCheckpointStore(string path) : IResultCheckpointStore
{
    private const int CountLength = 10;
    private const int RecordLength = CountLength + 1 + 64 + 1;

    public ResultCheckpoint? Read()
    {
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return ReadLast(file);
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public void Initialize(ResultCheckpoint checkpoint)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        Write(file, checkpoint);
    }

    public void Append(ResultCheckpoint expected, ResultCheckpoint checkpoint)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
        if (ReadLast(file) != expected)
        {
            throw new IOException("The saved result checkpoint changed before the mark could be recorded.");
        }

        Write(file, checkpoint);
    }

    private static ResultCheckpoint ReadLast(FileStream file)
    {
        if (file.Length == 0 || file.Length % RecordLength != 0)
        {
            throw new IOException("The saved result checkpoint has an incomplete record.");
        }

        Span<byte> bytes = stackalloc byte[RecordLength];
        file.Seek(-RecordLength, SeekOrigin.End);
        file.ReadExactly(bytes);
        var hash = Encoding.ASCII.GetString(bytes[(CountLength + 1)..^1]);
        if (bytes[CountLength] != ' ' || bytes[^1] != '\n' ||
            !int.TryParse(bytes[..CountLength], NumberStyles.None, CultureInfo.InvariantCulture, out var count) ||
            !hash.All(Uri.IsHexDigit))
        {
            throw new IOException("The saved result checkpoint has an invalid record.");
        }

        return new ResultCheckpoint(count, hash);
    }

    private static void Write(FileStream file, ResultCheckpoint checkpoint)
    {
        var record = string.Create(CultureInfo.InvariantCulture, $"{checkpoint.EntryCount:D10} {checkpoint.LastHash}\n");
        file.Write(Encoding.ASCII.GetBytes(record));
        file.Flush(flushToDisk: true);
    }
}
