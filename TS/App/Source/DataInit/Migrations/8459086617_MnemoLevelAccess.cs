namespace Migration
{
    /// <summary>
    /// Уровни мнемокода: путь уникален, Grafana читает названия для подписей списков
    /// </summary>
    [FluentMigrator.Migration(84590866170000010, "Name = MnemoLevelAccess; Date = 21.10.2026; Version = 8459086617; AutomaticVersion = 1")]
    public class Migration84590866170000010 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Execute.Sql(@"
CREATE UNIQUE INDEX uk_mnemolevel_mnemocode ON mnemolevel (mnemocode);
GRANT SELECT ON mnemolevel TO ts_viewer;");
        }

        public override void Down()
        {
            Execute.Sql(@"
REVOKE SELECT ON mnemolevel FROM ts_viewer;
DROP INDEX IF EXISTS uk_mnemolevel_mnemocode;");
        }
    }
}
