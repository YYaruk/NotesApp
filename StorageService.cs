using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace NotesApp;

/// <summary>
/// Сохранение и загрузка заметок. У каждого пользователя свой файл: notes_логин.json.
/// Также умеет выгружать все заметки в ZIP-архив.
/// </summary>
public static class StorageService
{
    // Текущий вошедший пользователь (задаётся один раз после входа)
    public static string CurrentUser { get; private set; } = "";
    public static void SetUser(string username) => CurrentUser = username;

    private static string PathFor(string user) =>
        Path.Combine(AppContext.BaseDirectory, $"notes_{user.ToLowerInvariant()}.json");

    private static string FilePath => PathFor(CurrentUser);

    // WriteIndented — красивый JSON с отступами;
    // UnsafeRelaxedJsonEscaping — русские буквы пишутся как есть, а не \u0410...
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>Читает заметки текущего пользователя. Если файла нет или он повреждён — пустой список.</summary>
    public static List<Note> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new List<Note>();
            string json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<List<Note>>(json, Options) ?? new List<Note>();
        }
        catch (Exception)
        {
            return new List<Note>();
        }
    }

    /// <summary>Записывает весь список заметок текущего пользователя.</summary>
    public static void Save(List<Note> notes)
    {
        // Резервная копия: перед перезаписью сохраняем прошлую версию как .bak
        if (File.Exists(FilePath))
            File.Copy(FilePath, FilePath + ".bak", true);

        string json = JsonSerializer.Serialize(notes, Options);
        File.WriteAllText(FilePath, json);
    }

    /// <summary>Переносит заметки из старого общего notes.json первому зарегистрированному пользователю.</summary>
    public static void MigrateLegacyTo(string username)
    {
        string legacy = Path.Combine(AppContext.BaseDirectory, "notes.json");
        string target = PathFor(username);
        if (File.Exists(legacy) && !File.Exists(target))
            File.Copy(legacy, target);
    }

    /// <summary>
    /// Экспорт в ZIP: внутри notes.json со всеми заметками
    /// и папки по категориям, где каждая заметка — отдельный .txt файл.
    /// </summary>
    public static void ExportZip(List<Note> notes, string zipPath)
    {
        if (File.Exists(zipPath)) File.Delete(zipPath);

        using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        var utf8 = new UTF8Encoding(true); // с BOM, чтобы Блокнот правильно показал русский текст

        // 1) Все заметки одним JSON-файлом
        var jsonEntry = zip.CreateEntry("notes.json");
        using (var w = new StreamWriter(jsonEntry.Open(), utf8))
            w.Write(JsonSerializer.Serialize(notes, Options));

        // 2) Каждая заметка — отдельный текстовый файл в папке своей категории
        int i = 1;
        foreach (var n in notes.OrderBy(n => n.Modified))
        {
            var entry = zip.CreateEntry($"{n.Category}/{i:D3}_{SafeName(n.Title)}.txt");
            using var w = new StreamWriter(entry.Open(), utf8);
            w.WriteLine(n.Title);
            w.WriteLine($"Категория: {n.Category}");
            w.WriteLine($"Изменена: {n.Modified:dd.MM.yyyy HH:mm}");
            w.WriteLine();
            w.Write(n.Content);
            i++;
        }
    }

    /// <summary>Делает из заголовка безопасное имя файла (убирает запрещённые символы, обрезает длину).</summary>
    private static string SafeName(string title)
    {
        var bad = Path.GetInvalidFileNameChars();
        string name = new string(title.Select(c => bad.Contains(c) ? '_' : c).ToArray()).Trim();
        if (name.Length > 40) name = name[..40];
        return name.Length == 0 ? "заметка" : name;
    }
}
