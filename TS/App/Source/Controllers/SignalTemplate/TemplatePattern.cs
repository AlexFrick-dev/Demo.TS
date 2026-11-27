using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Demo.MES.TS.TS.OpcUa;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Разобранный шаблон сигналов: фильтры уровней для обхода и сборка мнемокода и описания из захватов
    /// </summary>
    /// <remarks>
    /// Уровень — строка из литералов, <c>*</c> (любые символы) и вставок <c>{имя}</c> или <c>{имя:маска|маска}</c>.
    /// Сравнение с BrowseName — без учёта регистра. Маски мнемокода и описания — текст со вставками <c>{имя}</c>.
    /// Описание размечено по уровням мнемокода через <c>/</c> (<c>//</c> — сам знак): сегменты до последнего — описания уровней,
    /// последний — описание сигнала; пустой сегмент — уровень не описывается.
    /// В описании сигнала — вставки узла <c>{@description}</c>, <c>{@display}</c>; вставка может быть цепочкой
    /// <c>{@description|@display}</c> — первое непустое.
    /// </remarks>
    public sealed class TemplatePattern
    {
        /// <summary>
        /// Разделитель уровней пути
        /// </summary>
        public const char LevelSeparator = '/';

        private static readonly Regex CaptureName = new Regex(@"^[A-Za-z_][A-Za-z0-9_]*$");
        private static readonly Regex Insert = new Regex(@"\{([^{}]*)\}");
        private static readonly Regex MnemoInvalid = new Regex(@"[^A-Za-z0-9_.]");

        /// <summary>
        /// Вставка <c>Description</c> узла
        /// </summary>
        public const string NodeDescription = "@description";

        /// <summary>
        /// Вставка <c>DisplayName</c> узла
        /// </summary>
        public const string NodeDisplayName = "@display";

        private static readonly string[] NodeInserts = { NodeDescription, NodeDisplayName };

        private readonly Regex[] _levels;
        private readonly HashSet<string> _dataTypes;
        private readonly Regex[] _exclude;
        private readonly string _mnemoMask;
        private readonly string[] _nameMask;

        private TemplatePattern(Regex[] levels, HashSet<string> dataTypes, Regex[] exclude, string mnemoMask, string[] nameMask)
        {
            _levels = levels;
            _dataTypes = dataTypes;
            _exclude = exclude;
            _mnemoMask = mnemoMask;
            _nameMask = nameMask;
        }

        /// <summary>
        /// Разбирает шаблон
        /// </summary>
        /// <param name="template">Шаблон</param>
        /// <param name="errors">Ошибки по полям шаблона: <c>Path</c>, <c>MnemoMask</c>, <c>NameMask</c></param>
        /// <returns>Шаблон; при ошибках — <c>null</c></returns>
        public static TemplatePattern Parse(SignalTemplate template, out Dictionary<string, string> errors)
            => Parse(template.Path, template.MnemoMask, template.NameMask, template.DataTypes, template.Exclude, out errors);

        /// <summary>
        /// Разбирает шаблон по полям
        /// </summary>
        /// <param name="errors">Ошибки по полям шаблона: <c>Path</c>, <c>MnemoMask</c>, <c>NameMask</c></param>
        /// <returns>Шаблон; при ошибках — <c>null</c></returns>
        public static TemplatePattern Parse(string path, string mnemoMask, string nameMask, string dataTypes, string exclude,
            out Dictionary<string, string> errors)
        {
            errors = new Dictionary<string, string>();
            var captures = new HashSet<string>(StringComparer.Ordinal);
            var levels = new List<Regex>();

            string[] parts = (path ?? "").Trim().Trim(LevelSeparator).Split(LevelSeparator).Select(x => x.Trim()).ToArray();
            if (parts.Length == 1 && parts[0] == "")
                errors["Path"] = "Путь обязателен: уровни через /";
            else
            {
                for (int i = 0; i < parts.Length && !errors.ContainsKey("Path"); i++)
                {
                    if (parts[i] == "")
                        errors["Path"] = $"Уровень {i + 1} пустой";
                    else if (TryLevel(parts[i], captures, out Regex level, out string error))
                        levels.Add(level);
                    else
                        errors["Path"] = $"Уровень {i + 1}: {error}";
                }
            }

            string mnemo = string.IsNullOrWhiteSpace(mnemoMask) ? null : mnemoMask.Trim();
            string[] name = string.IsNullOrWhiteSpace(nameMask) ? null : SplitLevels(nameMask);
            if (!errors.ContainsKey("Path"))
            {
                CheckMask(mnemo, captures, false, "MnemoMask", errors);
                CheckMask(nameMask?.Trim(), captures, true, "NameMask", errors);

                // Вставки узла — только в описании сигнала: уровни мнемокода собраны из захватов и узлам один в один не соответствуют
                if (name != null && !errors.ContainsKey("NameMask")
                    && name.Take(name.Length - 1).Any(x => Insert.Matches(x).Cast<Match>().Any(m => m.Groups[1].Value.Contains("@"))))
                    errors["NameMask"] = "{@description} и {@display} — только в последнем сегменте: описании сигнала";

                int depth = mnemo == null ? levels.Count : mnemo.Split('.').Length;
                if (name != null && !errors.ContainsKey("NameMask") && name.Length != depth)
                    errors["NameMask"] = $"Уровней через /: {name.Length}, а в мнемокоде {depth} — по описанию на уровень, последнее — сигнала";
            }

            Regex[] excludes = Split(exclude, ';')
                .Select(x => new Regex("^" + Wildcard(x) + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                .ToArray();
            var types = new HashSet<string>(Split(dataTypes, ','), StringComparer.OrdinalIgnoreCase);

            return errors.Count > 0 ? null : new TemplatePattern(levels.ToArray(), types, excludes, mnemo, name);
        }

        /// <summary>
        /// Фильтры уровней для <see cref="OpcUaClient.FindAsync"/>: последний уровень — переменная с подходящим типом, не из исключений
        /// </summary>
        public IReadOnlyList<Func<OpcUaNode, bool>> Filters()
        {
            var filters = new List<Func<OpcUaNode, bool>>();
            for (int i = 0; i < _levels.Length; i++)
            {
                Regex level = _levels[i];
                if (i < _levels.Length - 1)
                    filters.Add(node => level.IsMatch(node.BrowseName));
                else
                    filters.Add(node => node.IsVariable && level.IsMatch(node.BrowseName)
                        && (_dataTypes.Count == 0 || node.DataType != null && _dataTypes.Contains(node.DataType))
                        && !_exclude.Any(x => x.IsMatch(node.BrowseName)));
            }

            return filters;
        }

        /// <summary>
        /// Захваты пути узла; путь не подходит — <c>null</c>
        /// </summary>
        /// <param name="path">BrowseName от Objects до узла</param>
        public Dictionary<string, string> Match(IReadOnlyList<string> path)
        {
            if (path.Count != _levels.Length)
                return null;

            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < path.Count; i++)
            {
                Match match = _levels[i].Match(path[i]);
                if (!match.Success)
                    return null;
                foreach (string group in _levels[i].GetGroupNames().Where(x => !char.IsDigit(x[0])))
                    values[group] = match.Groups[group].Value;
            }

            return values;
        }

        /// <summary>
        /// Мнемокод узла: маска с захватами или путь через точку; символы вне <c>A-Z 0-9 _ .</c> — <c>_</c>, верхний регистр
        /// </summary>
        public string MnemoCode(IReadOnlyList<string> path, IReadOnlyDictionary<string, string> captures)
        {
            string raw = _mnemoMask == null
                ? string.Join(".", path.Select(x => x.Replace('.', '_')))
                : Fill(_mnemoMask, captures);
            return MnemoInvalid.Replace(raw, "_").ToUpperInvariant();
        }

        /// <summary>
        /// Описание сигнала: последний сегмент маски с захватами; маски нет или сегмент пуст — мнемокод
        /// </summary>
        /// <param name="mnemoCode">Мнемокод сигнала</param>
        /// <param name="captures">Захваты пути</param>
        /// <param name="node">Узел сигнала — для вставок <c>{@description}</c> и <c>{@display}</c></param>
        public string Name(string mnemoCode, IReadOnlyDictionary<string, string> captures, OpcUaNode node = null)
        {
            var values = new Dictionary<string, string>(captures.ToDictionary(x => x.Key, x => x.Value), StringComparer.Ordinal)
            {
                [NodeDescription] = node?.Description,
                [NodeDisplayName] = node?.DisplayName,
            };
            string name = _nameMask == null ? "" : Fill(_nameMask[_nameMask.Length - 1], values).Trim();
            return name == "" ? mnemoCode : name;
        }

        /// <summary>
        /// Описания уровней мнемокода сигнала, кроме последнего: путь уровня → описание; пустые сегменты не входят
        /// </summary>
        /// <remarks>Захват с точкой меняет число уровней мнемокода — тогда сопоставить нельзя, и описаний нет</remarks>
        public Dictionary<string, string> LevelNames(string mnemoCode, IReadOnlyDictionary<string, string> captures)
        {
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            string[] parts = mnemoCode.Split('.');
            if (_nameMask == null || parts.Length != _nameMask.Length)
                return names;

            for (int i = 0; i < parts.Length - 1; i++)
            {
                string name = Fill(_nameMask[i], captures).Trim();
                if (name != "")
                    names[string.Join(".", parts.Take(i + 1))] = name;
            }

            return names;
        }

        // «Печь / Линия {n} / Клапан 1//2» → [Печь, Линия {n}, Клапан 1/2]
        private static string[] SplitLevels(string mask)
        {
            var levels = new List<string>();
            var current = new StringBuilder();
            for (int i = 0; i < mask.Length; i++)
            {
                if (mask[i] != LevelSeparator)
                    current.Append(mask[i]);
                else if (i + 1 < mask.Length && mask[i + 1] == LevelSeparator)
                {
                    current.Append(LevelSeparator);
                    i++;
                }
                else
                {
                    levels.Add(current.ToString().Trim());
                    current.Clear();
                }
            }

            levels.Add(current.ToString().Trim());
            return levels.ToArray();
        }

        // Вставка — имя или цепочка имён через |: первое непустое значение
        private static string Fill(string mask, IReadOnlyDictionary<string, string> values)
            => Insert.Replace(mask, m => m.Groups[1].Value.Split('|')
                .Select(x => values.TryGetValue(x.Trim(), out string value) ? value : null)
                .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? "");

        private static void CheckMask(string mask, HashSet<string> captures, bool nodeInserts, string field, Dictionary<string, string> errors)
        {
            if (mask == null)
                return;

            if (mask.Count(x => x == '{') != mask.Count(x => x == '}'))
            {
                errors[field] = "Непарные фигурные скобки";
                return;
            }

            string unknown = Insert.Matches(mask).Cast<Match>()
                .SelectMany(x => x.Groups[1].Value.Split('|').Select(y => y.Trim()))
                .FirstOrDefault(x => !captures.Contains(x) && !(nodeInserts && NodeInserts.Contains(x)));
            if (unknown != null && unknown.StartsWith("@"))
                errors[field] = nodeInserts
                    ? $"{{{unknown}}}: такой вставки узла нет; есть {{{NodeDescription}}}, {{{NodeDisplayName}}}"
                    : $"{{{unknown}}}: вставки узла — только в описании";
            else if (unknown != null)
                errors[field] = captures.Count == 0
                    ? $"{{{unknown}}}: в пути нет захватов"
                    : $"{{{unknown}}}: такого захвата в пути нет; есть {string.Join(", ", captures.Select(x => "{" + x + "}"))}";
        }

        // Уровень → регулярное выражение целиком по BrowseName
        private static bool TryLevel(string level, HashSet<string> captures, out Regex regex, out string error)
        {
            regex = null;
            error = null;
            var pattern = new StringBuilder("^");
            int pos = 0;
            while (pos < level.Length)
            {
                int open = level.IndexOf('{', pos);
                int stray = level.IndexOf('}', pos);
                if (stray >= 0 && (open < 0 || stray < open))
                {
                    error = "лишняя }";
                    return false;
                }

                if (open < 0)
                {
                    pattern.Append(Wildcard(level.Substring(pos)));
                    break;
                }

                pattern.Append(Wildcard(level.Substring(pos, open - pos)));
                int close = level.IndexOf('}', open);
                if (close < 0)
                {
                    error = "нет закрывающей }";
                    return false;
                }

                string body = level.Substring(open + 1, close - open - 1);
                int colon = body.IndexOf(':');
                string name = (colon < 0 ? body : body.Substring(0, colon)).Trim();
                if (!CaptureName.IsMatch(name))
                {
                    error = $"имя захвата «{name}» — латиница, цифры, подчёркивание, не с цифры";
                    return false;
                }

                if (!captures.Add(name))
                {
                    error = $"захват {{{name}}} уже есть в пути";
                    return false;
                }

                string inner = ".+?";
                if (colon >= 0)
                {
                    string[] alternatives = body.Substring(colon + 1).Split('|').Select(x => x.Trim()).Where(x => x != "").ToArray();
                    if (alternatives.Length == 0)
                    {
                        error = $"у захвата {{{name}}} пустой фильтр";
                        return false;
                    }

                    inner = string.Join("|", alternatives.Select(Wildcard));
                }

                pattern.Append("(?<").Append(name).Append(">").Append(inner).Append(")");
                pos = close + 1;
            }

            pattern.Append("$");
            regex = new Regex(pattern.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return true;
        }

        // Маска с * → экранированное регулярное выражение
        private static string Wildcard(string mask) => string.Join(".*?", mask.Split('*').Select(Regex.Escape));

        private static IEnumerable<string> Split(string value, char separator)
            => (value ?? "").Split(separator).Select(x => x.Trim()).Where(x => x != "");
    }
}
