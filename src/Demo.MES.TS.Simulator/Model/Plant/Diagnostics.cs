using static Demo.MES.TS.Simulator.Model.Addr;
using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Диагностика АСУ ТП. См. doc/domain/diagnostics.md.</summary>
public static class Diagnostics
{
    public static readonly Template PlcCpu = new("PlcCpu", TagGroup.Diagnostics,
    [
        D("Run", "в работе", Period.Ms10000),
        D("Fault", "ошибка", Period.Ms10000),
        A("CycleTime", "время цикла", "мс", Period.Ms1000),
        A("Load", "загрузка", "%", Period.Ms1000),
        A("MemoryUsed", "занятая память", "%", Period.Ms10000),
    ],
    [
        Warning("CycleTimeHigh", "время цикла выше нормы"),
    ]);

    public static readonly Template IoStation = new("IoStation", TagGroup.Diagnostics,
    [
        D("Online", "на связи", Period.Ms10000),
        D("Fault", "ошибка станции", Period.Ms10000),
        A("Temp", "температура в шкафу", "°C", Period.Ms1000),
    ],
    [
        Warning("CabinetTempHigh", "перегрев шкафа"),
    ]);

    public static readonly Template DriveCabinet = new("DriveCabinet", TagGroup.Diagnostics,
    [
        A("Temp", "температура в шкафу", "°C", Period.Ms1000),
        D("FanOk", "вентиляторы шкафа исправны", Period.Ms10000),
    ],
    [
        Warning("TempHigh", "перегрев шкафа"),
    ]);

    public static readonly Template IoModule = new("IoModule", TagGroup.Diagnostics,
    [
        D("Fault", "ошибка модуля", Period.Ms10000),
    ]);

    public static readonly Template SwitchPort = new("SwitchPort", TagGroup.Diagnostics,
    [
        D("Link", "связь есть", Period.Ms10000),
    ]);

    public static void Build(PlantModel m)
    {
        foreach (var (plc, stationCount, moduleCount) in Equipment.Plcs)
        {
            var stations = Seq(plc + ".IO", stationCount, 2).ToArray();
            m.Add(plc, PlcCpu);
            m.Add(stations, IoStation);

            // Модули раскладываются по станциям поровну, остаток — на первые станции.
            for (var s = 0; s < stations.Length; s++)
            {
                var modules = moduleCount / stations.Length + (s < moduleCount % stations.Length ? 1 : 0);
                m.Add(Seq(stations[s] + ".M", modules, 2), IoModule);
            }
        }

        m.Add(Sub(Equipment.Drives, "Cabinet"), DriveCabinet);
        m.Add(Seq(Seq("Net.SW", 16, 2), "P", 16, 2), SwitchPort);
    }
}
