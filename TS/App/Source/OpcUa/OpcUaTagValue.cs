using System;

namespace Promatis.Demo.MES.TS.TS.OpcUa
{
    /// <summary>
    /// Значение узла OPC UA, прочитанное разово
    /// </summary>
    public class OpcUaTagValue
    {
        /// <summary>
        /// Значение строкой; <c>null</c> — сервер значения не вернул
        /// </summary>
        public string Value { get; set; }

        /// <summary>
        /// Тип значения: <c>Double</c>, <c>Boolean</c>, <c>Int32[]</c>, …
        /// </summary>
        public string DataType { get; set; }

        /// <summary>
        /// Статус значения Good
        /// </summary>
        public bool IsGood { get; set; }

        /// <summary>
        /// Статус значения: <c>Good</c>, <c>BadNodeIdUnknown</c>, …
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Метка времени источника, UTC; <c>null</c> — сервер её не вернул
        /// </summary>
        public DateTime? SourceTimestamp { get; set; }
    }
}
