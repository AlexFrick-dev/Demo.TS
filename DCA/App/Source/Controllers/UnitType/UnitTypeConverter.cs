using System;
using System.Linq.Expressions;
using Promatis.Controllers;
using Promatis.Domain;
using Promatis.MES.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Конвертер типа подразделения
    /// </summary>
    public class UnitTypeConverter : ConverterBase<UnitType, UnitTypeDTO>
    {
        /// <inheritdoc />
        public override Expression<Func<UnitType, UnitTypeDTO>> Projection => entity => new UnitTypeDTO
        {
            UId = entity.UId,
            MnemoCode = entity.MnemoCode,
            Name = entity.Name,
            UnitKind = entity.UnitKind,
        };

        /// <inheritdoc />
        public override UnitTypeDTO Convert(UnitType entity) => entity == null ? null : Projection.Compile()(entity);

        /// <inheritdoc />
        protected override UnitType CreateEntity(UnitTypeDTO dto)
        {
            // Create(name, code) фабрики бросает исключение: тип создаётся только с видом.
            UnitType entity = new UnitTypeFactory().Create(dto.Name, dto.UnitKind);
            entity.MnemoCode = dto.MnemoCode;
            return entity;
        }

        /// <inheritdoc />
        protected override UnitType UpdateEntity(UnitTypeDTO dto)
        {
            UnitType entity = Resolve<IRepository<UnitType>>().GetByUId(dto.UId);
            entity.SetName(dto.Name);
            entity.MnemoCode = dto.MnemoCode;
            entity.SetUnitKind(dto.UnitKind);
            return entity;
        }
    }
}
