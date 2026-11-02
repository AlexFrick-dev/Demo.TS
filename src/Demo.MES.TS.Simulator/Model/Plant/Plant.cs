namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Сборка модели участка из всех групп оборудования.</summary>
public static class Plant
{
    public static PlantModel Build()
    {
        var m = new PlantModel();
        Drives.Build(m);
        Furnaces.Build(m);
        Tracking.Build(m);
        Stands.Build(m);
        Cooling.Build(m);
        Hydraulics.Build(m);
        Measurement.Build(m);
        Mechanisms.Build(m);
        Finishing.Build(m);
        Energy.Build(m);
        Utilities.Build(m);
        Diagnostics.Build(m);
        Counters.Build(m);
        return m;
    }
}
