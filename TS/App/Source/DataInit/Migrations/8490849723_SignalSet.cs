namespace Migration
{
    [FluentMigrator.Migration(84908497230000010, "Name = SignalSet; Date = 27.11.2026; Version = 8490849723; AutomaticVersion = 1")]
    public class Migration84908497230000010 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("signalset")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("name").AsString().NotNullable()
                .WithColumn("description").AsString().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("signalset").Exists())
                Delete.Table("signalset");
        }
    }
    [FluentMigrator.Migration(84908497230000020, "Name = SignalSet; Date = 27.11.2026; Version = 8490849723; AutomaticVersion = 2")]
    public class Migration84908497230000020 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("signalsetpanel")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("signalset_id").AsGuid().NotNullable()
                .WithColumn("position").AsInt32().NotNullable()
                .WithColumn("title").AsString().Nullable()
                .WithColumn("kind").AsInt32().NotNullable()
                .WithColumn("width").AsInt32().NotNullable()
                .WithColumn("height").AsInt32().NotNullable();
        }
        public override void Down()
        {
            if (Schema.Table("signalsetpanel").Exists())
                Delete.Table("signalsetpanel");
        }
    }
    [FluentMigrator.Migration(84908497230000030, "Name = SignalSet; Date = 27.11.2026; Version = 8490849723; AutomaticVersion = 3")]
    public class Migration84908497230000030 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("signalsetitem")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("panel_id").AsGuid().NotNullable()
                .WithColumn("signal_id").AsGuid().NotNullable()
                .WithColumn("position").AsInt32().NotNullable();
        }
        public override void Down()
        {
            if (Schema.Table("signalsetitem").Exists())
                Delete.Table("signalsetitem");
        }
    }
    [FluentMigrator.Migration(84908497230000040, "Name = SignalSet; Date = 27.11.2026; Version = 8490849723; AutomaticVersion = 4")]
    public class Migration84908497230000040 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("signalset_pk").OnTable("signalset").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("signalset_pk").FromTable("signalset");
        }
    }
    [FluentMigrator.Migration(84908497230000050, "Name = SignalSet; Date = 27.11.2026; Version = 8490849723; AutomaticVersion = 5")]
    public class Migration84908497230000050 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("signalsetpanel_pk").OnTable("signalsetpanel").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("signalsetpanel_pk").FromTable("signalsetpanel");
        }
    }
    [FluentMigrator.Migration(84908497230000060, "Name = SignalSet; Date = 27.11.2026; Version = 8490849723; AutomaticVersion = 6")]
    public class Migration84908497230000060 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("signalsetitem_pk").OnTable("signalsetitem").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("signalsetitem_pk").FromTable("signalsetitem");
        }
    }
    [FluentMigrator.Migration(84908497230000070, "Name = SignalSet; Date = 27.11.2026; Version = 8490849723; AutomaticVersion = 7")]
    public class Migration84908497230000070 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_signalsetpanel_signalset")
                .FromTable("signalsetpanel").ForeignColumns("signalset_id")
                .ToTable("signalset").PrimaryColumns("id")
                .OnDelete(System.Data.Rule.Cascade);
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_signalsetpanel_signalset").OnTable("signalsetpanel");
        }
    }
    [FluentMigrator.Migration(84908497230000080, "Name = SignalSet; Date = 27.11.2026; Version = 8490849723; AutomaticVersion = 8")]
    public class Migration84908497230000080 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_signalsetitem_panel")
                .FromTable("signalsetitem").ForeignColumns("panel_id")
                .ToTable("signalsetpanel").PrimaryColumns("id")
                .OnDelete(System.Data.Rule.Cascade);
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_signalsetitem_panel").OnTable("signalsetitem");
        }
    }
    [FluentMigrator.Migration(84908497230000090, "Name = SignalSet; Date = 27.11.2026; Version = 8490849723; AutomaticVersion = 9")]
    public class Migration84908497230000090 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_signalsetitem_signal")
                .FromTable("signalsetitem").ForeignColumns("signal_id")
                .ToTable("signal").PrimaryColumns("id")
                .OnDelete(System.Data.Rule.Cascade);
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_signalsetitem_signal").OnTable("signalsetitem");
        }
    }

    /// <summary>
    /// Наборы сигналов: удаление набора, панели или сигнала каскадом убирает зависимые строки (FK выше);
    /// индексы по ссылкам; Grafana читает наборы для дашбордов, которые генерирует модуль
    /// </summary>
    [FluentMigrator.Migration(84908497230000100, "Name = SignalSet; Date = 27.11.2026; Version = 8490849723; AutomaticVersion = 10")]
    public class Migration84908497230000100 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Execute.Sql(@"
CREATE INDEX ix_signalsetpanel_signalset ON signalsetpanel (signalset_id);
CREATE INDEX ix_signalsetitem_panel ON signalsetitem (panel_id);
CREATE INDEX ix_signalsetitem_signal ON signalsetitem (signal_id);
GRANT SELECT ON signalset, signalsetpanel, signalsetitem TO ts_viewer;");
        }

        public override void Down()
        {
            Execute.Sql(@"
REVOKE SELECT ON signalset, signalsetpanel, signalsetitem FROM ts_viewer;
DROP INDEX IF EXISTS ix_signalsetitem_signal;
DROP INDEX IF EXISTS ix_signalsetitem_panel;
DROP INDEX IF EXISTS ix_signalsetpanel_signalset;");
        }
    }
}
