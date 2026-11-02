using System;
using System.Runtime.Serialization;
using Promatis.Controllers.Interface;
using Promatis.MES.Domain.Interface;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Объект передачи данных метода расчёта параметра
    /// </summary>
    /// <remarks>Пустой <see cref="DTOBase.UId"/> — новый метод</remarks>
    [DataContract]
    public class TechnologicalParameterCalcMethodDTO : DTOBase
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
        /// Идентификатор технологического параметра
        /// </summary>
        [DataMember]
        public Guid? TechnologicalParameterUId { get; set; }

        /// <summary>
        /// Метод расчёта; None — не задан. В JSON — имя
        /// </summary>
        [DataMember]
        public CalculationMethod CalculationMethod { get; set; }
    }
}
