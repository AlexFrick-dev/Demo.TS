using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ts.Domain;

namespace Ts.Data.Configurations;

internal sealed class MeasurementConfiguration : IEntityTypeConfiguration<Measurement>
{
    public void Configure(EntityTypeBuilder<Measurement> builder)
    {
        builder.MapTable("measurement");
        builder.Property(x => x.UnitCode).HasColumnName("unitcode").IsRequired();
        builder.Property(x => x.UnitName).HasColumnName("unitname");
        builder.Property(x => x.OperationCode).HasColumnName("operationcode").IsRequired();
        builder.Property(x => x.OperationName).HasColumnName("operationname");
        builder.Property(x => x.ParameterCode).HasColumnName("parametercode").IsRequired();
        builder.Property(x => x.ParameterName).HasColumnName("parametername");
        builder.Property(x => x.UnitMeasure).HasColumnName("unitmeasure");
        builder.Property(x => x.CalculationMethod).HasColumnName("calculationmethod");
        builder.Property(x => x.SignalId).HasColumnName("signal_id");

        builder.HasOne(x => x.Signal).WithMany().HasForeignKey(x => x.SignalId)
            .HasConstraintName("fk_measurement_signal").OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => new { x.UnitCode, x.OperationCode, x.ParameterCode }).IsUnique()
            .HasDatabaseName("uk_measurement_codes");
        builder.HasIndex(x => x.SignalId).HasDatabaseName("ix_measurement_signal");
    }
}
