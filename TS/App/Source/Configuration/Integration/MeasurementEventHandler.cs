using Promatis.Core;
using Promatis.Core.Integration;
using Promatis.Core.Logging;
using Promatis.Data;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Demo.MES.TS.TS.Integration.Interface;
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Configuration
{
    /// <summary>
    /// Приём измерений DCA: upsert по <see cref="MeasurementMsg.UId"/>, удаление — вместе со ссылкой на сигнал
    /// </summary>
    /// <remarks>
    /// Ссылка на сигнал при изменении сохраняется: за смысл правки отвечает тот, кто правит.
    /// Исключение — метод <see cref="CalculationMethod.None"/>: такому измерению сигнал не нужен, ссылка снимается.
    /// Конфигурацию Telegraf приём не меняет.
    /// </remarks>
    public class MeasurementEventHandler : IEventHandler<MeasurementMsg>
    {
        /// <inheritdoc />
        public void ProcessMessage(string eventName, MeasurementMsg message)
        {
            using (UnitOfWork.Start())
            {
                var repository = Resolve<IRepository<Measurement>>();
                Measurement entity = repository.GetByUId(message.UId);

                if (message.ChangeType == ChangeType.Delete)
                {
                    if (entity != null)
                        repository.Remove(entity);
                }
                else
                {
                    if (entity == null)
                    {
                        entity = new MeasurementFactory().Create(message.UId);
                        Fill(entity, message);
                        repository.Add(entity);
                    }
                    else
                    {
                        Fill(entity, message);
                    }
                }

                UnitOfWork.Commit();
            }

            Logger.Info($"Измерение DCA принято: {message}");
        }

        private static void Fill(Measurement entity, MeasurementMsg message)
        {
            entity.UnitCode = message.UnitCode;
            entity.UnitName = message.UnitName;
            entity.OperationCode = message.OperationCode;
            entity.OperationName = message.OperationName;
            entity.ParameterCode = message.ParameterCode;
            entity.ParameterName = message.ParameterName;
            entity.UnitMeasure = message.UnitMeasure;
            entity.CalculationMethod = message.CalculationMethod;

            if (message.CalculationMethod == CalculationMethod.None)
                entity.Signal = null;
        }
    }
}
