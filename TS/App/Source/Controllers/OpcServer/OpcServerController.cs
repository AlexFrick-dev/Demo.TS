using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Http;
using Opc.Ua;
using Promatis.Controllers;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Demo.MES.TS.TS.OpcUa;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Контроллер справочника серверов OPC UA
    /// </summary>
    /// <remarks>Изменение сервера перезаписывает файл входов Telegraf: endpoint входит в секции подписок</remarks>
    [TelegrafInputsRefresh]
    public class OpcServerController : StandControllerBase<OpcServer, OpcServerDTO>
    {
        /// <summary>
        /// Проверяет соединение с сервером по адресу из формы — сохранять сервер не нужно
        /// </summary>
        [HttpPost]
        public async Task<OpcConnectionCheckDTO> CheckConnection(OpcServerDTO dto)
        {
            string endpoint = dto?.Endpoint?.Trim();
            if (string.IsNullOrEmpty(endpoint) || !endpoint.StartsWith("opc.tcp://", StringComparison.OrdinalIgnoreCase))
                return new OpcConnectionCheckDTO { Message = "Адрес подключения начинается с opc.tcp://" };

            Stopwatch watch = Stopwatch.StartNew();
            try
            {
                OpcUaServerInfo info = await ModuleOpcUaClient.Create().CheckConnectionAsync(endpoint);
                return new OpcConnectionCheckDTO
                {
                    IsSuccess = true,
                    Product = string.Join(" ", new[] { info.ProductName, info.SoftwareVersion }.Where(x => !string.IsNullOrEmpty(x))),
                    State = info.State,
                    Security = info.SecurityMode == nameof(MessageSecurityMode.None)
                        ? info.SecurityMode
                        : $"{info.SecurityPolicy} / {info.SecurityMode}",
                    ElapsedMs = watch.ElapsedMilliseconds,
                };
            }
            catch (Exception e) when (e is ServiceResultException || e is TimeoutException)
            {
                return new OpcConnectionCheckDTO { Message = e.Message, ElapsedMs = watch.ElapsedMilliseconds };
            }
        }

        /// <summary>
        /// Дети узла адресного пространства сервера — для выбора адреса сигнала
        /// </summary>
        /// <param name="serverUId">Сервер из справочника</param>
        /// <param name="nodeId">NodeId родителя; пусто — папка Objects</param>
        [HttpGet]
        public async Task<OpcBrowseDTO> Browse(Guid serverUId, string nodeId = null)
        {
            string endpoint;
            using (UnitOfWork.StartReadOnly())
                endpoint = Repository.GetByUId(serverUId)?.Endpoint;
            if (endpoint == null)
                return new OpcBrowseDTO { Message = "Сервер не найден" };

            try
            {
                IReadOnlyList<OpcUaNode> nodes = await ModuleOpcUaClient.Create().BrowseAsync(endpoint, nodeId);
                return new OpcBrowseDTO
                {
                    IsSuccess = true,
                    Nodes = nodes.Select(x => new OpcNodeDTO
                    {
                        NodeId = x.NodeId,
                        BrowseName = x.BrowseName,
                        DisplayName = x.DisplayName,
                        IsVariable = x.IsVariable,
                        HasChildren = x.HasChildren,
                        DataType = x.DataType,
                    }).ToList(),
                };
            }
            catch (Exception e) when (e is ServiceResultException || e is TimeoutException)
            {
                return new OpcBrowseDTO { Message = e.Message };
            }
        }

        /// <inheritdoc />
        protected override ConverterBase<OpcServer, OpcServerDTO> GetConverter() => new OpcServerConverter();

        /// <inheritdoc />
        protected override SavingResult Validate(OpcServerDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных сервера");

            var result = new SavingResult(true);

            if (string.IsNullOrWhiteSpace(dto.Name))
                result.AddValidationError("Наименование обязательно", nameof(dto.Name));

            string endpoint = dto.Endpoint?.Trim();
            if (string.IsNullOrEmpty(endpoint))
                result.AddValidationError("Адрес подключения обязателен", nameof(dto.Endpoint));
            else if (!endpoint.StartsWith("opc.tcp://", StringComparison.OrdinalIgnoreCase))
                result.AddValidationError("Адрес подключения начинается с opc.tcp://", nameof(dto.Endpoint));

            using (UnitOfWork.StartReadOnly())
            {
                string name = dto.Name?.Trim();
                if (!string.IsNullOrEmpty(name) && Repository.Query.Any(x => x.Name == name && x.UId != dto.UId))
                    result.AddValidationError($"Сервер {name} уже есть", nameof(dto.Name));
            }

            return result;
        }
    }
}
