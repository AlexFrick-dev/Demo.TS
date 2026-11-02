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
    /// Конвертер параметра технологической операции
    /// </summary>
    public class TechnologicalOperationParameterConverter : ConverterBase<TechnologicalOperationParameter, TechnologicalOperationParameterDTO>
    {
        /// <inheritdoc />
        public override Expression<Func<TechnologicalOperationParameter, TechnologicalOperationParameterDTO>> Projection => entity => new TechnologicalOperationParameterDTO
        {
            UId = entity.UId,
            TechnologicalOperationUId = entity.TechnologicalOperation != null ? entity.TechnologicalOperation.UId : (Guid?)null,
            TechnologicalParameterUId = entity.TechnologicalParameter != null ? entity.TechnologicalParameter.UId : (Guid?)null,
        };

        /// <inheritdoc />
        public override TechnologicalOperationParameterDTO Convert(TechnologicalOperationParameter entity) => entity == null ? null : new TechnologicalOperationParameterDTO
        {
            UId = entity.UId,
            TechnologicalOperationUId = entity.TechnologicalOperation?.UId,
            TechnologicalParameterUId = entity.TechnologicalParameter?.UId,
        };

        /// <inheritdoc />
        protected override TechnologicalOperationParameter CreateEntity(TechnologicalOperationParameterDTO dto)
            => new TechnologicalOperationParameterFactory().Create(
                Resolve<IRepository<TechnologicalOperation>>().GetByUId(dto.TechnologicalOperationUId.Value),
                Resolve<IRepository<StandParameter>>().GetByUId(dto.TechnologicalParameterUId.Value));

        /// <inheritdoc />
        /// <remarks>Операция и параметр — ключ пары, от них зависят методы расчёта; менять нечего</remarks>
        protected override TechnologicalOperationParameter UpdateEntity(TechnologicalOperationParameterDTO dto)
            => Resolve<IRepository<TechnologicalOperationParameter>>().GetByUId(dto.UId);
    }
}
