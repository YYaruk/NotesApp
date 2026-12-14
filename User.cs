namespace NotesApp;

/// <summary>
/// Модель пользователя. Пароль в открытом виде НЕ хранится:
/// только случайная «соль» и хэш пароля (оба в Base64).
/// </summary>
public class User
{
    public string Username { get; set; } = "";
    public string Salt { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}
