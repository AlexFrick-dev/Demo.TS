using System;
using System.Linq.Expressions;
using Promatis.Controllers;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Конвертер уровня мнемокода
    /// </summary>
    public class MnemoLevelConverter : ConverterBase<MnemoLevel, MnemoLevelDTO>
    {
        /// <inheritdoc />
        public override Expression<Func<MnemoLevel, MnemoLevelDTO>> Projection => entity => new MnemoLevelDTO
        {
            UId = entity.UId,
            MnemoCode = entity.MnemoCode,
            Name = entity.Name,
        };

        /// <inheritdoc />
        public override MnemoLevelDTO Convert(MnemoLevel entity) => entity == null ? null : Projection.Compile()(entity);

        /// <inheritdoc />
        protected override MnemoLevel CreateEntity(MnemoLevelDTO dto)
            => new MnemoLevelFactory().Create(dto.MnemoCode.Trim(), dto.Name.Trim());

        /// <inheritdoc />
        protected override MnemoLevel UpdateEntity(MnemoLevelDTO dto)
        {
            // Путь — ключ уровня: меняется только название
            MnemoLevel entity = Resolve<IRepository<MnemoLevel>>().GetByUId(dto.UId);
            entity.SetName(dto.Name.Trim());
            return entity;
        }
    }
}
