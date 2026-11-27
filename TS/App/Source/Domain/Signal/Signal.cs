using Promatis.Domain;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Сигнал — узел на сервере OPC UA, который опрашивает агент сбора
    /// </summary>
    /// <remarks>
    /// <see cref="ReferenceBase.Code"/> — ключ ряда в <c>signalvalue.signal</c>: выдаётся при создании и не меняется,
    /// поэтому смена адреса или мнемокода ряд не рвёт.
    /// <see cref="ReferenceBase.MnemoCode"/> — имя сигнала; точка разделяет уровни иерархии, единица — суффикс
    /// последнего уровня: <c>FURNACE.Z1.TEMP1_C</c>.
    /// </remarks>
    public class Signal : ReferenceBase
    {
        protected Signal()
        {
        }

        /// <summary>
        /// Сервер, на котором находится узел
        /// </summary>
        public virtual OpcServer OpcServer { get; set; }

        /// <summary>
        /// NodeId узла: <c>ns=2;s=…</c> или <c>nsu=…;s=…</c>
        /// </summary>
        public virtual string Address { get; set; }

        /// <summary>
        /// Период сэмплирования подписки, мс
        /// </summary>
        public virtual int Period { get; set; }

        /// <summary>
        /// Шаблон, которым сигнал заведён; <c>null</c> — заведён вручную
        /// </summary>
        /// <remarks>Ручная правка сигнала или узел, переставший подходить под шаблон, отвязывают сигнал</remarks>
        public virtual SignalTemplate Template { get; set; }
    }
}
