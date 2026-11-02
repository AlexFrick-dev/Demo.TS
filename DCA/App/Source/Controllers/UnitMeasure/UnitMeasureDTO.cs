using System.Runtime.Serialization;
using Promatis.Controllers.Interface;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Объект передачи данных единицы измерения
    /// </summary>
    /// <remarks>Пустой <see cref="DTOBase.UId"/> — новая единица</remarks>
    [DataContract]
    public class UnitMeasureDTO : DTOBase
    {
        /// <summary>
        /// Числовой код единицы; обязателен для фабрики платформы
        /// </summary>
        [DataMember]
        public long? Code { get; set; }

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
        /// Краткое наименование (обозначение)
        /// </summary>
        [DataMember]
        public string ShortName { get; set; }

        /// <summary>
        /// Точность отображения — знаков после запятой
        /// </summary>
        [DataMember]
        public int Precision { get; set; }
    }
}
