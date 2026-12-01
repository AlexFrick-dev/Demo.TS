using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Ts.Data;
using Ts.Domain;

namespace Ts.Api.Controllers;

/// <summary>
/// Уровни мнемокода: путь из сегментов через точку.
/// </summary>
public static partial class MnemoLevels
{
    public const char Separator = '.';

    public const string PathHint = "Уровни через точку: латиница, цифры, подчёркивание";

    [GeneratedRegex(@"^[A-Za-z0-9_]+(\.[A-Za-z0-9_]+)*$")]
    private static partial Regex PathPattern();

    public static bool IsPath(string? value) => value != null && PathPattern().IsMatch(value);

    /// <summary>
    /// Последний сегмент пути.
    /// </summary>
    public static string Segment(string path) => path[(path.LastIndexOf(Separator) + 1)..];

    /// <summary>
    /// Заводит недостающие уровни над мнемокодами сигналов; новый уровень называется своим сегментом.
    /// </summary>
    /// <param name="names">Названия уровней по пути: новый уровень получает его; существующий — если ещё носит имя сегмента</param>
    public static async Task EnsureAsync(TsDbContext db, IEnumerable<string> mnemoCodes,
        IReadOnlyDictionary<string, string>? names = null, CancellationToken cancellationToken = default)
    {
        names ??= new Dictionary<string, string>();
        List<string> paths = mnemoCodes
            .SelectMany(code =>
            {
                string[] parts = code.Split(Separator);
                return Enumerable.Range(1, parts.Length - 1).Select(count => string.Join(Separator, parts.Take(count)));
            })
            .Concat(names.Keys)
            .Distinct()
            .ToList();
        if (paths.Count == 0)
            return;

        // Уровни, добавленные в этой же единице работы, ещё не в базе
        Dictionary<string, MnemoLevel> existing = db.MnemoLevels.Local
            .Where(x => x.MnemoCode != null)
            .ToDictionary(x => x.MnemoCode!);
        foreach (string[] chunk in paths.Chunk(1000))
        {
            foreach (MnemoLevel level in await db.MnemoLevels.Where(x => chunk.Contains(x.MnemoCode!)).ToListAsync(cancellationToken))
                existing[level.MnemoCode!] = level;
        }

        foreach (string path in paths)
        {
            string segment = Segment(path);
            names.TryGetValue(path, out string? name);
            if (!existing.TryGetValue(path, out MnemoLevel? level))
            {
                level = new MnemoLevel { Id = Guid.NewGuid(), MnemoCode = path, Name = name ?? segment };
                db.MnemoLevels.Add(level);
                existing[path] = level;
            }
            else if (name != null && level.Name == segment && name != segment)
            {
                level.Name = name;
            }
        }
    }
}
