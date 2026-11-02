using System;
using System.Configuration;
using Promatis.Demo.MES.TS.TS.OpcUa;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Клиент OPC UA с настройками модуля
    /// </summary>
    /// <remarks>
    /// Подключается модуль, не Telegraf. Хост из справочника подменяется по appSettings <c>OpcUa.HostAliases</c>:
    /// <c>simulator=localhost</c> — сервер в docker-сети Telegraf, модуль видит его через проброшенный порт.
    /// </remarks>
    internal static class ModuleOpcUaClient
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

        public static OpcUaClient Create()
            => new OpcUaClient(Timeout, OpcUaClient.ParseHostAliases(ConfigurationManager.AppSettings["OpcUa.HostAliases"]));
    }
}
