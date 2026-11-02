using Promatis.MES.Domain;

namespace Promatis.Demo.MES.TS.DCA.Domain
{
    /// <summary>
    /// Технологический параметр стенда
    /// </summary>
    /// <remarks>Расширяет пакетный параметр ссылкой на единицу измерения — её в базовом типе нет</remarks>
    public class TechnologicalParameter : Promatis.MES.DCA.Domain.TechnologicalParameter
    {
        protected TechnologicalParameter()
        {
        }

        /// <summary>
        /// Единица измерения значений параметра
        /// </summary>
        public virtual UnitMeasure UnitMeasure { get; set; }
    }
}
