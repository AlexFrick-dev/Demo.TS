using System;
using System.Runtime.Serialization;
using Promatis.Controllers.Interface;
using Promatis.MES.Domain.Interface;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Объект передачи данных технологической операции на подразделении
    /// </summary>
    /// <remarks>Пустой <see cref="DTOBase.UId"/> — новая пара</remarks>
    [DataContract]
    public class TechnologicalOperationUnitDTO : DTOBase
    {
        /// <summary>
        /// Идентификатор подразделения
        /// </summary>
        [DataMember]
        public Guid? UnitUId { get; set; }

        /// <summary>
        /// Идентификатор технологической операции
        /// </summary>
        [DataMember]
        public Guid? TechnologicalOperationUId { get; set; }

        /// <summary>
        /// Тип: Period — с окном, значения по методам расчёта; Fact — мгновенная по событию. В JSON — число
        /// </summary>
        [DataMember]
        public TechnologicalOperationUnitType Type { get; set; }
    }
}
