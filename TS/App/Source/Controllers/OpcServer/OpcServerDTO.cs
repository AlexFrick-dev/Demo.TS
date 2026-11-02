using System.Runtime.Serialization;
using Promatis.Controllers.Interface;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Объект передачи данных сервера OPC UA
    /// </summary>
    /// <remarks>Пустой <see cref="DTOBase.UId"/> — новый сервер</remarks>
    [DataContract]
    public class OpcServerDTO : DTOBase
    {
        /// <summary>
        /// Наименование
        /// </summary>
        [DataMember]
        public string Name { get; set; }

        /// <summary>
        /// Адрес подключения так, как его видит агент сбора
        /// </summary>
        [DataMember]
        public string Endpoint { get; set; }
    }
}
