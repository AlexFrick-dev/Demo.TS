using System;
using System.Runtime.Serialization;
using Promatis.Controllers.Interface;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Объект передачи данных технологического параметра
    /// </summary>
    /// <remarks>Пустой <see cref="DTOBase.UId"/> — новый параметр</remarks>
    [DataContract]
    public class TechnologicalParameterDTO : DTOBase
    {
        /// <summary>
        /// Мнемокод
        /// </summary>
        [DataMember]
        public string MnemoCode { get; set; }

        /// <summary>
        /// Наименование
        /// </summary>
        [DataMember]
        public string Name { get; set; }

        /// <summary>
        /// Идентификатор единицы измерения
        /// </summary>
        [DataMember]
        public Guid? UnitMeasureUId { get; set; }

        /// <summary>
        /// Обозначение единицы измерения — только для отображения
        /// </summary>
        [DataMember]
        public string UnitMeasureShortName { get; set; }
    }
}
