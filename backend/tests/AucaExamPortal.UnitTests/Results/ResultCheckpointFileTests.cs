using AucaExamPortal.Application.Results;
using AucaExamPortal.Domain.Results;
using AucaExamPortal.Infrastructure.Persistence;

namespace AucaExamPortal.UnitTests.Results;

public sealed class ResultCheckpointFileTests
{
    [Fact]
    public void Read_IncompleteLastRecord_RefusesToUseThePreviousRecord()
    {
        var path = Path.Combine(Path.GetTempPath(), $"auca-checkpoint-{Guid.NewGuid():N}");
        try
        {
            var genesis = new ResultCheckpoint(0, ResultChain.GenesisHash);
            var next = new ResultCheckpoint(1, new string('a', 64));
            var store = new FileResultCheckpointStore(path);
            store.Initialize(genesis);
            store.Append(genesis, next);
            Assert.Equal(next, new FileResultCheckpointStore(path).Read());
            Assert.Throws<IOException>(() => store.Initialize(genesis));

            File.AppendAllText(path, "0000000002 ");
            Assert.Throws<IOException>(() => store.Read());
        }
        finally
        {
            File.Delete(path);
        }
    }
}
