using System;
using System.Linq.Expressions;
using Promatis.Controllers;
using Promatis.Domain;
using Promatis.MES.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Конвертер единицы измерения
    /// </summary>
    public class UnitMeasureConverter : ConverterBase<UnitMeasure, UnitMeasureDTO>
    {
        /// <inheritdoc />
        public override Expression<Func<UnitMeasure, UnitMeasureDTO>> Projection => entity => new UnitMeasureDTO
        {
            UId = entity.UId,
            Code = entity.Code,
            MnemoCode = entity.MnemoCode,
            Name = entity.Name,
            ShortName = entity.ShortName,
            Precision = entity.Precision,
        };

        /// <inheritdoc />
        public override UnitMeasureDTO Convert(UnitMeasure entity) => entity == null ? null : Projection.Compile()(entity);

        /// <inheritdoc />
        protected override UnitMeasure CreateEntity(UnitMeasureDTO dto)
        {
            // Единственный разрешённый Create фабрики: остальные перегрузки бросают исключение.
            UnitMeasure entity = new UnitMeasureFactory<UnitMeasure>().Create(dto.Code.Value, dto.Name, dto.ShortName, dto.Precision);
            entity.MnemoCode = dto.MnemoCode;
            return entity;
        }

        /// <inheritdoc />
        protected override UnitMeasure UpdateEntity(UnitMeasureDTO dto)
        {
            UnitMeasure entity = Resolve<IRepository<UnitMeasure>>().GetByUId(dto.UId);
            entity.Code = dto.Code;
            entity.SetName(dto.Name);
            entity.MnemoCode = dto.MnemoCode;
            entity.SetShortName(dto.ShortName);
            entity.Precision = dto.Precision;
            return entity;
        }
    }
}
