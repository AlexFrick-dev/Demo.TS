using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ts.Domain;

namespace Ts.Data.Configurations;

/// <summary>
/// Общий маппинг на схему базы TS: имена таблиц и колонок в нижнем регистре, первичный ключ <c>{таблица}_pk</c>.
/// </summary>
internal static class ModelBuilderExtensions
{
    /// <summary>
    /// Даты справочников хранятся без пояса.
    /// </summary>
    public const string Timestamp = "timestamp without time zone";

    public static void MapTable<T>(this EntityTypeBuilder<T> builder, string table)
        where T : class
    {
        builder.ToTable(table);
        builder.Property<Guid>("Id").HasColumnName("id").ValueGeneratedNever();
        builder.HasKey("Id").HasName($"{table}_pk");
    }

    public static void MapReference<T>(this EntityTypeBuilder<T> builder, string table)
        where T : Reference
    {
        builder.MapTable(table);
        builder.Property(x => x.Code).HasColumnName("code");
        builder.Property(x => x.ShortName).HasColumnName("shortname").HasMaxLength(50);
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(500).IsRequired();
        builder.Property(x => x.DateFrom).HasColumnName("datefrom").HasColumnType(Timestamp);
        builder.Property(x => x.DateTo).HasColumnName("dateto").HasColumnType(Timestamp);
        builder.Property(x => x.ExternalId).HasColumnName("externalid");
        builder.Property(x => x.MnemoCode).HasColumnName("mnemocode");
        builder.Property(x => x.IsImmutable).HasColumnName("isimmutable");
    }
}
