using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using Promatis.Controllers;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Demo.MES.TS.TS.Integration.Interface;
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Контроллер измерений DCA
    /// </summary>
    /// <remarks>
    /// Измерения создаёт и удаляет только шина — CRUD платформенного ControllerBase здесь не нужен.
    /// В UI меняется одно: сигнал, по ряду которого считается значение.
    /// </remarks>
    [AllowAnonymous]
    public class MeasurementController : ApiControllerBase
    {
        /// <summary>
        /// Все измерения
        /// </summary>
        [HttpGet]
        public List<MeasurementDTO> GetList()
        {
            using (UnitOfWork.StartReadOnly())
            {
                return Resolve<IRepository<Measurement>>().Query
                    .Select(x => new MeasurementDTO
                    {
                        UId = x.UId,
                        UnitCode = x.UnitCode,
                        UnitName = x.UnitName,
                        OperationCode = x.OperationCode,
                        OperationName = x.OperationName,
                        ParameterCode = x.ParameterCode,
                        ParameterName = x.ParameterName,
                        UnitMeasure = x.UnitMeasure,
                        CalculationMethod = x.CalculationMethod,
                        SignalMnemoCode = x.Signal != null ? x.Signal.MnemoCode : null,
                        SignalCode = x.Signal != null ? x.Signal.Code : null,
                        SignalName = x.Signal != null ? x.Signal.Name : null,
                    })
                    .ToList();
            }
        }

        /// <summary>
        /// Связывает измерение с сигналом по мнемокоду; пустой мнемокод снимает связь
        /// </summary>
        [HttpPost]
        public SavingResult Save(MeasurementDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных измерения");

            string mnemoCode = dto.SignalMnemoCode?.Trim();

            using (UnitOfWork.Start())
            {
                Measurement entity = Resolve<IRepository<Measurement>>().GetByUId(dto.UId);
                if (entity == null)
                    return new SavingResult(false, "Измерение не найдено — его могли удалить в DCA");

                Signal signal = null;
                if (!string.IsNullOrEmpty(mnemoCode))
                {
                    var result = new SavingResult(true);
                    if (entity.CalculationMethod == CalculationMethod.None)
                        result.AddValidationError("Метод расчёта не задан — сигнал не нужен", nameof(dto.SignalMnemoCode));
                    else if ((signal = Resolve<IRepository<Signal>>().Query.FirstOrDefault(x => x.MnemoCode == mnemoCode)) == null)
                        result.AddValidationError($"Сигнал {mnemoCode} не найден", nameof(dto.SignalMnemoCode));

                    if (!result.IsSuccess)
                        return result;
                }

                entity.Signal = signal;
                UnitOfWork.Commit();

                return new SavingResult(true) { UId = entity.UId };
            }
        }
    }
}
