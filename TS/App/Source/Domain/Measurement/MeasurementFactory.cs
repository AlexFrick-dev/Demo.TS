using System;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Фабрика измерения
    /// </summary>
    public class MeasurementFactory
    {
        /// <summary>
        /// Создаёт измерение с идентификатором метода расчёта DCA
        /// </summary>
        /// <param name="uid">Идентификатор метода расчёта в DCA</param>
        public Measurement Create(Guid uid) => new Measurement(uid);
    }
}
