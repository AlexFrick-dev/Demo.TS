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
        public static void Ensure(string mnemoCode) => Ensure(new[] { mnemoCode });

        /// <summary>
        /// Заводит недостающие уровни мнемокодов сразу нескольких сигналов — одним запросом
        /// </summary>
        /// <remarks>Для обхода шаблонов: сотни новых сигналов делят уровни, и каждый уровень должен завестись один раз</remarks>
        public static void Ensure(IEnumerable<string> mnemoCodes) => Ensure(mnemoCodes, null);

        /// <summary>
        /// Заводит недостающие уровни мнемокодов и даёт уровням описания
        /// </summary>
        /// <param name="mnemoCodes">Мнемокоды сигналов</param>
        /// <param name="names">
        /// Путь уровня → описание; новый уровень без описания — его сегмент. Существующий уровень получает описание,
        /// только если его описание — сегмент: уровень, переименованный вручную, не трогается
        /// </param>
        public static void Ensure(IEnumerable<string> mnemoCodes, IReadOnlyDictionary<string, string> names)
        {
            names = names ?? new Dictionary<string, string>();
            List<string> paths = mnemoCodes
                .SelectMany(code =>
                {
                    string[] parts = code.Split(Separator);
                    return Enumerable.Range(1, parts.Length - 1).Select(count => string.Join(Separator.ToString(), parts.Take(count)));
                })
                .Concat(names.Keys)
                .Distinct()
                .ToList();
            if (paths.Count == 0)
                return;

            var repository = Resolve<IRepository<MnemoLevel>>();
            var existing = new Dictionary<string, MnemoLevel>();
            // IN по частям: у PostgreSQL предел параметров запроса
            foreach (List<string> chunk in paths.Select((x, i) => new { x, i }).GroupBy(x => x.i / 1000, x => x.x).Select(x => x.ToList()))
            {
                foreach (MnemoLevel level in repository.Query.Where(x => chunk.Contains(x.MnemoCode)).ToList())
                    existing[level.MnemoCode] = level;
            }

            var factory = new MnemoLevelFactory();
            foreach (string path in paths)
            {
                string segment = Segment(path);
                names.TryGetValue(path, out string name);
                if (!existing.TryGetValue(path, out MnemoLevel level))
                    repository.Add(factory.Create(path, name ?? segment));
                else if (name != null && level.Name == segment && name != segment)
                    level.SetName(name);
            }
        }

        /// <summary>
        /// Последний сегмент пути уровня — описание уровня по умолчанию
        /// </summary>
        public static string Segment(string path) => path.Substring(path.LastIndexOf(Separator) + 1);
    }
}
