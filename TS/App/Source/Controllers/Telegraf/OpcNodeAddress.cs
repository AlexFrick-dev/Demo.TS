namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Адрес узла OPC UA, разложенный на поля узла <c>inputs.opcua</c>
    /// </summary>
    /// <remarks>Понимает <c>nsu=&lt;uri&gt;;&lt;t&gt;=&lt;id&gt;</c> и <c>ns=&lt;индекс&gt;;&lt;t&gt;=&lt;id&gt;</c>, где t — s, i, g или b</remarks>
    public sealed class OpcNodeAddress
    {
        private OpcNodeAddress()
        {
        }

        /// <summary>
        /// URI пространства имён; <c>null</c> — задан индекс
        /// </summary>
        public string NamespaceUri { get; private set; }

        /// <summary>
        /// Индекс пространства имён; <c>null</c> — задан URI
        /// </summary>
        public string NamespaceIndex { get; private set; }

        /// <summary>
        /// Тип идентификатора: s, i, g или b
        /// </summary>
        public string IdentifierType { get; private set; }

        /// <summary>
        /// Идентификатор
        /// </summary>
        public string Identifier { get; private set; }

        /// <summary>
        /// Разбирает адрес
        /// </summary>
        public static bool TryParse(string address, out OpcNodeAddress node)
        {
            node = null;
            if (string.IsNullOrWhiteSpace(address))
                return false;

            // URI может содержать «;» только теоретически — делим по последнему разделителю перед идентификатором
            int separator = address.LastIndexOf(';');
            if (separator < 0)
                return false;

            string ns = address.Substring(0, separator).Trim();
            string id = address.Substring(separator + 1).Trim();

            if (id.Length < 3 || id[1] != '=' || "sigb".IndexOf(id[0]) < 0)
                return false;

            var result = new OpcNodeAddress { IdentifierType = id.Substring(0, 1), Identifier = id.Substring(2) };

            if (ns.StartsWith("nsu="))
                result.NamespaceUri = ns.Substring(4);
            else if (ns.StartsWith("ns=") && int.TryParse(ns.Substring(3), out _))
                result.NamespaceIndex = ns.Substring(3);
            else
                return false;

            if (result.Identifier.Length == 0 || (result.NamespaceUri ?? result.NamespaceIndex).Length == 0)
                return false;

            node = result;
            return true;
        }
    }
}
