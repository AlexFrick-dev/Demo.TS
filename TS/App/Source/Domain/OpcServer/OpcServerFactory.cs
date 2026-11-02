using Promatis.Domain;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Фабрика сервера OPC UA
    /// </summary>
    public class OpcServerFactory : ReferenceFactoryBase<OpcServer>
    {
        /// <summary>
        /// Создаёт сервер
        /// </summary>
        /// <param name="name">Наименование</param>
        /// <param name="endpoint">Адрес подключения</param>
        public OpcServer Create(string name, string endpoint)
        {
            // Без приведения null выбирается эта же перегрузка (string, string) — рекурсия
            OpcServer server = Create(name, (long?)null);
            server.Endpoint = endpoint;
            return server;
        }
    }
}
