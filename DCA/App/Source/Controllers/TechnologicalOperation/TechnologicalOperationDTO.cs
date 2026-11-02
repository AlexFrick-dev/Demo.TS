using System.Runtime.Serialization;
using Promatis.Controllers.Interface;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Объект передачи данных технологической операции
    /// </summary>
    /// <remarks>Пустой <see cref="DTOBase.UId"/> — новая операция</remarks>
    [DataContract]
    public class TechnologicalOperationDTO : DTOBase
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
    }
}
