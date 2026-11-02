using System.Runtime.Serialization;
using Promatis.Controllers.Interface;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Объект передачи данных уровня мнемокода
    /// </summary>
    /// <remarks>Пустой <see cref="DTOBase.UId"/> — новый уровень</remarks>
    [DataContract]
    public class MnemoLevelDTO : DTOBase
    {
        /// <summary>
        /// Путь уровня от корня: <c>WBF.ZONE01</c>
        /// </summary>
        [DataMember]
        public string MnemoCode { get; set; }

        /// <summary>
        /// Русское название последнего сегмента пути
        /// </summary>
        [DataMember]
        public string Name { get; set; }
    }
}
