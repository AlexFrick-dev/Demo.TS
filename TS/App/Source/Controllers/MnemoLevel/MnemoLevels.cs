using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Пути уровней мнемокода
    /// </summary>
    public static class MnemoLevels
    {
        /// <summary>
        /// Разделитель уровней
        /// </summary>
        public const char Separator = '.';

        private static readonly Regex PathPattern = new Regex(@"^[A-Za-z0-9_]+(\.[A-Za-z0-9_]+)*$");

        /// <summary>
        /// Уровни через точку; уровень — латиница, цифры и подчёркивание
        /// </summary>
        public static bool IsPath(string value) => value != null && PathPattern.IsMatch(value);

        /// <summary>
        /// Заводит недостающие уровни мнемокода сигнала — все пути, кроме последнего сегмента (он сам сигнал)
        /// </summary>
        /// <remarks>
        /// Вызывать внутри транзакции сохранения сигнала. Название нового уровня — его сегмент:
        /// уровень виден в дереве сразу, русское название дают переименованием.
        /// </remarks>
        public static void Ensure(string mnemoCode)
        {
            string[] parts = mnemoCode.Split(Separator);
            List<string> paths = Enumerable.Range(1, parts.Length - 1)
                .Select(count => string.Join(Separator.ToString(), parts.Take(count)))
                .ToList();
            if (paths.Count == 0)
                return;

            var repository = Resolve<IRepository<MnemoLevel>>();
            HashSet<string> existing = new HashSet<string>(repository.Query
                .Where(x => paths.Contains(x.MnemoCode))
                .Select(x => x.MnemoCode));

            var factory = new MnemoLevelFactory();
            foreach (string path in paths.Where(x => !existing.Contains(x)))
            {
                repository.Add(factory.Create(path, path.Substring(path.LastIndexOf(Separator) + 1)));
            }
        }
    }
}
