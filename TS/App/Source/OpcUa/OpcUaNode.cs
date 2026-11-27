namespace Promatis.Demo.MES.TS.TS.OpcUa
{
    /// <summary>
    /// Дочерний узел адресного пространства сервера OPC UA
    /// </summary>
    public class OpcUaNode
    {
        /// <summary>
        /// NodeId с URI пространства имён: <c>nsu=…;s=…</c> — не зависит от порядка пространств на сервере
        /// </summary>
        public string NodeId { get; set; }

        /// <summary>
        /// Имя узла без индекса пространства имён — уровень мнемокода
        /// </summary>
        public string BrowseName { get; set; }

        /// <summary>
        /// Отображаемое имя
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// Скалярная переменная без своих детей — её можно выбрать сигналом. Объект, папка,
        /// переменная-структура или массив (DB, UDT, Array у Simatic) — нет
        /// </summary>
        public bool IsVariable { get; set; }

        /// <summary>
        /// Есть дети, кроме свойств, — узел можно раскрыть
        /// </summary>
        public bool HasChildren { get; set; }

        /// <summary>
        /// Тип значения переменной: <c>Double</c>, <c>Boolean</c>, …; у объекта пусто
        /// </summary>
        public string DataType { get; set; }

        /// <summary>
        /// Наименьший период, с которым сервер обновляет переменную, мс; не сообщён или у объекта — <c>null</c>
        /// </summary>
        public double? MinimumSamplingInterval { get; set; }

        /// <summary>
        /// Описание узла (атрибут <c>Description</c>) на языке сессии; не задано — <c>null</c>
        /// </summary>
        public string Description { get; set; }
    }
}
