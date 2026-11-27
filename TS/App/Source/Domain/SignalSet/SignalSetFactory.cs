using System;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Фабрика набора сигналов, его панелей и сигналов
    /// </summary>
    public class SignalSetFactory
    {
        /// <summary>
        /// Создаёт набор
        /// </summary>
        public SignalSet Create(string name) => new SignalSet(Guid.NewGuid()) { Name = name };

        /// <summary>
        /// Создаёт панель набора
        /// </summary>
        public SignalSetPanel CreatePanel(SignalSet set, int position) =>
            new SignalSetPanel(Guid.NewGuid()) { SignalSet = set, Position = position };

        /// <summary>
        /// Создаёт сигнал набора
        /// </summary>
        public SignalSetItem CreateItem(SignalSet set, Signal signal) =>
            new SignalSetItem(Guid.NewGuid()) { SignalSet = set, Signal = signal };
    }
}
