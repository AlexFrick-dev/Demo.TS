using System;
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
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Контроллер справочника сигналов
    /// </summary>
    /// <remarks>Изменение сигналов перезаписывает файл входов Telegraf и дашборды наборов (имена в заголовках); сохранение заводит недостающие уровни мнемокода</remarks>
    [TelegrafInputsRefresh]
    [SignalSetDashboardsRefresh]
    public class SignalController : StandControllerBase<Signal, SignalDTO>
    {
        /// <summary>
        /// Читает значение узла по серверу и адресу из формы — сохранять сигнал не нужно
        /// </summary>
        [HttpPost]
        public async Task<OpcTagCheckDTO> CheckTag(SignalDTO dto)
        {
            string address = dto?.Address?.Trim();
            if (!OpcNodeAddress.TryParse(address, out _))
                return new OpcTagCheckDTO { Message = "Адрес не разобран: ожидается ns=<индекс>;s=<id> или nsu=<uri>;s=<id>" };

            string endpoint;
            using (UnitOfWork.StartReadOnly())
                endpoint = Resolve<IRepository<OpcServer>>().GetByUId(dto.OpcServerUId)?.Endpoint;
            if (endpoint == null)
                return new OpcTagCheckDTO { Message = "Сервер не выбран" };

            Stopwatch watch = Stopwatch.StartNew();
            try
            {
                OpcUaTagValue value = await ModuleOpcUaClient.Create().ReadValueAsync(endpoint, address);
                return new OpcTagCheckDTO
                {
                    IsSuccess = value.IsGood,
                    Message = value.IsGood ? null : $"Статус {value.Status}",
                    Value = value.Value,
                    DataType = value.DataType,
                    Status = value.Status,
                    SourceTimestamp = value.SourceTimestamp,
                    ElapsedMs = watch.ElapsedMilliseconds,
                };
            }
            catch (Exception e) when (e is ServiceResultException || e is TimeoutException)
            {
                return new OpcTagCheckDTO { Message = e.Message, ElapsedMs = watch.ElapsedMilliseconds };
            }
        }

        /// <inheritdoc />
        protected override ConverterBase<Signal, SignalDTO> GetConverter() => new SignalConverter();

        /// <inheritdoc />
        protected override SavingResult Validate(SignalDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных сигнала");

            var result = new SavingResult(true);

            string mnemoCode = dto.MnemoCode?.Trim();
            if (string.IsNullOrEmpty(mnemoCode))
                result.AddValidationError("Мнемокод обязателен", nameof(dto.MnemoCode));
            else if (!MnemoLevels.IsPath(mnemoCode))
                result.AddValidationError("Уровни через точку: латиница, цифры, подчёркивание", nameof(dto.MnemoCode));

            string address = dto.Address?.Trim();
            if (string.IsNullOrEmpty(address))
                result.AddValidationError("Адрес обязателен", nameof(dto.Address));
            else if (!OpcNodeAddress.TryParse(address, out _))
                result.AddValidationError("Адрес не разобран: ожидается ns=<индекс>;s=<id> или nsu=<uri>;s=<id>", nameof(dto.Address));

            if (!SignalPeriods.All.Contains(dto.Period))
                result.AddValidationError($"Период — одно из значений: {string.Join(", ", SignalPeriods.All)} мс", nameof(dto.Period));

            using (UnitOfWork.StartReadOnly())
            {
                if (dto.OpcServerUId == Guid.Empty || Resolve<IRepository<OpcServer>>().GetByUId(dto.OpcServerUId) == null)
                    result.AddValidationError("Сервер обязателен", nameof(dto.OpcServerUId));

                if (!string.IsNullOrEmpty(mnemoCode) && Repository.Query.Any(x => x.MnemoCode == mnemoCode && x.UId != dto.UId))
                    result.AddValidationError($"Мнемокод {mnemoCode} уже занят", nameof(dto.MnemoCode));

                if (!string.IsNullOrEmpty(address) && Repository.Query.Any(x => x.OpcServer.UId == dto.OpcServerUId && x.Address == address && x.UId != dto.UId))
                    result.AddValidationError("Этот узел сервера уже заведён другим сигналом", nameof(dto.Address));
            }

            return result;
        }

        /// <inheritdoc />
        protected override void SaveBeforeCommit(Signal entity)
        {
            base.SaveBeforeCommit(entity);
            MnemoLevels.Ensure(entity.MnemoCode);
        }
    }
}
