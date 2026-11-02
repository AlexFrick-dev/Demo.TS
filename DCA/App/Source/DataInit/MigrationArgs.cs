using System;
using System.Text;
using Promatis.Core.CommandLine;

namespace Promatis.Demo.MES.TS.DCA.DataInit
{
    /// <summary>
    /// Аргументы командной строки для запуска миграции
    /// </summary>
    [Serializable]
    [CommandLineArguments(Description = ArgumentDescription.Title)]
    internal sealed class MigrationArgs
    {
        /// <summary>
        /// Сборка со скриптами миграции
        /// </summary>
        [CommandLineParameter(
            Key = "version",
            Position = 1,
            DefaultValue = "-1",
            Description = ArgumentDescription.Assembly)]
        public string Version { get; set; }
        
        /// <summary>
        /// Признак запуска первоначальной инициализации данных
        /// </summary>
        [CommandLineParameter(
            Key = "seed",
            Position = 2,
            DefaultValue = true,
            ValueExample = "true",
            Description = ArgumentDescription.Seed)]
        public bool Seed { get; set; }

        /// <summary>
        /// Признак генерации SQL команд 
        /// </summary>
        [CommandLineParameter(
            Key = "sql",
            Position = 3,
            DefaultValue = false,
            Description = ArgumentDescription.Sql)]
        public bool Sql { get; set; }

        /// <summary>
        /// Признак отображения истории миграций 
        /// </summary>
        [CommandLineParameter(
            Key = "info",
            Position = 4,
            DefaultValue = false,
            Description = ArgumentDescription.Info)]
        public bool Info { get; set; }

        /// <summary>
        /// Получает информацию о параметрах и их значениях
        /// </summary>
        /// <returns></returns>
        public string GetInfo()
        {
            var sb = new StringBuilder();
            const string format = "{2,3}{0,-8}: {1}";
            sb.AppendLine("Параметры запуска:");
            sb.AppendLine(string.Format(format, "version", Version, " "));
            sb.AppendLine(string.Format(format, "seed", Seed, " "));
            sb.AppendLine(string.Format(format, "sql", Sql, " "));
            sb.AppendLine(string.Format(format, "info", Info, " "));
            return sb.ToString();
        }
    }

    /// <summary>
    /// Описание аргументов командной строки
    /// </summary>
    internal sealed class ArgumentDescription
    {
        public const string Title = "Выполняет обновление структуры БД на основе скриптов миграции";
        public const string Assembly = "Имя файла сборки, со скриптами миграции. Файл должен находится в том же каталоге, что и исполняемый файл";
        public const string Version = "Целевая версия миграции до которой необходимо обновить БД";
        public const string Seed = "Признак инициализации первоначальных данных при выполнении миграции. По умолчанию - true";
        public const string Sql = "Признак генерации SQL команд на основе скриптов миграции вместо обновленияБД. По умолчанию - false";
        public const string Info = "Признак отображения истории миграций. Миграция не производится. По умолчанию - false";
    }

}
