namespace Migration
{
    [FluentMigrator.Migration(84589232940000010, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 1")]
    public class Migration84589232940000010 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000020, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 2")]
    public class Migration84589232940000020 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000030, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 3")]
    public class Migration84589232940000030 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000040, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 4")]
    public class Migration84589232940000040 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000050, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 5")]
    public class Migration84589232940000050 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000060, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 6")]
    public class Migration84589232940000060 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("traceableitembaseprop")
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
                .WithColumn("traceableitem_id").AsGuid().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("traceableitembaseprop").Exists())
                Delete.Table("traceableitembaseprop");
        }
    }
    [FluentMigrator.Migration(84589232940000070, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 7")]
    public class Migration84589232940000070 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("dateshift")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("datebegin").AsDateTime().NotNullable()
                .WithColumn("shift").AsInt32().NotNullable()
                .WithColumn("beginsec").AsInt32().NotNullable()
                .WithColumn("periodsec").AsInt32().NotNullable();
        }
        public override void Down()
        {
            if (Schema.Table("dateshift").Exists())
                Delete.Table("dateshift");
        }
    }
    [FluentMigrator.Migration(84589232940000080, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 8")]
    public class Migration84589232940000080 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("unitrelation")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("sourceunit_id").AsGuid().Nullable()
                .WithColumn("destinationunit_id").AsGuid().Nullable()
                .WithColumn("description").AsString().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("unitrelation").Exists())
                Delete.Table("unitrelation");
        }
    }
    [FluentMigrator.Migration(84589232940000090, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 9")]
    public class Migration84589232940000090 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("technologicaloperationparameter")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("class").AsString().NotNullable()
                .WithColumn("technologicaloperation_id").AsGuid().Nullable()
                .WithColumn("technologicalparameter_id").AsGuid().Nullable()
                .WithColumn("ischange").AsBoolean().Nullable()
                .WithColumn("changefieldname").AsString().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("technologicaloperationparameter").Exists())
                Delete.Table("technologicaloperationparameter");
        }
    }
    [FluentMigrator.Migration(84589232940000100, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 10")]
    public class Migration84589232940000100 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("technologicaloperationunit")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("class").AsString().NotNullable()
                .WithColumn("unit_id").AsGuid().Nullable()
                .WithColumn("technologicaloperation_id").AsGuid().Nullable()
                .WithColumn("type").AsString(255).NotNullable();
        }
        public override void Down()
        {
            if (Schema.Table("technologicaloperationunit").Exists())
                Delete.Table("technologicaloperationunit");
        }
    }
    [FluentMigrator.Migration(84589232940000110, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 11")]
    public class Migration84589232940000110 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("technologicalparametercalcmethod")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("class").AsString().NotNullable()
                .WithColumn("unit_id").AsGuid().Nullable()
                .WithColumn("technologicaloperation_id").AsGuid().Nullable()
                .WithColumn("technologicalparameter_id").AsGuid().Nullable()
                .WithColumn("calculationmethod").AsString(255).NotNullable();
        }
        public override void Down()
        {
            if (Schema.Table("technologicalparametercalcmethod").Exists())
                Delete.Table("technologicalparametercalcmethod");
        }
    }
    [FluentMigrator.Migration(84589232940000120, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 12")]
    public class Migration84589232940000120 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("technologicalparametervalue")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("class").AsString().NotNullable()
                .WithColumn("unit_id").AsGuid().Nullable()
                .WithColumn("technologicalparameter_id").AsGuid().Nullable()
                .WithColumn("value").AsString().Nullable()
                .WithColumn("date").AsDateTime().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("technologicalparametervalue").Exists())
                Delete.Table("technologicalparametervalue");
        }
    }
    [FluentMigrator.Migration(84589232940000130, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 13")]
    public class Migration84589232940000130 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("traceableitem")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("class").AsString().NotNullable()
                .WithColumn("type_id").AsGuid().Nullable()
                .WithColumn("status").AsInt32().Nullable()
                .WithColumn("l1id").AsInt64().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("traceableitem").Exists())
                Delete.Table("traceableitem");
        }
    }
    [FluentMigrator.Migration(84589232940000140, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 14")]
    public class Migration84589232940000140 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("unitmeasure")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("code").AsInt64().Nullable()
                .WithColumn("shortname").AsString(50).Nullable()
                .WithColumn("name").AsString(500).NotNullable()
                .WithColumn("datefrom").AsDateTime().Nullable()
                .WithColumn("dateto").AsDateTime().Nullable()
                .WithColumn("externalid").AsInt32().Nullable()
                .WithColumn("mnemocode").AsString().Nullable()
                .WithColumn("isimmutable").AsBoolean().Nullable()
                .WithColumn("precision").AsInt32().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("unitmeasure").Exists())
                Delete.Table("unitmeasure");
        }
    }
    [FluentMigrator.Migration(84589232940000150, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 15")]
    public class Migration84589232940000150 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("unittype")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("code").AsInt64().Nullable()
                .WithColumn("shortname").AsString(50).Nullable()
                .WithColumn("name").AsString(500).NotNullable()
                .WithColumn("datefrom").AsDateTime().Nullable()
                .WithColumn("dateto").AsDateTime().Nullable()
                .WithColumn("externalid").AsInt32().Nullable()
                .WithColumn("mnemocode").AsString().Nullable()
                .WithColumn("isimmutable").AsBoolean().Nullable()
                .WithColumn("unitkind").AsString(255).NotNullable();
        }
        public override void Down()
        {
            if (Schema.Table("unittype").Exists())
                Delete.Table("unittype");
        }
    }
    [FluentMigrator.Migration(84589232940000160, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 16")]
    public class Migration84589232940000160 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("traceableitemtype")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("class").AsString().NotNullable()
                .WithColumn("code").AsInt64().Nullable()
                .WithColumn("shortname").AsString(50).Nullable()
                .WithColumn("name").AsString(500).NotNullable()
                .WithColumn("datefrom").AsDateTime().Nullable()
                .WithColumn("dateto").AsDateTime().Nullable()
                .WithColumn("externalid").AsInt32().Nullable()
                .WithColumn("mnemocode").AsString().Nullable()
                .WithColumn("isimmutable").AsBoolean().Nullable()
                .WithColumn("displaynoformat").AsString().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("traceableitemtype").Exists())
                Delete.Table("traceableitemtype");
        }
    }
    [FluentMigrator.Migration(84589232940000170, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 17")]
    public class Migration84589232940000170 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("technologicaloperation")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("class").AsString().NotNullable()
                .WithColumn("code").AsInt64().Nullable()
                .WithColumn("shortname").AsString(50).Nullable()
                .WithColumn("name").AsString(500).NotNullable()
                .WithColumn("datefrom").AsDateTime().Nullable()
                .WithColumn("dateto").AsDateTime().Nullable()
                .WithColumn("externalid").AsInt32().Nullable()
                .WithColumn("mnemocode").AsString().Nullable()
                .WithColumn("isimmutable").AsBoolean().Nullable()
                .WithColumn("parent_id").AsGuid().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("technologicaloperation").Exists())
                Delete.Table("technologicaloperation");
        }
    }
    [FluentMigrator.Migration(84589232940000180, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 18")]
    public class Migration84589232940000180 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("technologicalparameter")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("class").AsString().NotNullable()
                .WithColumn("code").AsInt64().Nullable()
                .WithColumn("shortname").AsString(50).Nullable()
                .WithColumn("name").AsString(500).NotNullable()
                .WithColumn("datefrom").AsDateTime().Nullable()
                .WithColumn("dateto").AsDateTime().Nullable()
                .WithColumn("externalid").AsInt32().Nullable()
                .WithColumn("mnemocode").AsString().Nullable()
                .WithColumn("isimmutable").AsBoolean().Nullable()
                .WithColumn("unitmeasure_id").AsGuid().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("technologicalparameter").Exists())
                Delete.Table("technologicalparameter");
        }
    }
    [FluentMigrator.Migration(84589232940000190, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 19")]
    public class Migration84589232940000190 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Table("unit")
                .WithColumn("id").AsGuid().NotNullable()
                .WithColumn("class").AsString().NotNullable()
                .WithColumn("code").AsInt64().Nullable()
                .WithColumn("shortname").AsString(50).Nullable()
                .WithColumn("name").AsString(500).NotNullable()
                .WithColumn("datefrom").AsDateTime().Nullable()
                .WithColumn("dateto").AsDateTime().Nullable()
                .WithColumn("externalid").AsInt32().Nullable()
                .WithColumn("mnemocode").AsString().Nullable()
                .WithColumn("isimmutable").AsBoolean().Nullable()
                .WithColumn("parent_id").AsGuid().Nullable()
                .WithColumn("unittype_id").AsGuid().Nullable()
                .WithColumn("unitkind").AsString(255).NotNullable()
                .WithColumn("productionnumber").AsInt32().Nullable()
                .WithColumn("orderno").AsInt32().Nullable()
                .WithColumn("isincoming").AsBoolean().Nullable()
                .WithColumn("isoutgoing").AsBoolean().Nullable()
                .WithColumn("isautomaticarchiving").AsBoolean().Nullable()
                .WithColumn("isrejectproduct").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("isproductmovementhistory").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("traceableitemtype_id").AsGuid().Nullable();
        }
        public override void Down()
        {
            if (Schema.Table("unit").Exists())
                Delete.Table("unit");
        }
    }
    [FluentMigrator.Migration(84589232940000200, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 20")]
    public class Migration84589232940000200 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000210, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 21")]
    public class Migration84589232940000210 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.Index("idx_tecparval_dat").OnTable("technologicalparametervalue")
                .OnColumn("unit_id").Ascending()
                .OnColumn("technologicalparameter_id").Ascending()
                .OnColumn("date").Ascending();
        }
        public override void Down()
        {
            if (Schema.Table("technologicalparametervalue").Index("idx_tecparval_dat").Exists())
                Delete.Index("idx_tecparval_dat").OnTable("technologicalparametervalue");
        }
    }
    [FluentMigrator.Migration(84589232940000220, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 22")]
    public class Migration84589232940000220 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000230, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 23")]
    public class Migration84589232940000230 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000240, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 24")]
    public class Migration84589232940000240 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000250, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 25")]
    public class Migration84589232940000250 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000260, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 26")]
    public class Migration84589232940000260 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000270, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 27")]
    public class Migration84589232940000270 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("traceableitembaseprop_pk").OnTable("traceableitembaseprop").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("traceableitembaseprop_pk").FromTable("traceableitembaseprop");
        }
    }
    [FluentMigrator.Migration(84589232940000280, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 28")]
    public class Migration84589232940000280 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("dateshift_pk").OnTable("dateshift").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("dateshift_pk").FromTable("dateshift");
        }
    }
    [FluentMigrator.Migration(84589232940000290, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 29")]
    public class Migration84589232940000290 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("unitrelation_pk").OnTable("unitrelation").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("unitrelation_pk").FromTable("unitrelation");
        }
    }
    [FluentMigrator.Migration(84589232940000300, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 30")]
    public class Migration84589232940000300 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("technologicaloperationparameter_pk").OnTable("technologicaloperationparameter").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("technologicaloperationparameter_pk").FromTable("technologicaloperationparameter");
        }
    }
    [FluentMigrator.Migration(84589232940000310, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 31")]
    public class Migration84589232940000310 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("technologicaloperationunit_pk").OnTable("technologicaloperationunit").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("technologicaloperationunit_pk").FromTable("technologicaloperationunit");
        }
    }
    [FluentMigrator.Migration(84589232940000320, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 32")]
    public class Migration84589232940000320 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("technologicalparametercalcmethod_pk").OnTable("technologicalparametercalcmethod").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("technologicalparametercalcmethod_pk").FromTable("technologicalparametercalcmethod");
        }
    }
    [FluentMigrator.Migration(84589232940000330, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 33")]
    public class Migration84589232940000330 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("technologicalparametervalue_pk").OnTable("technologicalparametervalue").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("technologicalparametervalue_pk").FromTable("technologicalparametervalue");
        }
    }
    [FluentMigrator.Migration(84589232940000340, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 34")]
    public class Migration84589232940000340 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("traceableitem_pk").OnTable("traceableitem").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("traceableitem_pk").FromTable("traceableitem");
        }
    }
    [FluentMigrator.Migration(84589232940000350, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 35")]
    public class Migration84589232940000350 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("unitmeasure_pk").OnTable("unitmeasure").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("unitmeasure_pk").FromTable("unitmeasure");
        }
    }
    [FluentMigrator.Migration(84589232940000360, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 36")]
    public class Migration84589232940000360 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("unittype_pk").OnTable("unittype").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("unittype_pk").FromTable("unittype");
        }
    }
    [FluentMigrator.Migration(84589232940000370, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 37")]
    public class Migration84589232940000370 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("traceableitemtype_pk").OnTable("traceableitemtype").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("traceableitemtype_pk").FromTable("traceableitemtype");
        }
    }
    [FluentMigrator.Migration(84589232940000380, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 38")]
    public class Migration84589232940000380 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("technologicaloperation_pk").OnTable("technologicaloperation").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("technologicaloperation_pk").FromTable("technologicaloperation");
        }
    }
    [FluentMigrator.Migration(84589232940000390, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 39")]
    public class Migration84589232940000390 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("technologicalparameter_pk").OnTable("technologicalparameter").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("technologicalparameter_pk").FromTable("technologicalparameter");
        }
    }
    [FluentMigrator.Migration(84589232940000400, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 40")]
    public class Migration84589232940000400 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.PrimaryKey("unit_pk").OnTable("unit").Columns(new[]{"id"});
        }
        public override void Down()
        {
            Delete.PrimaryKey("unit_pk").FromTable("unit");
        }
    }
    [FluentMigrator.Migration(84589232940000410, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 41")]
    public class Migration84589232940000410 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000420, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 42")]
    public class Migration84589232940000420 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000430, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 43")]
    public class Migration84589232940000430 : FluentMigrator.Migration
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
    [FluentMigrator.Migration(84589232940000440, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 44")]
    public class Migration84589232940000440 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_traitebaspro_protyp")
                .FromTable("traceableitembaseprop").ForeignColumns("propertytype_id")
                .ToTable("propertytype").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_traitebaspro_protyp").OnTable("traceableitembaseprop");
        }
    }
    [FluentMigrator.Migration(84589232940000450, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 45")]
    public class Migration84589232940000450 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_traceableitem_properties")
                .FromTable("traceableitembaseprop").ForeignColumns("traceableitem_id")
                .ToTable("traceableitem").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_traceableitem_properties").OnTable("traceableitembaseprop");
        }
    }
    [FluentMigrator.Migration(84589232940000460, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 46")]
    public class Migration84589232940000460 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_unitrelation_sourceunit")
                .FromTable("unitrelation").ForeignColumns("sourceunit_id")
                .ToTable("unit").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_unitrelation_sourceunit").OnTable("unitrelation");
        }
    }
    [FluentMigrator.Migration(84589232940000470, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 47")]
    public class Migration84589232940000470 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_unirel_desuni")
                .FromTable("unitrelation").ForeignColumns("destinationunit_id")
                .ToTable("unit").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_unirel_desuni").OnTable("unitrelation");
        }
    }
    [FluentMigrator.Migration(84589232940000480, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 48")]
    public class Migration84589232940000480 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_tecopepar_tecope")
                .FromTable("technologicaloperationparameter").ForeignColumns("technologicaloperation_id")
                .ToTable("technologicaloperation").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_tecopepar_tecope").OnTable("technologicaloperationparameter");
        }
    }
    [FluentMigrator.Migration(84589232940000490, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 49")]
    public class Migration84589232940000490 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_tecopepar_tecpar")
                .FromTable("technologicaloperationparameter").ForeignColumns("technologicalparameter_id")
                .ToTable("technologicalparameter").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_tecopepar_tecpar").OnTable("technologicaloperationparameter");
        }
    }
    [FluentMigrator.Migration(84589232940000500, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 50")]
    public class Migration84589232940000500 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_tecopeuni_uni")
                .FromTable("technologicaloperationunit").ForeignColumns("unit_id")
                .ToTable("unit").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_tecopeuni_uni").OnTable("technologicaloperationunit");
        }
    }
    [FluentMigrator.Migration(84589232940000510, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 51")]
    public class Migration84589232940000510 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_tecopeuni_tecope")
                .FromTable("technologicaloperationunit").ForeignColumns("technologicaloperation_id")
                .ToTable("technologicaloperation").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_tecopeuni_tecope").OnTable("technologicaloperationunit");
        }
    }
    [FluentMigrator.Migration(84589232940000520, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 52")]
    public class Migration84589232940000520 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_tecparcalmet_uni")
                .FromTable("technologicalparametercalcmethod").ForeignColumns("unit_id")
                .ToTable("unit").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_tecparcalmet_uni").OnTable("technologicalparametercalcmethod");
        }
    }
    [FluentMigrator.Migration(84589232940000530, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 53")]
    public class Migration84589232940000530 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_tecparcalmet_tecope")
                .FromTable("technologicalparametercalcmethod").ForeignColumns("technologicaloperation_id")
                .ToTable("technologicaloperation").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_tecparcalmet_tecope").OnTable("technologicalparametercalcmethod");
        }
    }
    [FluentMigrator.Migration(84589232940000540, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 54")]
    public class Migration84589232940000540 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_tecparcalmet_tecpar")
                .FromTable("technologicalparametercalcmethod").ForeignColumns("technologicalparameter_id")
                .ToTable("technologicalparameter").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_tecparcalmet_tecpar").OnTable("technologicalparametercalcmethod");
        }
    }
    [FluentMigrator.Migration(84589232940000550, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 55")]
    public class Migration84589232940000550 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_tecparval_uni")
                .FromTable("technologicalparametervalue").ForeignColumns("unit_id")
                .ToTable("unit").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_tecparval_uni").OnTable("technologicalparametervalue");
        }
    }
    [FluentMigrator.Migration(84589232940000560, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 56")]
    public class Migration84589232940000560 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_tecparval_tecpar")
                .FromTable("technologicalparametervalue").ForeignColumns("technologicalparameter_id")
                .ToTable("technologicalparameter").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_tecparval_tecpar").OnTable("technologicalparametervalue");
        }
    }
    [FluentMigrator.Migration(84589232940000570, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 57")]
    public class Migration84589232940000570 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_traceableitem_type")
                .FromTable("traceableitem").ForeignColumns("type_id")
                .ToTable("traceableitemtype").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_traceableitem_type").OnTable("traceableitem");
        }
    }
    [FluentMigrator.Migration(84589232940000580, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 58")]
    public class Migration84589232940000580 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_tecope_par")
                .FromTable("technologicaloperation").ForeignColumns("parent_id")
                .ToTable("technologicaloperation").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_tecope_par").OnTable("technologicaloperation");
        }
    }
    [FluentMigrator.Migration(84589232940000590, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 59")]
    public class Migration84589232940000590 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_tecpar_unimea")
                .FromTable("technologicalparameter").ForeignColumns("unitmeasure_id")
                .ToTable("unitmeasure").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_tecpar_unimea").OnTable("technologicalparameter");
        }
    }
    [FluentMigrator.Migration(84589232940000600, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 60")]
    public class Migration84589232940000600 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_unit_parent")
                .FromTable("unit").ForeignColumns("parent_id")
                .ToTable("unit").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_unit_parent").OnTable("unit");
        }
    }
    [FluentMigrator.Migration(84589232940000610, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 61")]
    public class Migration84589232940000610 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_unit_unittype")
                .FromTable("unit").ForeignColumns("unittype_id")
                .ToTable("unittype").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_unit_unittype").OnTable("unit");
        }
    }
    [FluentMigrator.Migration(84589232940000620, "Name = Initial; Date = 21.10.2026; Version = 8458923294; AutomaticVersion = 62")]
    public class Migration84589232940000620 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Create.ForeignKey("fk_traceableitemtype_units")
                .FromTable("unit").ForeignColumns("traceableitemtype_id")
                .ToTable("traceableitemtype").PrimaryColumns("id");
        }
        public override void Down()
        {
            Delete.ForeignKey("fk_traceableitemtype_units").OnTable("unit");
        }
    }
}