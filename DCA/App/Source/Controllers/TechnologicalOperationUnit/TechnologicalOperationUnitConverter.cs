using System;
using System.Linq.Expressions;
using Promatis.Controllers;
using Promatis.Domain;
using Promatis.MES.DCA.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Конвертер технологической операции на подразделении
    /// </summary>
    public class TechnologicalOperationUnitConverter : ConverterBase<TechnologicalOperationUnit, TechnologicalOperationUnitDTO>
    {
        /// <inheritdoc />
        public override Expression<Func<TechnologicalOperationUnit, TechnologicalOperationUnitDTO>> Projection => entity => new TechnologicalOperationUnitDTO
        {
            UId = entity.UId,
            UnitUId = entity.Unit != null ? entity.Unit.UId : (Guid?)null,
            TechnologicalOperationUId = entity.TechnologicalOperation != null ? entity.TechnologicalOperation.UId : (Guid?)null,
            Type = entity.Type,
        };

        /// <inheritdoc />
        public override TechnologicalOperationUnitDTO Convert(TechnologicalOperationUnit entity) => entity == null ? null : new TechnologicalOperationUnitDTO
        {
            UId = entity.UId,
            UnitUId = entity.Unit?.UId,
            TechnologicalOperationUId = entity.TechnologicalOperation?.UId,
            Type = entity.Type,
        };

        /// <inheritdoc />
        protected override TechnologicalOperationUnit CreateEntity(TechnologicalOperationUnitDTO dto)
        {
            TechnologicalOperationUnit entity = new TechnologicalOperationUnitFactory().Create(GetUnit(dto), GetOperation(dto));
            entity.Type = dto.Type;
            return entity;
        }

        /// <inheritdoc />
        /// <remarks>Подразделение и операцию пары не меняем: от них зависят методы расчёта. Меняется только тип.</remarks>
        protected override TechnologicalOperationUnit UpdateEntity(TechnologicalOperationUnitDTO dto)
        {
            TechnologicalOperationUnit entity = Resolve<IRepository<TechnologicalOperationUnit>>().GetByUId(dto.UId);
            entity.Type = dto.Type;
            return entity;
        }

        private static Unit GetUnit(TechnologicalOperationUnitDTO dto) => Resolve<IRepository<Unit>>().GetByUId(dto.UnitUId.Value);

        private static TechnologicalOperation GetOperation(TechnologicalOperationUnitDTO dto)
            => Resolve<IRepository<TechnologicalOperation>>().GetByUId(dto.TechnologicalOperationUId.Value);
    }
}
