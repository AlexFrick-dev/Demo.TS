namespace Migration
{
    /// <summary>
    /// Измерения: Grafana читает их для дашборда измерений
    /// </summary>
    [FluentMigrator.Migration(84597571390000010, "Name = MeasurementAccess; Date = 22.10.2026; Version = 8459757139; AutomaticVersion = 1")]
    public class Migration84597571390000010 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Execute.Sql("GRANT SELECT ON measurement TO ts_viewer;");
        }

        public override void Down()
        {
            Execute.Sql("REVOKE SELECT ON measurement FROM ts_viewer;");
        }
    }
}
