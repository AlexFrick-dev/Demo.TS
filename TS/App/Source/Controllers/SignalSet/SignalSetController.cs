using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using Promatis.Controllers;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Контроллер наборов сигналов
    /// </summary>
    /// <remarks>
    /// Набор читается и сохраняется целиком, со списком сигналов и панелями: CRUD платформенного ControllerBase
    /// работает с одной сущностью. Изменение перегенерирует дашборды наборов.
    /// </remarks>
    [AllowAnonymous]
    [SignalSetDashboardsRefresh]
    public class SignalSetController : ApiControllerBase
    {
        /// <summary>
        /// Наибольшая высота панели, рядов сетки
        /// </summary>
        public const int MaxHeight = 40;

        /// <summary>
        /// Все наборы с панелями, по названию
        /// </summary>
        [HttpGet]
        public List<SignalSetDTO> GetList()
        {
            using (UnitOfWork.StartReadOnly())
                return SignalSets.Load();
        }

        /// <summary>
        /// Сохраняет набор: заголовок, список сигналов и панели целиком
        /// </summary>
        [HttpPost]
        public SavingResult Save(SignalSetDTO dto)
        {
            SavingResult result = Validate(dto, out Dictionary<long, Signal> signals);
            if (!result.IsSuccess)
                return result;

            using (UnitOfWork.Start())
            {
                var sets = Resolve<IRepository<SignalSet>>();
                var panels = Resolve<IRepository<SignalSetPanel>>();
                var items = Resolve<IRepository<SignalSetItem>>();
                var factory = new SignalSetFactory();

                SignalSet set;
                List<SignalSetPanel> oldPanels = new List<SignalSetPanel>();
                Dictionary<long, SignalSetItem> oldItems = new Dictionary<long, SignalSetItem>();
                if (dto.UId == Guid.Empty)
                {
                    set = factory.Create(dto.Name.Trim());
                    sets.Add(set);
                }
                else
                {
                    set = sets.GetByUId(dto.UId);
                    if (set == null)
                        return new SavingResult(false, "Набор не найден — его могли удалить");
                    set.Name = dto.Name.Trim();
                    oldPanels = panels.Query.Where(x => x.SignalSet.UId == set.UId).ToList();
                    oldItems = items.Query.Where(x => x.SignalSet.UId == set.UId).ToList().ToDictionary(x => x.Signal.Code.Value);
                }

                set.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

                // Панели создаются заново, сигналы набора правятся на месте: перецепить на новую панель,
                // добавить новые, удалить выбывшие. NHibernate пишет вставки раньше удалений —
                // пересоздание строк сигналов упёрлось бы в уникальность сигнала в наборе.
                var placement = new Dictionary<long, (SignalSetPanel Panel, int Position)>();
                for (int i = 0; i < dto.Panels.Count; i++)
                {
                    SignalSetPanelDTO source = dto.Panels[i];
                    SignalSetPanel panel = factory.CreatePanel(set, i);
                    panel.Title = string.IsNullOrWhiteSpace(source.Title) ? null : source.Title.Trim();
                    panel.Kind = source.Kind;
                    panel.Width = source.Width;
                    panel.Height = source.Height;
                    panels.Add(panel);

                    for (int j = 0; j < source.SignalCodes.Count; j++)
                        placement[source.SignalCodes[j]] = (panel, j);
                }

                // Сигналы — сущности из сессии сохранения: справочник из Validate прочитан в другой сессии
                List<long> codes = dto.SignalCodes;
                Dictionary<long, Signal> attached = Resolve<IRepository<Signal>>().Query
                    .Where(x => codes.Contains(x.Code.Value))
                    .ToList()
                    .ToDictionary(x => x.Code.Value);

                foreach (long code in dto.SignalCodes)
                {
                    if (!oldItems.TryGetValue(code, out SignalSetItem item))
                    {
                        item = factory.CreateItem(set, attached[code]);
                        items.Add(item);
                    }

                    bool placed = placement.TryGetValue(code, out var place);
                    item.Panel = placed ? place.Panel : null;
                    item.Position = placed ? place.Position : 0;
                }

                var keep = new HashSet<long>(dto.SignalCodes);
                foreach (KeyValuePair<long, SignalSetItem> gone in oldItems.Where(x => !keep.Contains(x.Key)))
                    items.Remove(gone.Value);

                // Сигналы со старых панелей уже перецеплены — каскад удаления панели их не заденет
                foreach (SignalSetPanel old in oldPanels)
                    panels.Remove(old);

                UnitOfWork.Commit();
                return new SavingResult(true) { UId = set.UId };
            }
        }

        /// <summary>
        /// Удаляет набор с панелями
        /// </summary>
        /// <remarks>GET — как <c>Remove</c> платформенных справочников, которыми пользуется UI</remarks>
        [HttpGet]
        public SavingResult Remove(Guid uid)
        {
            using (UnitOfWork.Start())
            {
                var sets = Resolve<IRepository<SignalSet>>();
                SignalSet set = sets.GetByUId(uid);
                if (set != null)
                {
                    // Панели и сигналы набора база удаляет каскадом
                    sets.Remove(set);
                    UnitOfWork.Commit();
                }

                return new SavingResult(true) { UId = uid };
            }
        }

        private static SavingResult Validate(SignalSetDTO dto, out Dictionary<long, Signal> signals)
        {
            signals = new Dictionary<long, Signal>();
            if (dto == null)
                return new SavingResult(false, "Нет данных набора");

            var result = new SavingResult(true);
            dto.Panels = dto.Panels ?? new List<SignalSetPanelDTO>();

            string name = dto.Name?.Trim();
            if (string.IsNullOrEmpty(name))
                result.AddValidationError("Название обязательно", nameof(dto.Name));

            for (int i = 0; i < dto.Panels.Count; i++)
            {
                SignalSetPanelDTO panel = dto.Panels[i] ?? (dto.Panels[i] = new SignalSetPanelDTO());
                panel.SignalCodes = (panel.SignalCodes ?? new List<long>()).Distinct().ToList();
                string where = $"Панель {i + 1}";

                if (!Enum.IsDefined(typeof(SignalSetPanelKind), panel.Kind))
                    result.AddValidationError($"{where}: вид не задан", nameof(dto.Panels));
                if (panel.Width < 1 || panel.Width > SignalSetPanel.GridWidth)
                    result.AddValidationError($"{where}: ширина — от 1 до {SignalSetPanel.GridWidth} колонок", nameof(dto.Panels));
                if (panel.Height < 2 || panel.Height > MaxHeight)
                    result.AddValidationError($"{where}: высота — от 2 до {MaxHeight} рядов", nameof(dto.Panels));
            }

            dto.SignalCodes = (dto.SignalCodes ?? new List<long>()).Distinct().ToList();
            var pool = new HashSet<long>(dto.SignalCodes);
            var placed = new HashSet<long>();
            foreach (long code in dto.Panels.SelectMany(x => x.SignalCodes))
            {
                if (!pool.Contains(code))
                    result.AddValidationError($"Сигнал {code} на панели, но не в наборе", nameof(dto.Panels));
                else if (!placed.Add(code))
                    result.AddValidationError($"Сигнал {code} лежит на нескольких панелях", nameof(dto.Panels));
            }

            List<long> codes = dto.SignalCodes;
            using (UnitOfWork.StartReadOnly())
            {
                if (!string.IsNullOrEmpty(name) && Resolve<IRepository<SignalSet>>().Query.Any(x => x.Name == name && x.UId != dto.UId))
                    result.AddValidationError($"Набор «{name}» уже есть", nameof(dto.Name));

                if (codes.Count > 0)
                {
                    signals = Resolve<IRepository<Signal>>().Query
                        .Where(x => codes.Contains(x.Code.Value))
                        .ToList()
                        .ToDictionary(x => x.Code.Value);
                }
            }

            Dictionary<long, Signal> found = signals;
            List<long> missing = codes.Where(x => !found.ContainsKey(x)).ToList();
            if (missing.Count > 0)
                result.AddValidationError($"Сигналы не найдены: {string.Join(", ", missing)} — их могли удалить", nameof(dto.Panels));

            return result;
        }
    }
}
