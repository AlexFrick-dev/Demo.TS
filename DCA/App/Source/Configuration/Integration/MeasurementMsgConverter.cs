using Promatis.Core;
using Promatis.Core.Events;
using Promatis.Core.Integration;
using Promatis.Demo.MES.TS.TS.Integration.Interface;
using Promatis.MES.DCA.Domain;
using StandParameter = Promatis.Demo.MES.TS.DCA.Domain.TechnologicalParameter;

namespace Promatis.Demo.MES.TS.DCA.Configuration
{
    /// <summary>
    /// Конвертер метода расчёта в измерение для TS
    /// </summary>
    /// <remarks>Проходит по ссылкам записи: TS получает готовые коды и наименования и ничего не разрешает сам</remarks>
    public class MeasurementMsgConverter : IMessageConverter<CrudEventArgs<TechnologicalParameterCalcMethod>, MeasurementMsg>
    {
        /// <inheritdoc />
        public MeasurementMsg Convert(CrudEventArgs<TechnologicalParameterCalcMethod> args) => Convert(args.Data, args.ChangeType);

        /// <summary>
        /// Собирает сообщение по записи метода расчёта
        /// </summary>
        public static MeasurementMsg Convert(TechnologicalParameterCalcMethod entity, ChangeType changeType)
        {
            var parameter = entity.TechnologicalParameter as StandParameter;

            return new MeasurementMsg
            {
                ChangeType = changeType,
                UId = entity.UId,
                UnitCode = entity.Unit?.MnemoCode,
                UnitName = entity.Unit?.Name,
                OperationCode = entity.TechnologicalOperation?.MnemoCode,
                OperationName = entity.TechnologicalOperation?.Name,
                ParameterCode = entity.TechnologicalParameter?.MnemoCode,
                ParameterName = entity.TechnologicalParameter?.Name,
                UnitMeasure = parameter?.UnitMeasure?.ShortName ?? parameter?.UnitMeasure?.Name,
                CalculationMethod = (CalculationMethod)(int)entity.CalculationMethod,
            };
        }
    }
}
