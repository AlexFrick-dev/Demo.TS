using System.Runtime.Serialization;
using Promatis.Controllers.Interface;
using Promatis.MES.Domain.Interface;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Объект передачи данных типа подразделения
    /// </summary>
    /// <remarks>Пустой <see cref="DTOBase.UId"/> — новый тип</remarks>
    [DataContract]
    public class UnitTypeDTO : DTOBase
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
        /// Вид подразделения
        /// </summary>
        [DataMember]
        public UnitKind UnitKind { get; set; }
    }
}
