namespace Migration
{
    [FluentMigrator.Migration(84909024670000010, "Name = SignalTemplate; Date = 27.11.2026; Version = 8490902467; AutomaticVersion = 1")]
    public class Migration84909024670000010 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("signaltemplate")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("name").AsString().NotNullable()
                .WithColumn("path").AsString().NotNullable()
                .WithColumn("mnemomask").AsString().Nullable()
                .WithColumn("namemask").AsString().Nullable()
                .WithColumn("datatypes").AsString().Nullable()
                .WithColumn("exclude").AsString().Nullable()
                .WithColumn("period").AsInt32().NotNullable()
                .WithColumn("periodfromnode").AsBoolean().NotNullable();
        }
        public override void Down()
        {
            if (Schema.Table("signaltemplate").Exists())
                Delete.Table("signaltemplate");
        }
    }
    [FluentMigrator.Migration(84909024670000020, "Name = SignalTemplate; Date = 27.11.2026; Version = 8490902467; AutomaticVersion = 2")]
    public class Migration84909024670000020 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("opcservertemplate")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("opcserver_id").AsGuid().NotNullable()
                .WithColumn("template_id").AsGuid().NotNullable()
                .WithColumn("position").AsInt32().NotNullable();
        }
        public override void Down()
        {
            if (Schema.Table("opcservertemplate").Exists())
                Delete.Table("opcservertemplate");
        }
    }
    [FluentMigrator.Migration(84909024670000030, "Name = SignalTemplate; Date = 27.11.2026; Version = 8490902467; AutomaticVersion = 3")]
    public class Migration84909024670000030 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Column("template_id").OnTable("signal").AsGuid().Nullable();
        }
        public override void Down()
        {
            if(Schema.Table("signal").Column("template_id").Exists())
                Delete.Column("template_id").FromTable("signal");
        }
    }
    [FluentMigrator.Migration(84909024670000040, "Name = SignalTemplate; Date = 27.11.2026; Version = 8490902467; AutomaticVersion = 4")]
    public class Migration84909024670000040 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("signaltemplate_pk").OnTable("signaltemplate").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("signaltemplate_pk").FromTable("signaltemplate");
        }
    }
    [FluentMigrator.Migration(84909024670000050, "Name = SignalTemplate; Date = 27.11.2026; Version = 8490902467; AutomaticVersion = 5")]
    public class Migration84909024670000050 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("opcservertemplate_pk").OnTable("opcservertemplate").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("opcservertemplate_pk").FromTable("opcservertemplate");
        }
    }
    [FluentMigrator.Migration(84909024670000060, "Name = SignalTemplate; Date = 27.11.2026; Version = 8490902467; AutomaticVersion = 6")]
    public class Migration84909024670000060 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_opcservertemplate_opcserver")
                .FromTable("opcservertemplate").ForeignColumns("opcserver_id")
                .ToTable("opcserver").PrimaryColumns("id")
                .OnDelete(System.Data.Rule.Cascade);
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_opcservertemplate_opcserver").OnTable("opcservertemplate");
        }
    }
    [FluentMigrator.Migration(84909024670000070, "Name = SignalTemplate; Date = 27.11.2026; Version = 8490902467; AutomaticVersion = 7")]
    public class Migration84909024670000070 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_opcservertemplate_template")
                .FromTable("opcservertemplate").ForeignColumns("template_id")
                .ToTable("signaltemplate").PrimaryColumns("id")
                .OnDelete(System.Data.Rule.Cascade);
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_opcservertemplate_template").OnTable("opcservertemplate");
        }
    }
    [FluentMigrator.Migration(84909024670000080, "Name = SignalTemplate; Date = 27.11.2026; Version = 8490902467; AutomaticVersion = 8")]
    public class Migration84909024670000080 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_signal_template")
                .FromTable("signal").ForeignColumns("template_id")
                .ToTable("signaltemplate").PrimaryColumns("id")
                .OnDelete(System.Data.Rule.SetNull);
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_signal_template").OnTable("signal");
        }
    }

    /// <summary>
    /// Шаблоны сигналов: удаление сервера или шаблона убирает привязку, удаление шаблона делает его сигналы ручными (FK выше);
    /// шаблон применён к серверу один раз; индексы по ссылкам
    /// </summary>
    [FluentMigrator.Migration(84909024670000090, "Name = SignalTemplate; Date = 27.11.2026; Version = 8490902467; AutomaticVersion = 9")]
    public class Migration84909024670000090 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Execute.Sql(@"
CREATE UNIQUE INDEX uk_opcservertemplate ON opcservertemplate (opcserver_id, template_id);
CREATE INDEX ix_opcservertemplate_template ON opcservertemplate (template_id);
CREATE INDEX ix_signal_template ON signal (template_id);");
        }

        public override void Down()
        {
            Execute.Sql(@"
DROP INDEX IF EXISTS ix_signal_template;
DROP INDEX IF EXISTS ix_opcservertemplate_template;
DROP INDEX IF EXISTS uk_opcservertemplate;");
        }
    }
}
