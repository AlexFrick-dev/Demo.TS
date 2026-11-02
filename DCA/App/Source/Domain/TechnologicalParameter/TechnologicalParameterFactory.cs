using Promatis.MES.Domain;

namespace Promatis.Demo.MES.TS.DCA.Domain
{
    /// <summary>
    /// Фабрика технологического параметра стенда
    /// </summary>
    public class TechnologicalParameterFactory : TechnologicalParameterBaseFactory<TechnologicalParameter>
    {
        /// <summary>
        /// Создаёт параметр с единицей измерения
        /// </summary>
        /// <param name="name">Наименование</param>
        /// <param name="unitMeasure">Единица измерения значений</param>
        public TechnologicalParameter Create(string name, UnitMeasure unitMeasure)
        {
            TechnologicalParameter parameter = Create(name);
            parameter.UnitMeasure = unitMeasure;
            return parameter;
        }
    }
}
