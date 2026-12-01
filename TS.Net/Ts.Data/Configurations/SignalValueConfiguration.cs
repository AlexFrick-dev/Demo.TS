using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ts.Domain;

namespace Ts.Data.Configurations;

/// <summary>
/// Гипертаблица <c>signalvalue</c>: в модели только для чтения, создаётся SQL в миграции.
/// </summary>
internal sealed class SignalValueConfiguration : IEntityTypeConfiguration<SignalValue>
{
    public void Configure(EntityTypeBuilder<SignalValue> builder)
    {
        builder.ToTable("signalvalue", t => t.ExcludeFromMigrations());
        builder.HasNoKey();
        builder.Property(x => x.Time).HasColumnName("time");
        builder.Property(x => x.Signal).HasColumnName("signal");
        builder.Property(x => x.Value).HasColumnName("value");
        builder.Property(x => x.Quality).HasColumnName("quality");
    }
}
