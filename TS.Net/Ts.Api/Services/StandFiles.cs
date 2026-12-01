using System.Text;

namespace Ts.Api.Services;

/// <summary>
/// Файлы, которые модуль пишет для контейнеров стенда: пути из конфигурации и атомарная запись.
/// </summary>
public static class StandFiles
{
    /// <summary>
    /// Путь из конфигурации; относительный — от папки модуля (content root). Пусто — <c>null</c>: файл не пишется.
    /// </summary>
    public static string? Resolve(IConfiguration configuration, IHostEnvironment environment, string key)
    {
        string? path = configuration[key];
        return string.IsNullOrWhiteSpace(path)
            ? null
            : Path.GetFullPath(Path.Combine(environment.ContentRootPath, path));
    }

    /// <summary>
    /// Пишет файл через временный рядом и замену: читатель не увидит недописанный файл.
    /// </summary>
    public static void WriteAtomic(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + ".tmp";
        File.WriteAllText(temp, content, new UTF8Encoding(false));
        File.Move(temp, path, overwrite: true);
    }
}
