using System;
using Promatis.Domain;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Набор сигналов — сигналы, которые смотрят вместе, и раскладка их панелей на дашборде Grafana
    /// </summary>
    /// <remarks>
    /// Наборы общие для всех пользователей. Модуль TS генерирует по набору файл дашборда;
    /// панели набора — <see cref="SignalSetPanel"/>, сигналы панели — <see cref="SignalSetItem"/>.
    /// </remarks>
    public class SignalSet : DomainObject
    {
        protected SignalSet()
        {
        }

        protected internal SignalSet(Guid uid) : base(uid)
        {
        }

        /// <summary>
        /// Название — заголовок дашборда
        /// </summary>
        public virtual string Name { get; set; }

        /// <summary>
        /// Описание; пусто — нет
        /// </summary>
        public virtual string Description { get; set; }
    }
}
