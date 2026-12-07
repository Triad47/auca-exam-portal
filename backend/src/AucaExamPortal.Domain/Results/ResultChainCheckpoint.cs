namespace AucaExamPortal.Domain.Results;

public sealed class ResultChainCheckpoint
{
    public const int SingletonId = 1;

    public int Id { get; private set; } = SingletonId;

    public int EntryCount { get; private set; }

    public string LastHash { get; private set; } = ResultChain.GenesisHash;

    public bool ExternalCheckpointEnabled { get; private set; }

    public void EnableExternalCheckpoint() => ExternalCheckpointEnabled = true;

    public void Append(ResultEntry entry)
    {
        if (entry.PreviousHash != LastHash)
        {
            throw new InvalidOperationException("The result must follow the saved checkpoint.");
        }

        EntryCount++;
        LastHash = entry.Hash;
    }
}
