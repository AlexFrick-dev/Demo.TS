using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Promatis.Demo.MES.TS.TS.Domain;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Набор сигналов целиком: список сигналов и панели, по которым он разложен
    /// </summary>
    /// <remarks>
    /// Пустой <see cref="UId"/> — новый набор. Сохранение заменяет список и панели набора на присланные.
    /// Сигнал панели обязан быть в <see cref="SignalCodes"/> и лежать не больше чем на одной панели.
    /// </remarks>
    [DataContract]
    public class SignalSetDTO
    {
        /// <summary>
        /// Идентификатор набора
        /// </summary>
        [DataMember]
        public Guid UId { get; set; }

        /// <summary>
        /// Название — заголовок дашборда
        /// </summary>
        [DataMember]
        public string Name { get; set; }

        /// <summary>
        /// Описание; пусто — нет
        /// </summary>
        [DataMember]
        public string Description { get; set; }

        /// <summary>
        /// uid дашборда набора в Grafana; только чтение
        /// </summary>
        [DataMember]
        public string DashboardUid { get; set; }

        /// <summary>
        /// Ключи рядов всех сигналов набора, разложенных и нет
        /// </summary>
        [DataMember]
        public List<long> SignalCodes { get; set; } = new List<long>();

        /// <summary>
        /// Панели по порядку раскладки
        /// </summary>
        [DataMember]
        public List<SignalSetPanelDTO> Panels { get; set; } = new List<SignalSetPanelDTO>();
    }

    /// <summary>
    /// Панель набора сигналов
    /// </summary>
    [DataContract]
    public class SignalSetPanelDTO
    {
        /// <summary>
        /// Идентификатор панели — для генератора дашборда; при сохранении не читается, панели создаются заново
        /// </summary>
        [IgnoreDataMember]
        public Guid UId { get; set; }

        /// <summary>
        /// Заголовок; пусто — по сигналам
        /// </summary>
        [DataMember]
        public string Title { get; set; }

        /// <summary>
        /// Вид
        /// </summary>
        [DataMember]
        public SignalSetPanelKind Kind { get; set; }

        /// <summary>
        /// Ширина в колонках сетки Grafana: 1…24
        /// </summary>
        [DataMember]
        public int Width { get; set; }

        /// <summary>
        /// Высота в рядах сетки Grafana
        /// </summary>
        [DataMember]
        public int Height { get; set; }

        /// <summary>
        /// Ключи рядов сигналов панели по порядку
        /// </summary>
        [DataMember]
        public List<long> SignalCodes { get; set; } = new List<long>();
    }
}
