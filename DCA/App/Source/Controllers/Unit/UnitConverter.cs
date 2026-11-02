using System;
using System.Linq.Expressions;
using Promatis.Controllers;
using Promatis.Domain;
using Promatis.MES.DCA.Domain;
using Promatis.MES.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Конвертер подразделения
    /// </summary>
    /// <remarks>Вид подразделения не редактируется отдельно — копируется из типа</remarks>
    public class UnitConverter : ConverterBase<Unit, UnitDTO>
    {
        // Ссылки читаются по идентификатору: NHibernate берёт его из FK-колонки без join,
        // поэтому корневые подразделения (Parent = null) не выпадают из списка.
        /// <inheritdoc />
        public override Expression<Func<Unit, UnitDTO>> Projection => entity => new UnitDTO
        {
            UId = entity.UId,
            MnemoCode = entity.MnemoCode,
            Name = entity.Name,
            UnitTypeUId = entity.UnitType != null ? entity.UnitType.UId : (Guid?)null,
            ParentUId = entity.Parent != null ? entity.Parent.UId : (Guid?)null,
            UnitKind = entity.UnitKind,
        };

        /// <inheritdoc />
        public override UnitDTO Convert(Unit entity) => entity == null ? null : new UnitDTO
        {
            UId = entity.UId,
            MnemoCode = entity.MnemoCode,
            Name = entity.Name,
            UnitTypeUId = entity.UnitType?.UId,
            ParentUId = entity.Parent?.UId,
            UnitKind = entity.UnitKind,
        };

        /// <inheritdoc />
        protected override Unit CreateEntity(UnitDTO dto)
        {
            UnitType unitType = GetUnitType(dto);

            // Create(name, code) фабрики бросает исключение: подразделение создаётся только с видом.
            Unit entity = new UnitFactory().Create(dto.Name, unitType.UnitKind);
            Fill(entity, dto, unitType);
            return entity;
        }

        /// <inheritdoc />
        protected override Unit UpdateEntity(UnitDTO dto)
        {
            Unit entity = Resolve<IRepository<Unit>>().GetByUId(dto.UId);
            entity.SetName(dto.Name);
            Fill(entity, dto, GetUnitType(dto));
            return entity;
        }

        private static void Fill(Unit entity, UnitDTO dto, UnitType unitType)
        {
            entity.MnemoCode = dto.MnemoCode;
            entity.UnitType = unitType;
            entity.SetUnitKind(unitType.UnitKind);
            entity.SetParent(dto.ParentUId == null ? null : Resolve<IRepository<Unit>>().GetByUId(dto.ParentUId.Value));
        }

        private static UnitType GetUnitType(UnitDTO dto) => Resolve<IRepository<UnitType>>().GetByUId(dto.UnitTypeUId.Value);
    }
}
