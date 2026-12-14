namespace NotesApp;

internal static class Program
{
    // Точка входа: сначала окно входа, затем главная форма.
    // Цикл нужен для кнопки «Выйти»: после выхода снова показывается окно входа.
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize(); // включает визуальные стили, DPI и т.д.

        while (true)
        {
            using var login = new LoginForm();
            if (login.ShowDialog() != DialogResult.OK) break;   // окно входа закрыли — выходим

            var main = new MainForm(login.UserName);
            Application.Run(main);
            if (!main.LoggedOut) break;                         // закрыли окно крестиком — выходим
        }
    }
}
