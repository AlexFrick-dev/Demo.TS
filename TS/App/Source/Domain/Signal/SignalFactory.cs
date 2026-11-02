using Promatis.Domain;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Фабрика сигнала
    /// </summary>
    public class SignalFactory : ReferenceFactoryBase<Signal>
    {
        /// <summary>
        /// Создаёт сигнал
        /// </summary>
        /// <param name="code">Ключ ряда</param>
        /// <param name="mnemoCode">Мнемокод</param>
        /// <param name="name">Описание</param>
        /// <param name="server">Сервер OPC UA</param>
        /// <param name="address">NodeId узла</param>
        /// <param name="period">Период сэмплирования подписки, мс</param>
        public Signal Create(long code, string mnemoCode, string name, OpcServer server, string address, int period)
        {
            Signal signal = Create(name, code);
            signal.MnemoCode = mnemoCode;
            signal.OpcServer = server;
            signal.Address = address;
            signal.Period = period;
            return signal;
        }
    }
}
