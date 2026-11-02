using System;
using System.Linq;
using Promatis.Controllers;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.Domain;
using Promatis.MES.DCA.Domain;
using Promatis.MES.Domain.Interface;
using static Promatis.Core.IoC;
using StandParameter = Promatis.Demo.MES.TS.DCA.Domain.TechnologicalParameter;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Контроллер методов расчёта параметров
    /// </summary>
    /// <remarks>
    /// Метод задаётся на пересечении операции на подразделении и параметра операции:
    /// пара «подразделение + операция» и пара «операция + параметр» должны существовать.
    /// </remarks>
    public class TechnologicalParameterCalcMethodController : StandControllerBase<TechnologicalParameterCalcMethod, TechnologicalParameterCalcMethodDTO>
    {
        /// <inheritdoc />
        protected override ConverterBase<TechnologicalParameterCalcMethod, TechnologicalParameterCalcMethodDTO> GetConverter() => new TechnologicalParameterCalcMethodConverter();

        /// <inheritdoc />
        protected override SavingResult Validate(TechnologicalParameterCalcMethodDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных метода расчёта");

            var result = new SavingResult(true);

            if (!Enum.IsDefined(typeof(CalculationMethod), dto.CalculationMethod))
                result.AddValidationError("Неизвестный метод расчёта", nameof(dto.CalculationMethod));

            if (dto.UId != Guid.Empty)
                return result;

            if (dto.UnitUId == null || dto.TechnologicalOperationUId == null)
                return new SavingResult(false, "Не указана операция на подразделении");

            if (dto.TechnologicalParameterUId == null)
            {
                result.AddValidationError("Параметр обязателен", nameof(dto.TechnologicalParameterUId));
                return result;
            }

            using (UnitOfWork.StartReadOnly())
            {
                bool unitPairExists = Resolve<IRepository<TechnologicalOperationUnit>>().Query
                    .Any(x => x.Unit.UId == dto.UnitUId && x.TechnologicalOperation.UId == dto.TechnologicalOperationUId);
                if (!unitPairExists)
                    return new SavingResult(false, "Операция не назначена подразделению");

                if (!Resolve<IRepository<StandParameter>>().Query.Any(x => x.UId == dto.TechnologicalParameterUId))
                {
                    result.AddValidationError("Параметр не найден", nameof(dto.TechnologicalParameterUId));
                    return result;
                }

                bool parameterPairExists = Resolve<IRepository<TechnologicalOperationParameter>>().Query
                    .Any(x => x.TechnologicalOperation.UId == dto.TechnologicalOperationUId && x.TechnologicalParameter.UId == dto.TechnologicalParameterUId);
                if (!parameterPairExists)
                    result.AddValidationError("Параметр не назначен операции", nameof(dto.TechnologicalParameterUId));

                bool duplicate = Repository.Query.Any(x => x.Unit.UId == dto.UnitUId
                                                           && x.TechnologicalOperation.UId == dto.TechnologicalOperationUId
                                                           && x.TechnologicalParameter.UId == dto.TechnologicalParameterUId);
                if (duplicate)
                    result.AddValidationError("Метод для этого параметра уже задан", nameof(dto.TechnologicalParameterUId));
            }

            return result;
        }
    }
}
