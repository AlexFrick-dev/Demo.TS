using System;
using System.Collections.Generic;
using System.Linq;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Чтение наборов сигналов целиком: список сигналов и панели
    /// </summary>
    public static class SignalSets
    {
        /// <summary>
        /// uid дашборда набора в Grafana: префикс и UId без дефисов — 36 символов при пределе Grafana 40
        /// </summary>
        public static string DashboardUid(Guid uid) => "set-" + uid.ToString("N");

        /// <summary>
        /// Все наборы со списком сигналов и панелями, по названию; вызывать внутри единицы работы
        /// </summary>
        /// <remarks>Три запроса на всё: наборов на стенде немного, а ленивая загрузка дала бы запрос на каждую панель</remarks>
        public static List<SignalSetDTO> Load()
        {
            List<SignalSetDTO> sets = Resolve<IRepository<SignalSet>>().Query
                .OrderBy(x => x.Name)
                .Select(x => new SignalSetDTO { UId = x.UId, Name = x.Name, Description = x.Description })
                .ToList();

            var panels = Resolve<IRepository<SignalSetPanel>>().Query
                .Select(x => new { x.UId, SetUId = x.SignalSet.UId, x.Position, x.Title, x.Kind, x.Width, x.Height })
                .ToList();

            var items = Resolve<IRepository<SignalSetItem>>().Query
                .Select(x => new
                {
                    SetUId = x.SignalSet.UId,
                    PanelUId = x.Panel == null ? (Guid?)null : x.Panel.UId,
                    x.Position,
                    Code = x.Signal.Code.Value,
                })
                .ToList();

            ILookup<Guid, long> codes = items
                .Where(x => x.PanelUId != null)
                .OrderBy(x => x.Position)
                .ToLookup(x => x.PanelUId.Value, x => x.Code);
            ILookup<Guid, long> setCodes = items.ToLookup(x => x.SetUId, x => x.Code);

            ILookup<Guid, SignalSetPanelDTO> bySet = panels
                .OrderBy(x => x.Position)
                .ToLookup(x => x.SetUId, x => new SignalSetPanelDTO
                {
                    UId = x.UId,
                    Title = x.Title,
                    Kind = x.Kind,
                    Width = x.Width,
                    Height = x.Height,
                    SignalCodes = codes[x.UId].ToList(),
                });

            foreach (SignalSetDTO set in sets)
            {
                set.DashboardUid = DashboardUid(set.UId);
                set.Panels = bySet[set.UId].ToList();
                set.SignalCodes = setCodes[set.UId].ToList();
            }

            return sets;
        }
    }
}
