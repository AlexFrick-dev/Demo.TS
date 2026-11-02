namespace Migration
{
    [FluentMigrator.Migration(84590075600000010, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 1")]
    public class Migration84590075600000010 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("generator")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("key").AsString().NotNullable()
                .WithColumn("value").AsInt64().Nullable()
                .WithColumn("minvalue").AsInt64().Nullable()
                .WithColumn("maxvalue").AsInt64().Nullable()
                .WithColumn("stepvalue").AsInt64().Nullable()
                .WithColumn("format").AsString(200).Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("generator").Exists())
                Delete.Table("generator");
        }
    }
    [FluentMigrator.Migration(84590075600000020, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 2")]
    public class Migration84590075600000020 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("objecttype")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("name").AsString(50).Nullable()
                .WithColumn("domainname").AsString().NotNullable();
        }
        public override void Down()
        {
            if (Schema.Table("objecttype").Exists())
                Delete.Table("objecttype");
        }
    }
    [FluentMigrator.Migration(84590075600000030, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 3")]
    public class Migration84590075600000030 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("propertyset")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("name").AsString().NotNullable()
                .WithColumn("parent_id").AsGuid().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("propertyset").Exists())
                Delete.Table("propertyset");
        }
    }
    [FluentMigrator.Migration(84590075600000040, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 4")]
    public class Migration84590075600000040 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("propertysetprop")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("propertytype_id").AsGuid().Nullable()
                .WithColumn("value").AsString().Nullable()
                .WithColumn("minvalue").AsDecimal().Nullable()
                .WithColumn("maxvalue").AsDecimal().Nullable()
                .WithColumn("datefrom").AsDateTime().Nullable()
                .WithColumn("dateto").AsDateTime().Nullable()
                .WithColumn("referenceuid").AsGuid().Nullable()
                .WithColumn("referencecode").AsInt32().Nullable()
                .WithColumn("referencename").AsString().Nullable()
                .WithColumn("referenceshortname").AsString().Nullable()
                .WithColumn("propertyset_id").AsGuid().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("propertysetprop").Exists())
                Delete.Table("propertysetprop");
        }
    }
    [FluentMigrator.Migration(84590075600000050, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 5")]
    public class Migration84590075600000050 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("propertytype")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("code").AsInt32().NotNullable()
                .WithColumn("name").AsString().NotNullable()
                .WithColumn("shortname").AsString(50).Nullable()
                .WithColumn("datatype").AsString(255).NotNullable()
                .WithColumn("fieldname").AsString().Nullable()
                .WithColumn("integrationpropertyname").AsString().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("propertytype").Exists())
                Delete.Table("propertytype");
        }
    }
    [FluentMigrator.Migration(84590075600000060, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 6")]
    public class Migration84590075600000060 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("opcserver")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("code").AsInt64().Nullable()
                .WithColumn("shortname").AsString(50).Nullable()
                .WithColumn("name").AsString(500).NotNullable()
                .WithColumn("datefrom").AsDateTime().Nullable()
                .WithColumn("dateto").AsDateTime().Nullable()
                .WithColumn("externalid").AsInt32().Nullable()
                .WithColumn("mnemocode").AsString().Nullable()
                .WithColumn("isimmutable").AsBoolean().Nullable()
                .WithColumn("endpoint").AsString().NotNullable();
        }
        public override void Down()
        {
            if (Schema.Table("opcserver").Exists())
                Delete.Table("opcserver");
        }
    }
    [FluentMigrator.Migration(84590075600000070, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 7")]
    public class Migration84590075600000070 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("signal")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("code").AsInt64().Nullable()
                .WithColumn("shortname").AsString(50).Nullable()
                .WithColumn("name").AsString(500).NotNullable()
                .WithColumn("datefrom").AsDateTime().Nullable()
                .WithColumn("dateto").AsDateTime().Nullable()
                .WithColumn("externalid").AsInt32().Nullable()
                .WithColumn("mnemocode").AsString().Nullable()
                .WithColumn("isimmutable").AsBoolean().Nullable()
                .WithColumn("opcserver_id").AsGuid().NotNullable()
                .WithColumn("address").AsString().NotNullable()
                .WithColumn("period").AsInt32().NotNullable();
        }
        public override void Down()
        {
            if (Schema.Table("signal").Exists())
                Delete.Table("signal");
        }
    }
    [FluentMigrator.Migration(84590075600000080, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 8")]
    public class Migration84590075600000080 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Index("uk_generator_key").OnTable("generator")
                .OnColumn("key").Ascending()
                .WithOptions().Unique();
        }
        public override void Down()
        {
            if (Schema.Table("generator").Index("uk_generator_key").Exists())
                Delete.Index("uk_generator_key").OnTable("generator");
        }
    }
    [FluentMigrator.Migration(84590075600000090, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 9")]
    public class Migration84590075600000090 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("generator_pk").OnTable("generator").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("generator_pk").FromTable("generator");
        }
    }
    [FluentMigrator.Migration(84590075600000100, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 10")]
    public class Migration84590075600000100 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("objecttype_pk").OnTable("objecttype").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("objecttype_pk").FromTable("objecttype");
        }
    }
    [FluentMigrator.Migration(84590075600000110, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 11")]
    public class Migration84590075600000110 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("propertyset_pk").OnTable("propertyset").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("propertyset_pk").FromTable("propertyset");
        }
    }
    [FluentMigrator.Migration(84590075600000120, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 12")]
    public class Migration84590075600000120 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("propertysetprop_pk").OnTable("propertysetprop").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("propertysetprop_pk").FromTable("propertysetprop");
        }
    }
    [FluentMigrator.Migration(84590075600000130, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 13")]
    public class Migration84590075600000130 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("propertytype_pk").OnTable("propertytype").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("propertytype_pk").FromTable("propertytype");
        }
    }
    [FluentMigrator.Migration(84590075600000140, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 14")]
    public class Migration84590075600000140 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("opcserver_pk").OnTable("opcserver").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("opcserver_pk").FromTable("opcserver");
        }
    }
    [FluentMigrator.Migration(84590075600000150, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 15")]
    public class Migration84590075600000150 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("signal_pk").OnTable("signal").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("signal_pk").FromTable("signal");
        }
    }
    [FluentMigrator.Migration(84590075600000160, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 16")]
    public class Migration84590075600000160 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_propertyset_parent")
                .FromTable("propertyset").ForeignColumns("parent_id")
                .ToTable("propertyset").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_propertyset_parent").OnTable("propertyset");
        }
    }
    [FluentMigrator.Migration(84590075600000170, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 17")]
    public class Migration84590075600000170 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_propsetprop_proptype")
                .FromTable("propertysetprop").ForeignColumns("propertytype_id")
                .ToTable("propertytype").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_propsetprop_proptype").OnTable("propertysetprop");
        }
    }
    [FluentMigrator.Migration(84590075600000180, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 18")]
    public class Migration84590075600000180 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_propertysetprop_propertyset")
                .FromTable("propertysetprop").ForeignColumns("propertyset_id")
                .ToTable("propertyset").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_propertysetprop_propertyset").OnTable("propertysetprop");
        }
    }
    [FluentMigrator.Migration(84590075600000190, "Name = Initial; Date = 21.10.2026; Version = 8459007560; AutomaticVersion = 19")]
    public class Migration84590075600000190 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_signal_opcserver")
                .FromTable("signal").ForeignColumns("opcserver_id")
                .ToTable("opcserver").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_signal_opcserver").OnTable("signal");
        }
    }
}