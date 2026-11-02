using System;
using System.Linq.Expressions;
using Promatis.Controllers;
using Promatis.Domain;
using Promatis.MES.DCA.Domain;
using static Promatis.Core.IoC;
using StandParameter = Promatis.Demo.MES.TS.DCA.Domain.TechnologicalParameter;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Конвертер метода расчёта параметра
    /// </summary>
    public class TechnologicalParameterCalcMethodConverter : ConverterBase<TechnologicalParameterCalcMethod, TechnologicalParameterCalcMethodDTO>
    {
        /// <inheritdoc />
        public override Expression<Func<TechnologicalParameterCalcMethod, TechnologicalParameterCalcMethodDTO>> Projection => entity => new TechnologicalParameterCalcMethodDTO
        {
            UId = entity.UId,
            UnitUId = entity.Unit != null ? entity.Unit.UId : (Guid?)null,
            TechnologicalOperationUId = entity.TechnologicalOperation != null ? entity.TechnologicalOperation.UId : (Guid?)null,
            TechnologicalParameterUId = entity.TechnologicalParameter != null ? entity.TechnologicalParameter.UId : (Guid?)null,
            CalculationMethod = entity.CalculationMethod,
        };

        /// <inheritdoc />
        public override TechnologicalParameterCalcMethodDTO Convert(TechnologicalParameterCalcMethod entity) => entity == null ? null : new TechnologicalParameterCalcMethodDTO
        {
            UId = entity.UId,
            UnitUId = entity.Unit?.UId,
            TechnologicalOperationUId = entity.TechnologicalOperation?.UId,
            TechnologicalParameterUId = entity.TechnologicalParameter?.UId,
            CalculationMethod = entity.CalculationMethod,
        };

        /// <inheritdoc />
        protected override TechnologicalParameterCalcMethod CreateEntity(TechnologicalParameterCalcMethodDTO dto)
        {
            TechnologicalParameterCalcMethod entity = new TechnologicalParameterCalcMethodFactory().Create(
                Resolve<IRepository<Unit>>().GetByUId(dto.UnitUId.Value),
                Resolve<IRepository<TechnologicalOperation>>().GetByUId(dto.TechnologicalOperationUId.Value),
                Resolve<IRepository<StandParameter>>().GetByUId(dto.TechnologicalParameterUId.Value));
            entity.CalculationMethod = dto.CalculationMethod;
            return entity;
        }

        /// <inheritdoc />
        /// <remarks>Подразделение, операция и параметр — ключ метода; меняется только сам метод</remarks>
        protected override TechnologicalParameterCalcMethod UpdateEntity(TechnologicalParameterCalcMethodDTO dto)
        {
            TechnologicalParameterCalcMethod entity = Resolve<IRepository<TechnologicalParameterCalcMethod>>().GetByUId(dto.UId);
            entity.CalculationMethod = dto.CalculationMethod;
            return entity;
        }
    }
}
