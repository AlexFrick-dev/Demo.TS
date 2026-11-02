using System;
using System.Linq.Expressions;
using Promatis.Controllers;
using Promatis.Domain;
using Promatis.MES.DCA.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Конвертер технологической операции
    /// </summary>
    public class TechnologicalOperationConverter : ConverterBase<TechnologicalOperation, TechnologicalOperationDTO>
    {
        /// <inheritdoc />
        public override Expression<Func<TechnologicalOperation, TechnologicalOperationDTO>> Projection => entity => new TechnologicalOperationDTO
        {
            UId = entity.UId,
            MnemoCode = entity.MnemoCode,
            Name = entity.Name,
        };

        /// <inheritdoc />
        public override TechnologicalOperationDTO Convert(TechnologicalOperation entity) => entity == null ? null : Projection.Compile()(entity);

        /// <inheritdoc />
        protected override TechnologicalOperation CreateEntity(TechnologicalOperationDTO dto)
        {
            TechnologicalOperation entity = new TechnologicalOperationFactory().Create(dto.Name);
            entity.MnemoCode = dto.MnemoCode;
            return entity;
        }

        /// <inheritdoc />
        protected override TechnologicalOperation UpdateEntity(TechnologicalOperationDTO dto)
        {
            TechnologicalOperation entity = Resolve<IRepository<TechnologicalOperation>>().GetByUId(dto.UId);
            entity.SetName(dto.Name);
            entity.MnemoCode = dto.MnemoCode;
            return entity;
        }
    }
}
