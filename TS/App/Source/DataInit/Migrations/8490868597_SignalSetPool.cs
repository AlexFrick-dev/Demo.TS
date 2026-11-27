namespace Migration
{
    [FluentMigrator.Migration(84908685970000010, "Name = SignalSetPool; Date = 27.11.2026; Version = 8490868597; AutomaticVersion = 1")]
    public class Migration84908685970000010 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Alter.Column("panel_id").OnTable("signalsetitem").AsGuid().Nullable();
        }
        public override void Down()
        {
            Alter.Column("panel_id").OnTable("signalsetitem").AsGuid().NotNullable();
        }
    }
    [FluentMigrator.Migration(84908685970000020, "Name = SignalSetPool; Date = 27.11.2026; Version = 8490868597; AutomaticVersion = 2")]
    public class Migration84908685970000020 : FluentMigrator.Migration
    {
        public override void Up()
        {
            // Набор у существующих строк — набор их панели; затем столбец обязателен
            Create.Column("signalset_id").OnTable("signalsetitem").AsGuid().Nullable();
            Execute.Sql(@"
UPDATE signalsetitem i SET signalset_id = p.signalset_id FROM signalsetpanel p WHERE p.id = i.panel_id;
ALTER TABLE signalsetitem ALTER COLUMN signalset_id SET NOT NULL;");
        }
        public override void Down()
        {
            if(Schema.Table("signalsetitem").Column("signalset_id").Exists())
                Delete.Column("signalset_id").FromTable("signalsetitem");
        }
    }
    [FluentMigrator.Migration(84908685970000030, "Name = SignalSetPool; Date = 27.11.2026; Version = 8490868597; AutomaticVersion = 3")]
    public class Migration84908685970000030 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_signalsetitem_signalset")
                .FromTable("signalsetitem").ForeignColumns("signalset_id")
                .ToTable("signalset").PrimaryColumns("id")
                .OnDelete(System.Data.Rule.Cascade);
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_signalsetitem_signalset").OnTable("signalsetitem");
        }
    }

    /// <summary>
    /// Сигнал входит в набор один раз: повторы с разных панелей схлопываются в первый по панели и порядку
    /// </summary>
    [FluentMigrator.Migration(84908685970000040, "Name = SignalSetPool; Date = 27.11.2026; Version = 8490868597; AutomaticVersion = 4")]
    public class Migration84908685970000040 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Execute.Sql(@"
DELETE FROM signalsetitem i
USING (
    SELECT i.id, row_number() OVER (PARTITION BY i.signalset_id, i.signal_id ORDER BY p.position, i.position) AS n
    FROM signalsetitem i
    LEFT JOIN signalsetpanel p ON p.id = i.panel_id
) d
WHERE d.id = i.id AND d.n > 1;
CREATE UNIQUE INDEX uk_signalsetitem_signal ON signalsetitem (signalset_id, signal_id);");
        }

        public override void Down()
        {
            Execute.Sql("DROP INDEX IF EXISTS uk_signalsetitem_signal;");
        }
    }
}
