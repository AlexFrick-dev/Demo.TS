using System;
using System.Linq;
using System.Linq.Expressions;
using Promatis.Controllers;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Конвертер сигнала
    /// </summary>
    public class SignalConverter : ConverterBase<Signal, SignalDTO>
    {
        /// <inheritdoc />
        public override Expression<Func<Signal, SignalDTO>> Projection => entity => new SignalDTO
        {
            UId = entity.UId,
            Code = entity.Code,
            MnemoCode = entity.MnemoCode,
            Name = entity.Name,
            OpcServerUId = entity.OpcServer.UId,
            OpcServerName = entity.OpcServer.Name,
            Address = entity.Address,
            Period = entity.Period,
            TemplateUId = entity.Template == null ? (Guid?)null : entity.Template.UId,
            TemplateName = entity.Template == null ? null : entity.Template.Name,
        };

        /// <inheritdoc />
        public override SignalDTO Convert(Signal entity) => entity == null ? null : Projection.Compile()(entity);

        /// <inheritdoc />
        protected override Signal CreateEntity(SignalDTO dto)
        {
            // Ключ ряда — следующий за максимальным: на стенде сигналы заводят вручную, гонки нет
            long code = (Resolve<IRepository<Signal>>().Query.Max(x => x.Code) ?? 0) + 1;
            return new SignalFactory().Create(code, dto.MnemoCode.Trim(), NameOf(dto), GetServer(dto), dto.Address.Trim(), dto.Period);
        }

        /// <inheritdoc />
        protected override Signal UpdateEntity(SignalDTO dto)
        {
            Signal entity = Resolve<IRepository<Signal>>().GetByUId(dto.UId);

            // Ручная правка сигнала шаблона отвязывает его: иначе следующий обход вернёт значения шаблона
            if (entity.Template != null && (entity.MnemoCode != dto.MnemoCode.Trim() || entity.Name != NameOf(dto)
                || entity.OpcServer.UId != dto.OpcServerUId || entity.Address != dto.Address.Trim() || entity.Period != dto.Period))
                entity.Template = null;

            entity.MnemoCode = dto.MnemoCode.Trim();
            entity.SetName(NameOf(dto));
            entity.OpcServer = GetServer(dto);
            entity.Address = dto.Address.Trim();
            entity.Period = dto.Period;
            return entity;
        }

        private static string NameOf(SignalDTO dto) => string.IsNullOrWhiteSpace(dto.Name) ? dto.MnemoCode.Trim() : dto.Name.Trim();

        private static OpcServer GetServer(SignalDTO dto) => Resolve<IRepository<OpcServer>>().GetByUId(dto.OpcServerUId);
    }
}
