namespace NotesApp;

/// <summary>
/// Модель данных: одна заметка.
/// Свойства с get/set нужны, чтобы System.Text.Json мог их сериализовать.
/// </summary>
public class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();      // уникальный идентификатор
    public string Title { get; set; } = "";             // заголовок
    public string Content { get; set; } = "";           // текст заметки
    public string Category { get; set; } = "Личное";    // Учеба / Личное / Работа
    public DateTime Modified { get; set; } = DateTime.Now; // дата последнего изменения
    public bool IsPinned { get; set; }                  // закреплена ли заметка (показывается сверху)

    // Что показывать, если объект выводится как строка
    public override string ToString() => Title;
}
