using System.Collections.Generic;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Допустимые периоды сэмплирования сигнала
    /// </summary>
    public static class SignalPeriods
    {
        /// <summary>
        /// Периоды, мс: по ним агент сбора заводит подписки
        /// </summary>
        public static readonly IReadOnlyCollection<int> All = new[] { 100, 500, 1000, 10000 };
    }
}
