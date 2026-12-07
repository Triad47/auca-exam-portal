namespace AucaExamPortal.Application.Results;

public readonly record struct ResultCheckpoint(int EntryCount, string LastHash);

public interface IResultCheckpointStore
{
    ResultCheckpoint? Read();
    void Initialize(ResultCheckpoint checkpoint);
    void Append(ResultCheckpoint expected, ResultCheckpoint checkpoint);
}
