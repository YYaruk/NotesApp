namespace NotesApp;

/// <summary>
/// Окно входа и регистрации в том же тёмном стиле, что и главная форма.
/// После успешного входа DialogResult = OK, а имя пользователя лежит в UserName.
/// </summary>
public class LoginForm : Form
{
    static readonly Color BgMain   = ColorTranslator.FromHtml("#1E1E2E");
    static readonly Color BgInput  = ColorTranslator.FromHtml("#2D2D42");
    static readonly Color TextMain = ColorTranslator.FromHtml("#E6E6F0");
    static readonly Color Accent   = ColorTranslator.FromHtml("#6C5CE7");
    static readonly Color AccentHot= ColorTranslator.FromHtml("#8274F0");
    static readonly Color Neutral  = ColorTranslator.FromHtml("#3A3A52");
    static readonly Color NeutralHot = ColorTranslator.FromHtml("#4A4A66");
    static readonly Color Danger   = ColorTranslator.FromHtml("#F0716A");

    private readonly TextBox _userBox;
    private readonly TextBox _passBox;
    private readonly Label _errorLabel;

    public string UserName { get; private set; } = "";

    public LoginForm()
    {
        Text = "Вход — Записная книжка";
        ClientSize = new Size(380, 430);
        FormBorderStyle = FormBorderStyle.FixedDialog;  // нельзя растягивать
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = BgMain;
        ForeColor = TextMain;
        Font = new Font("Segoe UI", 10f);

        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(40) };
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));  // заголовок
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));  // логин
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));  // пароль
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));  // ошибка
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));  // «Войти»
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));  // «Регистрация»

        table.Controls.Add(new Label
        {
            Text = "📒 Записная книжка", Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 16f), TextAlign = ContentAlignment.MiddleCenter
        }, 0, 0);

        _userBox = new TextBox { BorderStyle = BorderStyle.None, BackColor = BgInput, ForeColor = TextMain, PlaceholderText = "Логин" };
        table.Controls.Add(WrapInput(_userBox), 0, 1);

        // UseSystemPasswordChar — вместо символов пароля показываются точки
        _passBox = new TextBox { BorderStyle = BorderStyle.None, BackColor = BgInput, ForeColor = TextMain, PlaceholderText = "Пароль", UseSystemPasswordChar = true };
        table.Controls.Add(WrapInput(_passBox), 0, 2);

        _errorLabel = new Label { Dock = DockStyle.Fill, ForeColor = Danger, TextAlign = ContentAlignment.MiddleCenter };
        table.Controls.Add(_errorLabel, 0, 3);

        var btnLogin = CreateButton("Войти", Accent, AccentHot);
        var btnRegister = CreateButton("Регистрация", Neutral, NeutralHot);
        btnLogin.Click += BtnLogin_Click;
        btnRegister.Click += BtnRegister_Click;
        table.Controls.Add(btnLogin, 0, 4);
        table.Controls.Add(btnRegister, 0, 5);

        Controls.Add(table);
        AcceptButton = btnLogin;   // Enter = нажатие «Войти»
    }

    /// <summary>Вход: проверяем логин и пароль через AuthService.</summary>
    private void BtnLogin_Click(object? sender, EventArgs e)
    {
        string? name = AuthService.Login(_userBox.Text, _passBox.Text);
        if (name == null)
        {
            _errorLabel.Text = "Неверный логин или пароль";
            return;
        }
        UserName = name;
        DialogResult = DialogResult.OK;   // закрывает окно
    }

    /// <summary>Регистрация: создаём пользователя и сразу входим под ним.</summary>
    private void BtnRegister_Click(object? sender, EventArgs e)
    {
        string? error = AuthService.Register(_userBox.Text, _passBox.Text);
        if (error != null)
        {
            _errorLabel.Text = error;
            return;
        }
        UserName = AuthService.Login(_userBox.Text, _passBox.Text) ?? _userBox.Text.Trim();
        DialogResult = DialogResult.OK;
    }

    // ---------- Стилизация (те же приёмы, что и в MainForm) ----------
    private static Button CreateButton(string text, Color normal, Color hover)
    {
        var b = new Button
        {
            Text = text, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10),
            FlatStyle = FlatStyle.Flat, BackColor = normal, ForeColor = Color.White,
            Cursor = Cursors.Hand, Font = new Font("Segoe UI Semibold", 10f)
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = hover;
        b.FlatAppearance.MouseDownBackColor = hover;
        MainForm.ApplyRoundedCorners(b, 10);
        return b;
    }

    private static Panel WrapInput(Control inner)
    {
        var host = new Panel { Dock = DockStyle.Fill, BackColor = BgInput, Padding = new Padding(12, 10, 12, 10), Margin = new Padding(0, 0, 0, 10) };
        inner.Dock = DockStyle.Fill;
        host.Controls.Add(inner);
        MainForm.ApplyRoundedCorners(host, 10);
        return host;
    }
}
