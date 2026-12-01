using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ts.Domain;

namespace Ts.Data.Configurations;

internal sealed class SignalTemplateConfiguration : IEntityTypeConfiguration<SignalTemplate>
{
    public void Configure(EntityTypeBuilder<SignalTemplate> builder)
    {
        builder.MapTable("signaltemplate");
        builder.Property(x => x.Name).HasColumnName("name").IsRequired();
        builder.Property(x => x.Path).HasColumnName("path").IsRequired();
        builder.Property(x => x.MnemoMask).HasColumnName("mnemomask");
        builder.Property(x => x.NameMask).HasColumnName("namemask");
        builder.Property(x => x.DataTypes).HasColumnName("datatypes");
        builder.Property(x => x.Exclude).HasColumnName("exclude");
        builder.ComplexProperty(x => x.Settings, s =>
        {
            s.Property(x => x.Period).HasColumnName("period");
            s.Property(x => x.PeriodFromNode).HasColumnName("periodfromnode");
        });
    }
}

internal sealed class OpcServerTemplateConfiguration : IEntityTypeConfiguration<OpcServerTemplate>
{
    public void Configure(EntityTypeBuilder<OpcServerTemplate> builder)
    {
        builder.MapTable("opcservertemplate");
        builder.Property(x => x.OpcServerId).HasColumnName("opcserver_id");
        builder.Property(x => x.TemplateId).HasColumnName("template_id");
        builder.Property(x => x.Position).HasColumnName("position");

        builder.HasOne(x => x.OpcServer).WithMany().HasForeignKey(x => x.OpcServerId)
            .HasConstraintName("fk_opcservertemplate_opcserver").OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Template).WithMany().HasForeignKey(x => x.TemplateId)
            .HasConstraintName("fk_opcservertemplate_template").OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.OpcServerId, x.TemplateId }).IsUnique().HasDatabaseName("uk_opcservertemplate");
        builder.HasIndex(x => x.TemplateId).HasDatabaseName("ix_opcservertemplate_template");
    }
}
