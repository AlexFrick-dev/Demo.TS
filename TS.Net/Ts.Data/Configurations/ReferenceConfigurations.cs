using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ts.Domain;

namespace Ts.Data.Configurations;

internal sealed class OpcServerConfiguration : IEntityTypeConfiguration<OpcServer>
{
    public void Configure(EntityTypeBuilder<OpcServer> builder)
    {
        builder.MapReference("opcserver");
        builder.Property(x => x.Endpoint).HasColumnName("endpoint").IsRequired();
    }
}

internal sealed class MnemoLevelConfiguration : IEntityTypeConfiguration<MnemoLevel>
{
    public void Configure(EntityTypeBuilder<MnemoLevel> builder)
    {
        builder.MapReference("mnemolevel");
        builder.HasIndex(x => x.MnemoCode).IsUnique().HasDatabaseName("uk_mnemolevel_mnemocode");
    }
}

internal sealed class SignalConfiguration : IEntityTypeConfiguration<Signal>
{
    public void Configure(EntityTypeBuilder<Signal> builder)
    {
        builder.MapReference("signal");
        builder.Property(x => x.StateMappingsJson).HasColumnName("state_mappings").HasColumnType("jsonb");
        builder.Property(x => x.OpcServerId).HasColumnName("opcserver_id");
        builder.Property(x => x.Address).HasColumnName("address").IsRequired();
        builder.Property(x => x.Period).HasColumnName("period");
        builder.Property(x => x.TemplateId).HasColumnName("template_id");

        builder.HasOne(x => x.OpcServer).WithMany().HasForeignKey(x => x.OpcServerId)
            .HasConstraintName("fk_signal_opcserver").OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.Template).WithMany().HasForeignKey(x => x.TemplateId)
            .HasConstraintName("fk_signal_template").OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("uk_signal_code");
        builder.HasIndex(x => x.MnemoCode).IsUnique().HasDatabaseName("uk_signal_mnemocode");
        builder.HasIndex(x => new { x.OpcServerId, x.Address }).IsUnique().HasDatabaseName("uk_signal_opcserver_address");
        builder.HasIndex(x => x.TemplateId).HasDatabaseName("ix_signal_template");
    }
}
