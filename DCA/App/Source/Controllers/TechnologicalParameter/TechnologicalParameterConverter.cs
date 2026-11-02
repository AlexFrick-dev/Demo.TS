using System;
using System.Linq.Expressions;
using Promatis.Controllers;
using Promatis.Demo.MES.TS.DCA.Domain;
using Promatis.Domain;
using Promatis.MES.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Конвертер технологического параметра
    /// </summary>
    public class TechnologicalParameterConverter : ConverterBase<TechnologicalParameter, TechnologicalParameterDTO>
    {
        /// <inheritdoc />
        public override Expression<Func<TechnologicalParameter, TechnologicalParameterDTO>> Projection => entity => new TechnologicalParameterDTO
        {
            UId = entity.UId,
            MnemoCode = entity.MnemoCode,
            Name = entity.Name,
            UnitMeasureUId = entity.UnitMeasure.UId,
            UnitMeasureShortName = entity.UnitMeasure.ShortName,
        };

        /// <inheritdoc />
        public override TechnologicalParameterDTO Convert(TechnologicalParameter entity) => entity == null ? null : new TechnologicalParameterDTO
        {
            UId = entity.UId,
            MnemoCode = entity.MnemoCode,
            Name = entity.Name,
            UnitMeasureUId = entity.UnitMeasure?.UId,
            UnitMeasureShortName = entity.UnitMeasure?.ShortName,
        };

        /// <inheritdoc />
        protected override TechnologicalParameter CreateEntity(TechnologicalParameterDTO dto)
        {
            TechnologicalParameter entity = new TechnologicalParameterFactory().Create(dto.Name, GetUnitMeasure(dto));
            entity.MnemoCode = dto.MnemoCode;
            return entity;
        }

        /// <inheritdoc />
        protected override TechnologicalParameter UpdateEntity(TechnologicalParameterDTO dto)
        {
            TechnologicalParameter entity = Resolve<IRepository<TechnologicalParameter>>().GetByUId(dto.UId);
            entity.SetName(dto.Name);
            entity.MnemoCode = dto.MnemoCode;
            entity.UnitMeasure = GetUnitMeasure(dto);
            return entity;
        }

        private static UnitMeasure GetUnitMeasure(TechnologicalParameterDTO dto)
            => Resolve<IRepository<UnitMeasure>>().GetByUId(dto.UnitMeasureUId.Value);
    }
}
