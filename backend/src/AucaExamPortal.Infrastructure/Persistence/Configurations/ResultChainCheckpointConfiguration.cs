using AucaExamPortal.Domain.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

internal sealed class ResultChainCheckpointConfiguration : IEntityTypeConfiguration<ResultChainCheckpoint>
{
    public void Configure(EntityTypeBuilder<ResultChainCheckpoint> builder)
    {
        builder.Property(checkpoint => checkpoint.Id).ValueGeneratedNever();
        builder.Property(checkpoint => checkpoint.LastHash).HasMaxLength(64).IsFixedLength().IsConcurrencyToken();
        builder.HasData(new ResultChainCheckpoint());
    }
}
