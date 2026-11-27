namespace Promatis.Demo.MES.TS.TS.OpcUa
{
    /// <summary>
    /// Узел, найденный обходом по уровням
    /// </summary>
    public class OpcUaFoundNode
    {
        /// <summary>
        /// Узел
        /// </summary>
        public OpcUaNode Node { get; set; }

        /// <summary>
        /// BrowseName от Objects до узла включительно
        /// </summary>
        public string[] Path { get; set; }

        /// <summary>
        /// NodeId с индексом пространства имён: <c>ns=2;s=…</c> — так адрес мог быть введён вручную
        /// </summary>
        public string IndexedNodeId { get; set; }
    }
}
