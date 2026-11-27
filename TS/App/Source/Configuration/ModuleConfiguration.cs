using System;
using System.IO;
using System.Threading.Tasks;
using System.Web.Http;
using Microsoft.Owin;
using Microsoft.Owin.FileSystems;
using Microsoft.Owin.StaticFiles;
using Owin;
using Promatis.Configuration;
using Promatis.Core;
using Promatis.Core.Integration;
using Promatis.Core.Logging;
using Promatis.Demo.MES.TS.TS.Integration.Interface;

namespace Promatis.Demo.MES.TS.TS.Configuration
{
    public class ModuleConfiguration : BaseModuleConfiguration
    {
        private const string UiPath = "/ui";
        private const string UiFolder = "wwwroot";

        protected override void InitializeDao(IIoCContainer container, ILogger logger)
        {
            new Promatis.Data.NH.NHDaoConfigurator().Configure(container, logger);
        }

        protected override IIoCContainer SetIoCContainer() => new Promatis.IoC.DryIoc.DryIocContainer();

        /// <inheritdoc />
        protected override void RegisterEventHandlers(IIntegrationBus bus)
        {
            base.RegisterEventHandlers(bus);

            bus.SubscribeEvent(EventNames.Measurement, new MeasurementEventHandler());
        }

        /// <inheritdoc />
        protected override void BeforeRun(AppRunningMode mode, IIoCContainer container, ILogger logger)
        {
            base.BeforeRun(mode, container, logger);

            IntegrationBus.StartListen();

            TimeSpan? scan = Controllers.SignalTemplateScheduler.Start(logger);
            logger.Info(scan == null
                ? "Обход шаблонов сигналов по таймеру выключен (SignalTemplates.ScanMinutes = 0)."
                : $"Обход шаблонов сигналов: каждые {scan.Value.TotalMinutes:0.#} мин");
        }

        /// <inheritdoc />
        protected override void BeforeStop(ILogger logger)
        {
            Controllers.SignalTemplateScheduler.Stop();
            IntegrationBus.StopListen();
            base.BeforeStop(logger);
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

            WriteTelegrafInputs(logger);
            WriteSignalSetDashboards(logger);
        }

        /// <summary>
        /// Приводит дашборды наборов сигналов к базе; сбой не мешает старту модуля
        /// </summary>
        private static void WriteSignalSetDashboards(ILogger logger)
        {
            try
            {
                string dir = Controllers.SignalSetDashboards.Write();
                if (dir == null)
                    logger.Warn("Grafana.SetsDir не задан — дашборды наборов сигналов не пишутся.");
                else
                    logger.Info($"Дашборды наборов сигналов: {dir}");
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Не удалось записать дашборды наборов сигналов");
            }
        }

        /// <summary>
        /// Приводит файл входов Telegraf к справочнику сигналов; сбой не мешает старту модуля
        /// </summary>
        private static void WriteTelegrafInputs(ILogger logger)
        {
            try
            {
                string path = Controllers.TelegrafInputs.Write();
                if (path == null)
                    logger.Warn("Telegraf.InputsFile не задан — файл входов Telegraf не пишется.");
                else
                    logger.Info($"Файл входов Telegraf: {path}");
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Не удалось записать файл входов Telegraf");
            }
        }
    }
}
