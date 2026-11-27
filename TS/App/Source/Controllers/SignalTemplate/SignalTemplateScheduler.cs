using System;
using System.Configuration;
using System.Globalization;
using System.Threading;
using Promatis.Core.Logging;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Периодический обход шаблонов сигналов всех серверов
    /// </summary>
    /// <remarks>
    /// Период — appSettings <c>SignalTemplates.ScanMinutes</c>, по умолчанию 5; 0 — таймер выключен, обход только из UI.
    /// Следующий обход отсчитывается от конца предыдущего: долгий обход не накладывается на следующий.
    /// </remarks>
    public static class SignalTemplateScheduler
    {
        private const int DefaultMinutes = 5;
        private static readonly TimeSpan FirstDelay = TimeSpan.FromSeconds(30);

        private static Timer _timer;
        private static TimeSpan _period;
        private static ILogger _logger;

        /// <summary>
        /// Запускает таймер; возвращает период или <c>null</c>, если обход выключен
        /// </summary>
        public static TimeSpan? Start(ILogger logger)
        {
            string value = ConfigurationManager.AppSettings["SignalTemplates.ScanMinutes"];
            double minutes = double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ? parsed : DefaultMinutes;
            if (minutes <= 0)
                return null;

            _logger = logger;
            _period = TimeSpan.FromMinutes(minutes);
            _timer = new Timer(Tick, null, FirstDelay, Timeout.InfiniteTimeSpan);
            return _period;
        }

        /// <summary>
        /// Останавливает таймер; идущий обход доработает
        /// </summary>
        public static void Stop()
        {
            _timer?.Dispose();
            _timer = null;
        }

        private static async void Tick(object state)
        {
            try
            {
                await SignalTemplateScan.RunAllAsync(_logger).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Обход шаблонов сигналов не удался");
            }
            finally
            {
                _timer?.Change(_period, Timeout.InfiniteTimeSpan);
            }
        }
    }
}
