namespace Migration
{
    [FluentMigrator.Migration(84597302430000010, "Name = Measurement; Date = 22.10.2026; Version = 8459730243; AutomaticVersion = 1")]
    public class Migration84597302430000010 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("measurement")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("unitcode").AsString().NotNullable()
                .WithColumn("unitname").AsString().Nullable()
                .WithColumn("operationcode").AsString().NotNullable()
                .WithColumn("operationname").AsString().Nullable()
                .WithColumn("parametercode").AsString().NotNullable()
                .WithColumn("parametername").AsString().Nullable()
                .WithColumn("unitmeasure").AsString().Nullable()
                .WithColumn("calculationmethod").AsInt32().NotNullable()
                .WithColumn("signal_id").AsGuid().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("measurement").Exists())
                Delete.Table("measurement");
        }
    }
    [FluentMigrator.Migration(84597302430000020, "Name = Measurement; Date = 22.10.2026; Version = 8459730243; AutomaticVersion = 2")]
    public class Migration84597302430000020 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("measurement_pk").OnTable("measurement").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("measurement_pk").FromTable("measurement");
        }
    }
    [FluentMigrator.Migration(84597302430000030, "Name = Measurement; Date = 22.10.2026; Version = 8459730243; AutomaticVersion = 3")]
    public class Migration84597302430000030 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_measurement_signal")
                .FromTable("measurement").ForeignColumns("signal_id")
                .ToTable("signal").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_measurement_signal").OnTable("measurement");
        }
    }

    /// <summary>
    /// Измерения: тройка кодов уникальна, поиск по сигналу — для запрета удаления используемого сигнала
    /// </summary>
    [FluentMigrator.Migration(84597302430000040, "Name = Measurement; Date = 22.10.2026; Version = 8459730243; AutomaticVersion = 4")]
    public class Migration84597302430000040 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Execute.Sql(@"
CREATE UNIQUE INDEX uk_measurement_codes ON measurement (unitcode, operationcode, parametercode);
CREATE INDEX ix_measurement_signal ON measurement (signal_id);");
        }

        public override void Down()
        {
            Execute.Sql(@"
DROP INDEX IF EXISTS ix_measurement_signal;
DROP INDEX IF EXISTS uk_measurement_codes;");
        }
    }
}