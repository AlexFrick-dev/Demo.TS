namespace Promatis.Demo.MES.TS.TS.OpcUa
{
    /// <summary>
    /// Сведения о сервере OPC UA, полученные при подключении
    /// </summary>
    public class OpcUaServerInfo
    {
        /// <summary>
        /// Продукт сервера: <c>BuildInfo.ProductName</c>
        /// </summary>
        public string ProductName { get; set; }

        /// <summary>
        /// Версия ПО сервера: <c>BuildInfo.SoftwareVersion</c>
        /// </summary>
        public string SoftwareVersion { get; set; }

        /// <summary>
        /// Состояние сервера: <c>Running</c>, <c>Failed</c>, …
        /// </summary>
        public string State { get; set; }

        /// <summary>
        /// Политика безопасности выбранного endpoint без префикса URI: <c>None</c>, <c>Basic256Sha256</c>, …
        /// </summary>
        public string SecurityPolicy { get; set; }

        /// <summary>
        /// Режим безопасности сообщений: <c>None</c>, <c>Sign</c>, <c>SignAndEncrypt</c>
        /// </summary>
        public string SecurityMode { get; set; }
    }
}
