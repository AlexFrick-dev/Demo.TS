namespace Promatis.Demo.MES.TS.TS.Integration.Interface
{
    /// <summary>
    /// Имена событий шины, которые принимает TS
    /// </summary>
    public static class EventNames
    {
        /// <summary>
        /// Измерение DCA создано, изменено или удалено: <see cref="MeasurementMsg"/>
        /// </summary>
        public const string Measurement = "TS_Measurement";
    }
}
