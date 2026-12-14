using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NotesApp;

/// <summary>
/// Регистрация и вход. Пользователи лежат в users.json рядом с .exe.
/// Пароль превращается в хэш алгоритмом PBKDF2 (SHA-256, 100 000 итераций) со случайной солью.
/// </summary>
public static class AuthService
{
    private static readonly string UsersPath = Path.Combine(AppContext.BaseDirectory, "users.json");
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private const int Iterations = 100_000;

    private static List<User> LoadUsers()
    {
        try
        {
            if (!File.Exists(UsersPath)) return new List<User>();
            return JsonSerializer.Deserialize<List<User>>(File.ReadAllText(UsersPath), Options) ?? new List<User>();
        }
        catch (Exception)
        {
            return new List<User>();
        }
    }

    private static void SaveUsers(List<User> users) =>
        File.WriteAllText(UsersPath, JsonSerializer.Serialize(users, Options));

    // Хэш = PBKDF2(пароль, соль). Одинаковые пароли у разных людей дают разные хэши благодаря соли.
    private static byte[] Hash(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);

    /// <summary>Регистрирует пользователя. Возвращает текст ошибки или null, если всё хорошо.</summary>
    public static string? Register(string username, string password)
    {
        username = username.Trim();
        if (!Regex.IsMatch(username, @"^[\p{L}\p{N}_]{3,20}$"))
            return "Логин: 3–20 символов (буквы, цифры, _)";
        if (password.Length < 4)
            return "Пароль должен быть не короче 4 символов";

        var users = LoadUsers();
        if (users.Any(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
            return "Такой пользователь уже существует";

        byte[] salt = RandomNumberGenerator.GetBytes(16);   // случайная соль
        users.Add(new User
        {
            Username = username,
            Salt = Convert.ToBase64String(salt),
            PasswordHash = Convert.ToBase64String(Hash(password, salt))
        });
        SaveUsers(users);

        // Первому пользователю достаются заметки из старой версии (notes.json), чтобы они не пропали
        if (users.Count == 1) StorageService.MigrateLegacyTo(username);
        return null;
    }

    /// <summary>Проверяет логин и пароль. Возвращает имя пользователя или null, если вход не удался.</summary>
    public static string? Login(string username, string password)
    {
        var user = LoadUsers().FirstOrDefault(u =>
            u.Username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase));
        if (user == null) return null;

        byte[] salt = Convert.FromBase64String(user.Salt);
        byte[] expected = Convert.FromBase64String(user.PasswordHash);
        // FixedTimeEquals сравнивает за одинаковое время (защита от атак по времени ответа)
        return CryptographicOperations.FixedTimeEquals(Hash(password, salt), expected) ? user.Username : null;
    }
}
