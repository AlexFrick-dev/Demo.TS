using Microsoft.EntityFrameworkCore;
using Ts.Domain;

namespace Ts.Data;

/// <summary>
/// База модуля TS: справочники и гипертаблица рядов <c>signalvalue</c>.
/// </summary>
public class TsDbContext(DbContextOptions<TsDbContext> options) : DbContext(options)
{
    public DbSet<OpcServer> OpcServers => Set<OpcServer>();

    public DbSet<MnemoLevel> MnemoLevels => Set<MnemoLevel>();

    public DbSet<Signal> Signals => Set<Signal>();

    public DbSet<Measurement> Measurements => Set<Measurement>();

    public DbSet<SignalSet> SignalSets => Set<SignalSet>();

    public DbSet<SignalSetPanel> SignalSetPanels => Set<SignalSetPanel>();

    public DbSet<SignalSetItem> SignalSetItems => Set<SignalSetItem>();

    public DbSet<SignalTemplate> SignalTemplates => Set<SignalTemplate>();

    public DbSet<OpcServerTemplate> OpcServerTemplates => Set<OpcServerTemplate>();

    public DbSet<SignalValue> SignalValues => Set<SignalValue>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TsDbContext).Assembly);
    }
}
