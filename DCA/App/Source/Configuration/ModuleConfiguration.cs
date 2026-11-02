using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Http;
using Microsoft.Owin;
using Microsoft.Owin.FileSystems;
using Microsoft.Owin.StaticFiles;
using Owin;
using Promatis.Core;
using Promatis.Core.Integration;
using Promatis.Core.Logging;
using Promatis.Data;
using Promatis.Domain;
using Promatis.Demo.MES.TS.TS.Integration.Interface;
using Promatis.Integration.Extensions;
using Promatis.MES.DCA.Domain;

namespace Promatis.Demo.MES.TS.DCA.Configuration
{
    public class ModuleConfiguration : Promatis.MES.DCA.Configuration.ModuleConfigurationBase
    {
        private const string UiPath = "/ui";
        private const string UiFolder = "wwwroot";

        protected override void InitializeDao(IIoCContainer container, ILogger logger)
        {
            new Promatis.Data.NH.NHDaoConfigurator().Configure(container, logger);
        }

        protected override IIoCContainer SetIoCContainer() => new Promatis.IoC.DryIoc.DryIocContainer();

        /// <summary>
        /// Создание, изменение и удаление метода расчёта уходит в TS измерением — после коммита
        /// </summary>
        protected override void RegisterTriggers(IDomainTriggerManager manager, IIntegrationBus bus)
        {
            base.RegisterTriggers(manager, bus);

            manager.RegisterPublisher<TechnologicalParameterCalcMethod, MeasurementMsg, MeasurementMsgConverter>(TriggerType.All,
                EventNames.Measurement, bus);
        }

        /// <inheritdoc />
        protected override void BeforeRun(AppRunningMode mode, IIoCContainer container, ILogger logger)
        {
            base.BeforeRun(mode, container, logger);

            IntegrationBus.StartListen();
            PublishAllMeasurements(logger);
        }

        /// <inheritdoc />
        protected override void BeforeStop(ILogger logger)
        {
            IntegrationBus.StopListen();
            base.BeforeStop(logger);
        }

        /// <summary>
        /// Начальная загрузка: триггер ловит только изменения, поэтому при старте в TS уходят все методы расчёта.
        /// TS принимает их upsert-ом; сбой не мешает старту модуля
        /// </summary>
        private void PublishAllMeasurements(ILogger logger)
        {
            try
            {
                MeasurementMsg[] messages;
                using (UnitOfWork.StartReadOnly())
                {
                    messages = Core.IoC.Resolve<IRepository<TechnologicalParameterCalcMethod>>().Query.ToList()
                        .Select(x => MeasurementMsgConverter.Convert(x, ChangeType.Update))
                        .ToArray();
                }

                foreach (MeasurementMsg message in messages)
                    IntegrationBus.PublishEvent(EventNames.Measurement, message, ttl: 0);

                logger.Info($"Измерения отправлены в TS: {messages.Length}");
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Не удалось отправить измерения в TS");
            }
        }

        /// <summary>
        /// Раздаёт SPA стенда по пути <c>/ui</c> из папки <c>wwwroot</c> модуля; остальное — WebApi.
        /// </summary>
        protected override void InitializeAppBuilder(IAppBuilder builder, HttpConfiguration config, IIoCContainer iocContainer, ILogger logger)
        {
            string moduleDir = Path.GetDirectoryName(typeof(ModuleConfiguration).Assembly.Location);
            string uiDir = Path.Combine(moduleDir, UiFolder);

            if (Directory.Exists(uiDir))
            {
                var fileSystem = new PhysicalFileSystem(uiDir);
                builder.Map(UiPath, ui =>
                {
                    ui.UseFileServer(new FileServerOptions { FileSystem = fileSystem });

                    // Клиентский роутинг: неизвестный путь внутри /ui отдаёт index.html.
                    // Путь с расширением — запрос файла; его отсутствие — 404, а не страница.
                    ui.Run(context =>
                    {
                        if (Path.HasExtension(context.Request.Path.Value))
                        {
                            context.Response.StatusCode = 404;
                            return Task.CompletedTask;
                        }


                        context.Response.ContentType = "text/html; charset=utf-8";
                        return context.Response.WriteAsync(File.ReadAllBytes(Path.Combine(uiDir, "index.html")));
                    });
                });
            }
            else
            {
                logger.Warn($"Папка SPA не найдена: {uiDir}. Путь {UiPath} не обслуживается.");
            }

            base.InitializeAppBuilder(builder, config, iocContainer, logger);
        }
    }
}
