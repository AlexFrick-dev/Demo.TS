using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ts.Domain;

namespace Ts.Data.Configurations;

internal sealed class SignalSetConfiguration : IEntityTypeConfiguration<SignalSet>
{
    public void Configure(EntityTypeBuilder<SignalSet> builder)
    {
        builder.MapTable("signalset");
        builder.Property(x => x.Name).HasColumnName("name").IsRequired();
        builder.Property(x => x.Description).HasColumnName("description");
    }
}

internal sealed class SignalSetPanelConfiguration : IEntityTypeConfiguration<SignalSetPanel>
{
    public void Configure(EntityTypeBuilder<SignalSetPanel> builder)
    {
        builder.MapTable("signalsetpanel");
        builder.Property(x => x.SignalSetId).HasColumnName("signalset_id");
        builder.Property(x => x.Position).HasColumnName("position");
        builder.Property(x => x.Title).HasColumnName("title");
        builder.Property(x => x.Kind).HasColumnName("kind");
        builder.Property(x => x.Width).HasColumnName("width");
        builder.Property(x => x.Height).HasColumnName("height");
        builder.Property(x => x.X).HasColumnName("x");
        builder.Property(x => x.Y).HasColumnName("y");

        builder.HasOne(x => x.SignalSet).WithMany().HasForeignKey(x => x.SignalSetId)
            .HasConstraintName("fk_signalsetpanel_signalset").OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.SignalSetId).HasDatabaseName("ix_signalsetpanel_signalset");
    }
}

internal sealed class SignalSetItemConfiguration : IEntityTypeConfiguration<SignalSetItem>
{
    public void Configure(EntityTypeBuilder<SignalSetItem> builder)
    {
        builder.MapTable("signalsetitem");
        builder.Property(x => x.SignalSetId).HasColumnName("signalset_id");
        builder.Property(x => x.PanelId).HasColumnName("panel_id");
        builder.Property(x => x.SignalId).HasColumnName("signal_id");
        builder.Property(x => x.Position).HasColumnName("position");

        builder.HasOne(x => x.SignalSet).WithMany().HasForeignKey(x => x.SignalSetId)
            .HasConstraintName("fk_signalsetitem_signalset").OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Panel).WithMany().HasForeignKey(x => x.PanelId)
            .HasConstraintName("fk_signalsetitem_panel").OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Signal).WithMany().HasForeignKey(x => x.SignalId)
            .HasConstraintName("fk_signalsetitem_signal").OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.SignalSetId, x.SignalId }).IsUnique().HasDatabaseName("uk_signalsetitem_signal");
        builder.HasIndex(x => x.PanelId).HasDatabaseName("ix_signalsetitem_panel");
        builder.HasIndex(x => x.SignalId).HasDatabaseName("ix_signalsetitem_signal");
    }
}
