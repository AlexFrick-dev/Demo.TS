using System.Runtime.Serialization;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Результат проверки соединения с сервером OPC UA
    /// </summary>
    [DataContract]
    public class OpcConnectionCheckDTO
    {
        /// <summary>
        /// Сессия открыта, состояние сервера прочитано
        /// </summary>
        [DataMember]
        public bool IsSuccess { get; set; }

        /// <summary>
        /// Текст ошибки; при успехе пусто
        /// </summary>
        [DataMember]
        public string Message { get; set; }

        /// <summary>
        /// Продукт и версия сервера
        /// </summary>
        [DataMember]
        public string Product { get; set; }

        /// <summary>
        /// Состояние сервера: <c>Running</c>, …
        /// </summary>
        [DataMember]
        public string State { get; set; }

        /// <summary>
        /// Безопасность выбранного endpoint: <c>None</c> или <c>Basic256Sha256 / SignAndEncrypt</c>
        /// </summary>
        [DataMember]
        public string Security { get; set; }

        /// <summary>
        /// Длительность проверки, мс
        /// </summary>
        [DataMember]
        public long ElapsedMs { get; set; }
    }
}
