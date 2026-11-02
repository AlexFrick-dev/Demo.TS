using System;
using System.Runtime.Serialization;
using Promatis.Controllers.Interface;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Объект передачи данных параметра технологической операции
    /// </summary>
    /// <remarks>Пустой <see cref="DTOBase.UId"/> — новая пара</remarks>
    [DataContract]
    public class TechnologicalOperationParameterDTO : DTOBase
    {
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
    }
}
