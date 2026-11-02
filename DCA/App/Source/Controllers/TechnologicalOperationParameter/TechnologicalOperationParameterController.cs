using System;
using System.Linq;
using System.Web.Http;
using Promatis.Controllers;
using Promatis.Core;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.Domain;
using Promatis.MES.DCA.Domain;
using static Promatis.Core.IoC;
using StandParameter = Promatis.Demo.MES.TS.DCA.Domain.TechnologicalParameter;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Контроллер параметров технологических операций
    /// </summary>
    public class TechnologicalOperationParameterController : StandControllerBase<TechnologicalOperationParameter, TechnologicalOperationParameterDTO>
    {
        /// <inheritdoc />
        protected override ConverterBase<TechnologicalOperationParameter, TechnologicalOperationParameterDTO> GetConverter() => new TechnologicalOperationParameterConverter();

        /// <inheritdoc />
        protected override SavingResult Validate(TechnologicalOperationParameterDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных параметра операции");

            var result = new SavingResult(true);

            if (dto.UId != Guid.Empty)
                return result;

            if (dto.TechnologicalOperationUId == null)
                result.AddValidationError("Технологическая операция обязательна", nameof(dto.TechnologicalOperationUId));

            if (dto.TechnologicalParameterUId == null)
                result.AddValidationError("Параметр обязателен", nameof(dto.TechnologicalParameterUId));

            if (dto.TechnologicalOperationUId == null || dto.TechnologicalParameterUId == null)
                return result;

            using (UnitOfWork.StartReadOnly())
            {
                if (!Resolve<IRepository<TechnologicalOperation>>().Query.Any(x => x.UId == dto.TechnologicalOperationUId))
                    result.AddValidationError("Технологическая операция не найдена", nameof(dto.TechnologicalOperationUId));

                if (!Resolve<IRepository<StandParameter>>().Query.Any(x => x.UId == dto.TechnologicalParameterUId))
                    result.AddValidationError("Параметр не найден", nameof(dto.TechnologicalParameterUId));

                if (Repository.Query.Any(x => x.TechnologicalOperation.UId == dto.TechnologicalOperationUId && x.TechnologicalParameter.UId == dto.TechnologicalParameterUId))
                    result.AddValidationError("Этот параметр уже назначен операции", nameof(dto.TechnologicalParameterUId));
            }

            return result;
        }

        /// <summary>
        /// Удаляет пару вместе с методами расчёта этого параметра операции на всех подразделениях
        /// </summary>
        /// <remarks>Методы ссылаются на операцию и параметр, а не на пару — без этого остались бы висеть</remarks>
        /// <param name="uid">Идентификатор пары</param>
        [HttpGet]
        public OperationResult RemoveWithCalcMethods(Guid uid)
        {
            Guard.IsNotEmpty(uid);

            using (UnitOfWork.Start())
            {
                TechnologicalOperationParameter pair = Repository.GetByUId(uid);
                Guid operationUId = pair.TechnologicalOperation.UId;
                Guid parameterUId = pair.TechnologicalParameter.UId;

                var methods = Resolve<IRepository<TechnologicalParameterCalcMethod>>();
                foreach (TechnologicalParameterCalcMethod method in methods.Query
                             .Where(x => x.TechnologicalOperation.UId == operationUId && x.TechnologicalParameter.UId == parameterUId)
                             .ToList())
                {
                    methods.Remove(method);
                }

                Repository.Remove(pair);
                UnitOfWork.Commit();
            }

            return new OperationResult(true);
        }
    }
}
