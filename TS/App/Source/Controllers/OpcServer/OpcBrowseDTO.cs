using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Дети узла адресного пространства сервера OPC UA
    /// </summary>
    [DataContract]
    public class OpcBrowseDTO
    {
        /// <summary>
        /// Узлы прочитаны
        /// </summary>
        [DataMember]
        public bool IsSuccess { get; set; }

        /// <summary>
        /// Текст ошибки; при успехе пусто
        /// </summary>
        [DataMember]
        public string Message { get; set; }

        /// <summary>
        /// Дети: сначала объекты, потом переменные, внутри — по имени
        /// </summary>
        [DataMember]
        public List<OpcNodeDTO> Nodes { get; set; } = new List<OpcNodeDTO>();
    }

    /// <summary>
    /// Узел адресного пространства
    /// </summary>
    [DataContract]
    public class OpcNodeDTO
    {
        /// <summary>
        /// NodeId: <c>nsu=…;s=…</c> — годится в адрес сигнала
        /// </summary>
        [DataMember]
        public string NodeId { get; set; }

        /// <summary>
        /// Имя узла — уровень мнемокода
        /// </summary>
        [DataMember]
        public string BrowseName { get; set; }

        /// <summary>
        /// Отображаемое имя
        /// </summary>
        [DataMember]
        public string DisplayName { get; set; }

        /// <summary>
        /// Переменная — можно выбрать сигналом
        /// </summary>
        [DataMember]
        public bool IsVariable { get; set; }

        /// <summary>
        /// Есть дети — узел можно раскрыть
        /// </summary>
        [DataMember]
        public bool HasChildren { get; set; }

        /// <summary>
        /// Тип значения переменной
        /// </summary>
        [DataMember]
        public string DataType { get; set; }
    }
}
