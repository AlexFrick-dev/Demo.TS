using Promatis.Domain;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Сервер OPC UA — ПЛК или сервер, через который он доступен
    /// </summary>
    /// <remarks><see cref="ReferenceBase.Name"/> — наименование сервера</remarks>
    public class OpcServer : ReferenceBase
    {
        protected OpcServer()
        {
        }

        /// <summary>
        /// Адрес подключения так, как его видит агент сбора: <c>opc.tcp://host:port</c>
        /// </summary>
        public virtual string Endpoint { get; set; }
    }
}
