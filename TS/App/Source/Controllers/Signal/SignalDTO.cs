using System;
using System.Runtime.Serialization;
using Promatis.Controllers.Interface;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Объект передачи данных сигнала
    /// </summary>
    /// <remarks>Пустой <see cref="DTOBase.UId"/> — новый сигнал</remarks>
    [DataContract]
    public class SignalDTO : DTOBase
    {
        /// <summary>
        /// Ключ ряда; выдаётся при создании, с клиента не принимается
        /// </summary>
        [DataMember]
        public long? Code { get; set; }

        /// <summary>
        /// Мнемокод: уровни через точку, единица — суффикс последнего уровня
        /// </summary>
        [DataMember]
        public string MnemoCode { get; set; }

        /// <summary>
        /// Описание; пусто — мнемокод
        /// </summary>
        [DataMember]
        public string Name { get; set; }

        /// <summary>
        /// Сервер OPC UA
        /// </summary>
        [DataMember]
        public Guid OpcServerUId { get; set; }

        /// <summary>
        /// Наименование сервера — для отображения
        /// </summary>
        [DataMember]
        public string OpcServerName { get; set; }

        /// <summary>
        /// NodeId узла
        /// </summary>
        [DataMember]
        public string Address { get; set; }

        /// <summary>
        /// Период сэмплирования подписки, мс
        /// </summary>
        [DataMember]
        public int Period { get; set; }

        /// <summary>
        /// Шаблон, которым сигнал заведён; пусто — вручную. С клиента не принимается
        /// </summary>
        [DataMember]
        public Guid? TemplateUId { get; set; }

        /// <summary>
        /// Название шаблона — для отображения
        /// </summary>
        [DataMember]
        public string TemplateName { get; set; }
    }
}
