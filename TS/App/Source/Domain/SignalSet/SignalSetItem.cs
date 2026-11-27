using System;
using Promatis.Domain;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Сигнал набора и его место на панели
    /// </summary>
    /// <remarks>
    /// Набор — список сигналов, панели раскладывают его: сигнал входит в набор один раз и лежит не больше чем на одной панели;
    /// без панели — в наборе, но на дашборде не показан. Удаление сигнала из справочника или набора убирает строку — каскад в базе,
    /// удаление панели возвращает её сигналы в список набора.
    /// </remarks>
    public class SignalSetItem : DomainObject
    {
        protected SignalSetItem()
        {
        }

        protected internal SignalSetItem(Guid uid) : base(uid)
        {
        }

        /// <summary>
        /// Набор
        /// </summary>
        public virtual SignalSet SignalSet { get; set; }

        /// <summary>
        /// Панель; <c>null</c> — сигнал не разложен
        /// </summary>
        public virtual SignalSetPanel Panel { get; set; }

        /// <summary>
        /// Сигнал
        /// </summary>
        public virtual Signal Signal { get; set; }

        /// <summary>
        /// Порядок на панели, с нуля; у сигнала без панели — порядок в списке набора
        /// </summary>
        public virtual int Position { get; set; }
    }
}
