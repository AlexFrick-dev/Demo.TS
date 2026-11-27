using System;
using Promatis.Domain;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Панель набора сигналов на дашборде
    /// </summary>
    /// <remarks>
    /// Раскладка — поток по сетке Grafana: панели идут по <see cref="Position"/> слева направо,
    /// не влезшая в ряд ширина переносится на следующий ряд.
    /// </remarks>
    public class SignalSetPanel : DomainObject
    {
        /// <summary>
        /// Ширина сетки Grafana в колонках
        /// </summary>
        public const int GridWidth = 24;

        protected SignalSetPanel()
        {
        }

        protected internal SignalSetPanel(Guid uid) : base(uid)
        {
        }

        /// <summary>
        /// Набор
        /// </summary>
        public virtual SignalSet SignalSet { get; set; }

        /// <summary>
        /// Порядок в наборе, с нуля
        /// </summary>
        public virtual int Position { get; set; }

        /// <summary>
        /// Заголовок; пусто — по сигналам
        /// </summary>
        public virtual string Title { get; set; }

        /// <summary>
        /// Вид
        /// </summary>
        public virtual SignalSetPanelKind Kind { get; set; }

        /// <summary>
        /// Ширина в колонках сетки: 1…<see cref="GridWidth"/>
        /// </summary>
        public virtual int Width { get; set; }

        /// <summary>
        /// Высота в рядах сетки Grafana (ряд — 30 px)
        /// </summary>
        public virtual int Height { get; set; }
    }
}
