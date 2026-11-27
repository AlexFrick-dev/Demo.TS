using System;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Фабрика шаблона сигналов и его привязки к серверу
    /// </summary>
    public class SignalTemplateFactory
    {
        /// <summary>
        /// Создаёт шаблон
        /// </summary>
        public SignalTemplate Create(string name) => new SignalTemplate(Guid.NewGuid()) { Name = name };

        /// <summary>
        /// Применяет шаблон к серверу
        /// </summary>
        public OpcServerTemplate CreateLink(OpcServer server, SignalTemplate template, int position) =>
            new OpcServerTemplate(Guid.NewGuid()) { OpcServer = server, Template = template, Position = position };
    }
}
