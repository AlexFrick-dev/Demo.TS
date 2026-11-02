using System;
using System.Linq;
using System.Web.Http;
using Promatis.Controllers;
using Promatis.Core;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.Domain;
using Promatis.MES.DCA.Domain;
using Promatis.MES.Domain.Interface;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Контроллер технологических операций на подразделениях
    /// </summary>
    public class TechnologicalOperationUnitController : StandControllerBase<TechnologicalOperationUnit, TechnologicalOperationUnitDTO>
    {
        /// <inheritdoc />
        protected override ConverterBase<TechnologicalOperationUnit, TechnologicalOperationUnitDTO> GetConverter() => new TechnologicalOperationUnitConverter();

        /// <inheritdoc />
        protected override SavingResult Validate(TechnologicalOperationUnitDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных операции на подразделении");

            var result = new SavingResult(true);
            bool isNew = dto.UId == Guid.Empty;

            if (isNew && dto.UnitUId == null)
                result.AddValidationError("Подразделение обязательно", nameof(dto.UnitUId));

            if (isNew && dto.TechnologicalOperationUId == null)
                result.AddValidationError("Технологическая операция обязательна", nameof(dto.TechnologicalOperationUId));

            if (!Enum.IsDefined(typeof(TechnologicalOperationUnitType), dto.Type))
                result.AddValidationError("Неизвестный тип", nameof(dto.Type));

            if (isNew && dto.UnitUId != null && dto.TechnologicalOperationUId != null)
            {
                using (UnitOfWork.StartReadOnly())
                {
                    if (!Resolve<IRepository<Unit>>().Query.Any(x => x.UId == dto.UnitUId))
                        result.AddValidationError("Подразделение не найдено", nameof(dto.UnitUId));

                    if (!Resolve<IRepository<TechnologicalOperation>>().Query.Any(x => x.UId == dto.TechnologicalOperationUId))
                        result.AddValidationError("Технологическая операция не найдена", nameof(dto.TechnologicalOperationUId));

                    if (Repository.Query.Any(x => x.Unit.UId == dto.UnitUId && x.TechnologicalOperation.UId == dto.TechnologicalOperationUId))
                        result.AddValidationError("Эта операция уже назначена подразделению", nameof(dto.TechnologicalOperationUId));
                }
            }

            return result;
        }

        /// <summary>
        /// Удаляет пару вместе с её методами расчёта
        /// </summary>
        /// <remarks>Методы ссылаются на подразделение и операцию, а не на пару — без этого остались бы висеть</remarks>
        /// <param name="uid">Идентификатор пары</param>
        [HttpGet]
        public OperationResult RemoveWithCalcMethods(Guid uid)
        {
            Guard.IsNotEmpty(uid);

            using (UnitOfWork.Start())
            {
                TechnologicalOperationUnit pair = Repository.GetByUId(uid);
                Guid unitUId = pair.Unit.UId;
                Guid operationUId = pair.TechnologicalOperation.UId;

                var methods = Resolve<IRepository<TechnologicalParameterCalcMethod>>();
                foreach (TechnologicalParameterCalcMethod method in methods.Query
                             .Where(x => x.Unit.UId == unitUId && x.TechnologicalOperation.UId == operationUId)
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
