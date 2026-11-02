using System;
using System.Linq.Expressions;
using Promatis.Controllers;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Конвертер сервера OPC UA
    /// </summary>
    public class OpcServerConverter : ConverterBase<OpcServer, OpcServerDTO>
    {
        /// <inheritdoc />
        public override Expression<Func<OpcServer, OpcServerDTO>> Projection => entity => new OpcServerDTO
        {
            UId = entity.UId,
            Name = entity.Name,
            Endpoint = entity.Endpoint,
        };

        /// <inheritdoc />
        public override OpcServerDTO Convert(OpcServer entity) => entity == null ? null : Projection.Compile()(entity);

        /// <inheritdoc />
        protected override OpcServer CreateEntity(OpcServerDTO dto)
            => new OpcServerFactory().Create(dto.Name.Trim(), dto.Endpoint.Trim());

        /// <inheritdoc />
        protected override OpcServer UpdateEntity(OpcServerDTO dto)
        {
            OpcServer entity = Resolve<IRepository<OpcServer>>().GetByUId(dto.UId);
            entity.SetName(dto.Name.Trim());
            entity.Endpoint = dto.Endpoint.Trim();
            return entity;
        }
    }
}
