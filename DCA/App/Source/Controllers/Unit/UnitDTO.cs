using System;
using System.Runtime.Serialization;
using Promatis.Controllers.Interface;
using Promatis.MES.Domain.Interface;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Объект передачи данных подразделения
    /// </summary>
    /// <remarks>Пустой <see cref="DTOBase.UId"/> — новое подразделение</remarks>
    [DataContract]
    public class UnitDTO : DTOBase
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
        /// Идентификатор типа подразделения
        /// </summary>
        [DataMember]
        public Guid? UnitTypeUId { get; set; }

        /// <summary>
        /// Идентификатор родителя; пусто — корень
        /// </summary>
        [DataMember]
        public Guid? ParentUId { get; set; }

        /// <summary>
        /// Вид подразделения — берётся из типа, только для чтения
        /// </summary>
        [DataMember]
        public UnitKind UnitKind { get; set; }
    }
}
