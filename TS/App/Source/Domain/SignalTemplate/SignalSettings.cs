namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Настройки сигнала, которые задаёт шаблон
    /// </summary>
    /// <remarks>
    /// Компонент шаблона: новая настройка добавляется сюда и в <see cref="ApplyTo"/> — шаблон, обход и UI подхватывают её вместе.
    /// </remarks>
    public class SignalSettings
    {
        /// <summary>
        /// Период сэмплирования, мс; при <see cref="PeriodFromNode"/> — запасной, если узел периода не сообщает
        /// </summary>
        public virtual int Period { get; set; }

        /// <summary>
        /// Период из атрибута <c>MinimumSamplingInterval</c> узла, приведённый к допустимому
        /// </summary>
        public virtual bool PeriodFromNode { get; set; }

        /// <summary>
        /// Период сигнала для узла
        /// </summary>
        /// <param name="nodeInterval"><c>MinimumSamplingInterval</c> узла, мс; <c>null</c> или не больше нуля — не сообщён</param>
        /// <remarks>Наименьший допустимый период, не меньше периода узла; узел медленнее всех допустимых — наибольший</remarks>
        public virtual int PeriodFor(double? nodeInterval)
        {
            if (!PeriodFromNode || nodeInterval == null || nodeInterval <= 0)
                return Period;

            int result = 0;
            foreach (int period in SignalPeriods.All)
            {
                result = period;
                if (period >= nodeInterval)
                    break;
            }

            return result;
        }
    }
}
