using System;
using Promatis.Domain;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Шаблон, применённый к серверу
    /// </summary>
    /// <remarks>
    /// Порядок решает, чей узел: новый узел, подходящий под несколько шаблонов сервера, заводит первый.
    /// Удаление сервера или шаблона убирает строку — каскад в базе.
    /// </remarks>
    public class OpcServerTemplate : DomainObject
    {
        protected OpcServerTemplate()
        {
        }

        protected internal OpcServerTemplate(Guid uid) : base(uid)
        {
        }

        /// <summary>
        /// Сервер
        /// </summary>
        public virtual OpcServer OpcServer { get; set; }

        /// <summary>
        /// Шаблон
        /// </summary>
        public virtual SignalTemplate Template { get; set; }

        /// <summary>
        /// Порядок шаблона на сервере, с нуля: меньше — приоритетнее
        /// </summary>
        public virtual int Position { get; set; }
    }
}
