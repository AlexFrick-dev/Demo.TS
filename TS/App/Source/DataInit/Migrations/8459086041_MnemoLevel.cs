namespace Migration
{
    [FluentMigrator.Migration(84590860410000010, "Name = MnemoLevel; Date = 21.10.2026; Version = 8459086041; AutomaticVersion = 1")]
    public class Migration84590860410000010 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("mnemolevel")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("code").AsInt64().Nullable()
                .WithColumn("shortname").AsString(50).Nullable()
                .WithColumn("name").AsString(500).NotNullable()
                .WithColumn("datefrom").AsDateTime().Nullable()
                .WithColumn("dateto").AsDateTime().Nullable()
                .WithColumn("externalid").AsInt32().Nullable()
                .WithColumn("mnemocode").AsString().Nullable()
                .WithColumn("isimmutable").AsBoolean().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("mnemolevel").Exists())
                Delete.Table("mnemolevel");
        }
    }
    [FluentMigrator.Migration(84590860410000020, "Name = MnemoLevel; Date = 21.10.2026; Version = 8459086041; AutomaticVersion = 2")]
    public class Migration84590860410000020 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("mnemolevel_pk").OnTable("mnemolevel").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("mnemolevel_pk").FromTable("mnemolevel");
        }
    }
}