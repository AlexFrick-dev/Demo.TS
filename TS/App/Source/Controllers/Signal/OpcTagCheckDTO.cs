using System;
using System.Runtime.Serialization;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Результат разового чтения узла сигнала
    /// </summary>
    [DataContract]
    public class OpcTagCheckDTO
    {
        /// <summary>
        /// Значение прочитано со статусом Good
        /// </summary>
        [DataMember]
        public bool IsSuccess { get; set; }

        /// <summary>
        /// Текст ошибки или плохого статуса; при успехе пусто
        /// </summary>
        [DataMember]
        public string Message { get; set; }

        /// <summary>
        /// Значение строкой
        /// </summary>
        [DataMember]
        public string Value { get; set; }

        /// <summary>
        /// Тип значения: <c>Double</c>, <c>Boolean</c>, …
        /// </summary>
        [DataMember]
        public string DataType { get; set; }

        /// <summary>
        /// Статус значения: <c>Good</c>, <c>BadNodeIdUnknown</c>, …
        /// </summary>
        [DataMember]
        public string Status { get; set; }

        /// <summary>
        /// Метка времени источника, UTC
        /// </summary>
        [DataMember]
        public DateTime? SourceTimestamp { get; set; }

        /// <summary>
        /// Длительность проверки, мс
        /// </summary>
        [DataMember]
        public long ElapsedMs { get; set; }
    }
}
