using System.Drawing.Drawing2D;

namespace NotesApp;

/// <summary>
/// Главная форма. Весь интерфейс создаётся кодом (без дизайнера),
/// поэтому весь проект состоит из нескольких простых файлов.
/// </summary>
public class MainForm : Form
{
    // ---------- 1. ПАЛИТРА (Dark Flat UI) ----------
    static readonly Color BgMain    = ColorTranslator.FromHtml("#1E1E2E"); // фон окна
    static readonly Color BgPanel   = ColorTranslator.FromHtml("#252536"); // левая панель
    static readonly Color BgInput   = ColorTranslator.FromHtml("#2D2D42"); // поля ввода, карточки
    static readonly Color TextMain  = ColorTranslator.FromHtml("#E6E6F0"); // основной текст
    static readonly Color TextMuted = ColorTranslator.FromHtml("#9A9AB0"); // второстепенный текст
    static readonly Color Accent    = ColorTranslator.FromHtml("#6C5CE7"); // акцент
    static readonly Color AccentHot = ColorTranslator.FromHtml("#8274F0"); // акцент при наведении
    static readonly Color Danger    = ColorTranslator.FromHtml("#E5534B"); // кнопка «Удалить»
    static readonly Color DangerHot = ColorTranslator.FromHtml("#F0716A");
    static readonly Color Neutral   = ColorTranslator.FromHtml("#3A3A52"); // нейтральные кнопки
    static readonly Color NeutralHot= ColorTranslator.FromHtml("#4A4A66");

    static readonly string[] Categories = { "Учеба", "Личное", "Работа" };
    private readonly string AppTitle;       // заголовок окна: «Записная книжка — логин»
    public bool LoggedOut { get; private set; } // true, если пользователь нажал «Выйти»

    // ---------- 2. ДАННЫЕ И ЭЛЕМЕНТЫ ----------
    private List<Note> _notes;              // все заметки в памяти
    private Note? _current;                 // заметка, открытая в редакторе (null = новая)
    private bool _loading;                  // флаг: идёт перестройка списка — не реагировать на выбор
    private bool _filling;                  // флаг: редактор заполняется программно — это не «правка пользователя»
    private bool _dirty;                    // IsDirty: в редакторе есть несохранённые изменения

    private TextBox _searchBox = null!;     // поиск
    private ComboBox _filterBox = null!;    // фильтр по категории
    private ListBox _list = null!;          // список заметок
    private TextBox _titleBox = null!;      // заголовок
    private ComboBox _categoryBox = null!;  // категория редактируемой заметки
    private RichTextBox _editor = null!;    // текст заметки
    private Label _counterLabel = null!;    // счётчик слов и символов
    private Button _pinBtn = null!;         // кнопка «Закрепить / Открепить»
    private Button _selectBtn = null!;      // «Выбрать» / «Отмена»
    private Button _delBtn = null!;         // «Удалить»: одна заметка или все отмеченные (в режиме выбора)
    private bool _selectMode;               // включён ли режим выбора нескольких заметок
    private readonly HashSet<Guid> _checked = new();  // Id отмеченных заметок

    public MainForm(string username)
    {
        StorageService.SetUser(username);   // дальше все Load/Save работают с файлом этого пользователя
        AppTitle = $"Записная книжка — {username}";
        Text = AppTitle;
        Size = new Size(1000, 650);
        MinimumSize = new Size(980, 500);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = BgMain;
        ForeColor = TextMain;
        Font = new Font("Segoe UI", 10f);

        BuildUi();                          // строим интерфейс
        _notes = StorageService.Load();     // загружаем заметки из notes.json
        RefreshList();                      // показываем в списке
    }

    // =====================================================================
    //  ПОСТРОЕНИЕ ИНТЕРФЕЙСА
    // =====================================================================
    private void BuildUi()
    {
        // Fill-область добавляется первой, левая панель (Left) — после неё
        var right = BuildRightArea();
        var left = BuildLeftPanel();
        Controls.Add(right);
        Controls.Add(left);
    }

    /// <summary>Левая панель: поиск, фильтр, список заметок.</summary>
    private Panel BuildLeftPanel()
    {
        var left = new Panel
        {
            Dock = DockStyle.Left,          // прижата к левому краю
            Width = 300,
            BackColor = BgPanel,
            Padding = new Padding(15)
        };

        // TableLayoutPanel раскладывает элементы в столбик: строка поиска, строка фильтра, остальное — список
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Поле поиска. Событие TextChanged срабатывает при каждом символе => поиск в реальном времени
        _searchBox = new TextBox
        {
            BorderStyle = BorderStyle.None, Dock = DockStyle.Fill,
            BackColor = BgInput, ForeColor = TextMain,
            PlaceholderText = "🔍  Поиск (Ctrl+F)..."
        };
        _searchBox.TextChanged += (s, e) => RefreshList();
        table.Controls.Add(WrapInput(_searchBox), 0, 0);

        // Фильтр по категориям: "Все" + Учеба/Личное/Работа
        _filterBox = CreateCombo(new[] { "Все" }.Concat(Categories).ToArray());
        _filterBox.SelectedIndexChanged += (s, e) => RefreshList();
        table.Controls.Add(WrapInput(_filterBox), 0, 1);

        // Список заметок. OwnerDrawFixed — мы сами рисуем каждый элемент (см. List_DrawItem)
        _list = new ListBox
        {
            Dock = DockStyle.Fill, BorderStyle = BorderStyle.None,
            BackColor = BgPanel, ForeColor = TextMain,
            DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 62
        };
        _list.DrawItem += List_DrawItem;
        _list.SelectedIndexChanged += List_SelectedIndexChanged;
        _list.MouseDown += List_MouseDown;   // в режиме выбора клик ставит/снимает галочку
        table.Controls.Add(_list, 0, 2);

        // Нижний блок левой панели: сетка 2×2. Кнопки растягиваются (Dock = Fill) на ширину
        // своей ячейки, поэтому всегда одинакового размера и не уезжают за край панели.
        table.RowCount = 4;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 108));
        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(0, 8, 0, 0) };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        _selectBtn = CreateButton("☑ Выбрать", Neutral, NeutralHot, 100);
        var btnZip = CreateButton("📦 В ZIP", Neutral, NeutralHot, 100);
        var btnLogout = CreateButton("🚪 Выйти", Neutral, NeutralHot, 100);

        _selectBtn.Click += BtnSelect_Click;
        btnZip.Click += BtnExport_Click;
        btnLogout.Click += BtnLogout_Click;

        // Растягиваем кнопку на всю ячейку и задаём отступы между кнопками
        static void Fit(Button b, bool leftColumn)
        {
            b.Dock = DockStyle.Fill;
            b.Margin = leftColumn ? new Padding(0, 0, 5, 6) : new Padding(5, 0, 0, 6);
        }
        Fit(_selectBtn, true); Fit(btnZip, false); Fit(btnLogout, true);
        btnLogout.Margin = new Padding(0, 0, 0, 6);   // «Выйти» занимает всю нижнюю строку
        bottom.Controls.Add(_selectBtn, 0, 0);
        bottom.Controls.Add(btnZip, 1, 0);
        bottom.Controls.Add(btnLogout, 0, 1);
        bottom.SetColumnSpan(btnLogout, 2);
        table.Controls.Add(bottom, 0, 3);

        left.Controls.Add(table);
        return left;
    }

    /// <summary>Правая область: заголовок, категория, текст, счётчик, кнопки.</summary>
    private Panel BuildRightArea()
    {
        var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(25, 20, 25, 20) };

        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));   // заголовок
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));   // категория
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // текст
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));   // счётчик
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));   // кнопки

        _titleBox = new TextBox
        {
            BorderStyle = BorderStyle.None, Dock = DockStyle.Fill,
            BackColor = BgInput, ForeColor = TextMain,
            Font = new Font("Segoe UI Semibold", 14f), PlaceholderText = "Заголовок заметки"
        };
        table.Controls.Add(WrapInput(_titleBox), 0, 0);

        _categoryBox = CreateCombo(Categories);
        _categoryBox.SelectedIndex = 1; // «Личное» по умолчанию
        table.Controls.Add(WrapInput(_categoryBox), 0, 1);

        _editor = new RichTextBox
        {
            BorderStyle = BorderStyle.None, Dock = DockStyle.Fill,
            BackColor = BgInput, ForeColor = TextMain, Font = new Font("Segoe UI", 11f)
        };
        table.Controls.Add(WrapInput(_editor, 14), 0, 2);

        // Счётчик слов и символов
        _counterLabel = new Label
        {
            Dock = DockStyle.Fill, ForeColor = TextMuted,
            TextAlign = ContentAlignment.MiddleLeft, Text = "Слов: 0  •  Символов: 0"
        };
        table.Controls.Add(_counterLabel, 0, 3);

        // Ряд кнопок: слева направо
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 10, 0, 0) };
        var btnNew  = CreateButton("＋ Новая", Neutral, NeutralHot, 120);
        var btnSave = CreateButton("💾 Сохранить", Accent, AccentHot, 140);
        _pinBtn     = CreateButton("📌 Закрепить", Neutral, NeutralHot, 140);
        _delBtn     = CreateButton("🗑 Удалить", Danger, DangerHot, 150);
        btnNew.Click  += BtnNew_Click;
        btnSave.Click += BtnSave_Click;
        _pinBtn.Click += BtnPin_Click;
        _delBtn.Click += BtnDelete_Click;
        buttons.Controls.AddRange(new Control[] { btnNew, btnSave, _pinBtn, _delBtn });
        table.Controls.Add(buttons, 0, 4);

        // Отслеживание правок (IsDirty). Подключаем в конце, когда все элементы уже созданы
        _titleBox.TextChanged += (s, e) => OnUserEdit();
        _editor.TextChanged += (s, e) => { OnUserEdit(); UpdateCounter(); };
        _categoryBox.SelectedIndexChanged += (s, e) => OnUserEdit();

        right.Controls.Add(table);
        return right;
    }

    // =====================================================================
    //  СТИЛИЗАЦИЯ: вспомогательные методы
    // =====================================================================

    /// <summary>Плоская кнопка без рамки, с цветом при наведении и скруглёнными углами.</summary>
    private Button CreateButton(string text, Color normal, Color hover, int width)
    {
        var b = new Button
        {
            Text = text, Width = width, Height = 42,
            FlatStyle = FlatStyle.Flat,                 // плоский стиль
            BackColor = normal, ForeColor = Color.White,
            Cursor = Cursors.Hand, Margin = new Padding(0, 0, 12, 0),
            Font = new Font("Segoe UI Semibold", 10f)
        };
        b.FlatAppearance.BorderSize = 0;                // убираем рамку
        b.FlatAppearance.MouseOverBackColor = hover;    // цвет при наведении
        b.FlatAppearance.MouseDownBackColor = hover;    // цвет при нажатии
        ApplyRoundedCorners(b, 10);
        return b;
    }

    /// <summary>Выпадающий список в тёмном стиле.</summary>
    private ComboBox CreateCombo(string[] items)
    {
        var c = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat,
            BackColor = BgInput, ForeColor = TextMain, Dock = DockStyle.Fill
        };
        c.Items.AddRange(items);
        c.SelectedIndex = 0;
        return c;
    }

    /// <summary>
    /// Кладёт поле ввода в панель-«карточку» со скруглёнными углами и внутренними отступами.
    /// Так поля выглядят как современные поля ввода без стандартной рамки.
    /// </summary>
    private Panel WrapInput(Control inner, int pad = 10)
    {
        var host = new Panel
        {
            Dock = DockStyle.Fill, BackColor = BgInput,
            Padding = new Padding(pad + 2, pad, pad + 2, pad), Margin = new Padding(0, 0, 0, 10)
        };
        inner.Dock = DockStyle.Fill;
        host.Controls.Add(inner);
        ApplyRoundedCorners(host, 10);
        return host;
    }

    /// <summary>Скругляет углы любого контрола: обрезаем его область (Region) по скруглённому прямоугольнику.</summary>
    internal static void ApplyRoundedCorners(Control c, int radius)
    {
        void Apply()
        {
            if (c.Width <= 0 || c.Height <= 0) return;
            using var path = RoundedRect(new Rectangle(0, 0, c.Width, c.Height), radius);
            c.Region = new Region(path);
        }
        c.Resize += (s, e) => Apply(); // пересчитываем при изменении размера
        Apply();
    }

    /// <summary>Строит путь (контур) скруглённого прямоугольника из четырёх дуг.</summary>
    private static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        int d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // =====================================================================
    //  ОТРИСОВКА ЭЛЕМЕНТА СПИСКА
    // =====================================================================
    private void List_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var note = (Note)_list.Items[e.Index];
        // В режиме выбора подсвечиваются отмеченные заметки, в обычном — выбранная в списке
        bool selected = _selectMode ? _checked.Contains(note.Id) : (e.State & DrawItemState.Selected) != 0;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var bgBrush = new SolidBrush(BgPanel))
            e.Graphics.FillRectangle(bgBrush, e.Bounds);               // фон панели

        // Карточка заметки: акцентная, если выбрана, иначе цвет поля
        var card = Rectangle.Inflate(e.Bounds, -2, -3);
        using (var path = RoundedRect(card, 8))
        using (var cardBrush = new SolidBrush(selected ? Accent : BgInput))
            e.Graphics.FillPath(cardBrush, path);

        // Заголовок (с многоточием, если длинный; у закреплённых — значок 📌) и вторая строка (категория + дата)
        // В режиме выбора слева рисуем «чекбокс», а текст сдвигаем вправо
        int dx = 0;
        if (_selectMode)
        {
            dx = 30;
            var box = new Rectangle(card.X + 10, card.Y + (card.Height - 18) / 2, 18, 18);
            using var boxPath = RoundedRect(box, 4);
            using var boxBrush = new SolidBrush(selected ? Color.White : BgPanel);
            e.Graphics.FillPath(boxBrush, boxPath);
            if (selected)   // галочка
            {
                using var pen = new Pen(Accent, 2.2f);
                e.Graphics.DrawLines(pen, new[]
                {
                    new Point(box.X + 4, box.Y + 9), new Point(box.X + 8, box.Y + 13), new Point(box.X + 14, box.Y + 5)
                });
            }
        }
        var titleRect = new Rectangle(card.X + 12 + dx, card.Y + 8, card.Width - 24 - dx, 22);
        var infoRect  = new Rectangle(card.X + 12 + dx, card.Y + 32, card.Width - 24 - dx, 20);
        string title = string.IsNullOrWhiteSpace(note.Title) ? "(без названия)" : note.Title;
        if (note.IsPinned) title = "📌 " + title;
        using (var bold = new Font("Segoe UI Semibold", 10.5f))
            TextRenderer.DrawText(e.Graphics, title, bold, titleRect, Color.White,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        using (var small = new Font("Segoe UI", 8.5f))
            TextRenderer.DrawText(e.Graphics, $"{note.Category}  •  {note.Modified:dd.MM.yyyy HH:mm}",
                small, infoRect, selected ? Color.White : TextMuted, TextFormatFlags.EndEllipsis);
    }

    // =====================================================================
    //  ЛОГИКА: список, поиск, фильтр
    // =====================================================================

    /// <summary>
    /// Перестраивает список с учётом поиска и фильтра категории.
    /// Закреплённые заметки идут первыми, внутри групп — новые сверху.
    /// </summary>
    private void RefreshList()
    {
        string query = _searchBox.Text.Trim();
        string category = _filterBox.SelectedItem?.ToString() ?? "Все";

        var result = _notes
            .Where(n => category == "Все" || n.Category == category)           // фильтр категории
            .Where(n => query.Length == 0
                     || n.Title.Contains(query, StringComparison.OrdinalIgnoreCase)    // поиск по заголовку
                     || n.Content.Contains(query, StringComparison.OrdinalIgnoreCase)) // и по тексту
            .OrderByDescending(n => n.IsPinned)                                // сначала закреплённые
            .ThenByDescending(n => n.Modified)                                 // потом новые сверху
            .ToList();

        _loading = true; // чтобы смена выделения не перезагружала редактор
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var n in result) _list.Items.Add(n);
        _list.EndUpdate();
        if (_current != null && _list.Items.Contains(_current))
            _list.SelectedItem = _current;  // оставляем выделенной текущую заметку
        _loading = false;
    }

    /// <summary>Выбор заметки в списке. Если в редакторе были правки — сначала автосохраняем их.</summary>
    private void List_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_loading || _selectMode) return;   // в режиме выбора заметки не открываются
        if (_list.SelectedItem is not Note note || note == _current) return;

        if (_dirty) SaveCurrent(auto: true);   // автосохранение предыдущей заметки
        ShowNote(note);
        BeginInvoke(new Action(RefreshList));  // обновим порядок в списке (после завершения события)
    }

    /// <summary>Показывает заметку в редакторе (флаг _filling — это не правка пользователя).</summary>
    private void ShowNote(Note note)
    {
        _filling = true;
        _current = note;
        _titleBox.Text = note.Title;
        _editor.Text = note.Content;
        _categoryBox.SelectedItem = note.Category;
        _filling = false;

        SetDirty(false);
        UpdateCounter();
        UpdatePinButton();
    }

    // =====================================================================
    //  ЛОГИКА: IsDirty, счётчик, кнопка закрепления
    // =====================================================================

    /// <summary>Пользователь изменил заголовок, текст или категорию — отмечаем «есть несохранённое».</summary>
    private void OnUserEdit()
    {
        if (!_filling) SetDirty(true);
    }

    /// <summary>Меняет флаг и показывает звёздочку в заголовке окна, если есть несохранённые правки.</summary>
    private void SetDirty(bool value)
    {
        _dirty = value;
        Text = value ? AppTitle + " *" : AppTitle;
    }

    /// <summary>Считает слова и символы в тексте заметки.</summary>
    private void UpdateCounter()
    {
        string text = _editor.Text;
        int words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        _counterLabel.Text = $"Слов: {words}  •  Символов: {text.Length}";
    }

    private void UpdatePinButton()
    {
        _pinBtn.Text = _current?.IsPinned == true ? "📌 Открепить" : "📌 Закрепить";
    }

    // =====================================================================
    //  ЛОГИКА: CRUD (создание, сохранение, удаление, закрепление)
    // =====================================================================

    /// <summary>
    /// Сохраняет открытую заметку. auto = true — тихое автосохранение (пустой заголовок
    /// заменяется первой строкой текста); auto = false — нажатие кнопки, пустой заголовок запрещён.
    /// </summary>
    private bool SaveCurrent(bool auto)
    {
        string title = _titleBox.Text.Trim();
        string content = _editor.Text;

        if (title.Length == 0)
        {
            if (!auto)
            {
                MessageBox.Show("Введите заголовок заметки.", AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            string trimmed = content.Trim();
            if (trimmed.Length == 0 && _current == null) return true;   // нечего сохранять
            title = trimmed.Length == 0 ? "(без названия)"
                  : trimmed.Split('\n')[0].Trim()[..Math.Min(40, trimmed.Split('\n')[0].Trim().Length)];
        }

        if (_current == null)               // новая заметка
        {
            _current = new Note();
            _notes.Add(_current);
        }
        _current.Title = title;
        _current.Content = content;
        _current.Category = _categoryBox.SelectedItem?.ToString() ?? "Личное";
        _current.Modified = DateTime.Now;

        StorageService.Save(_notes);        // записываем в notes.json (с резервной копией)
        SetDirty(false);
        return true;
    }

    /// <summary>Очищает редактор, не считая это правкой пользователя.</summary>
    private void ClearEditor()
    {
        _filling = true;
        _current = null;
        _titleBox.Clear();
        _editor.Clear();
        _categoryBox.SelectedIndex = 1;
        _filling = false;

        _loading = true;
        _list.ClearSelected();
        _loading = false;

        SetDirty(false);
        UpdateCounter();
        UpdatePinButton();
    }

    /// <summary>«Новая заметка» — сначала автосохраняем текущую, потом очищаем редактор.</summary>
    private void BtnNew_Click(object? sender, EventArgs e)
    {
        if (_dirty) SaveCurrent(auto: true);
        ClearEditor();
        RefreshList();
        _titleBox.Focus();
    }

    /// <summary>«Сохранить» (или Ctrl+S).</summary>
    private void BtnSave_Click(object? sender, EventArgs e)
    {
        if (SaveCurrent(auto: false))
        {
            RefreshList();
            UpdatePinButton();
        }
    }

    /// <summary>«Закрепить / Открепить» — переключает IsPinned у открытой заметки.</summary>
    private void BtnPin_Click(object? sender, EventArgs e)
    {
        if (_current == null)
        {
            MessageBox.Show("Сначала сохраните заметку, потом её можно закрепить.", AppTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        _current.IsPinned = !_current.IsPinned;
        StorageService.Save(_notes);
        UpdatePinButton();
        RefreshList();
    }

    /// <summary>«Удалить» — удаляем открытую заметку после подтверждения.</summary>
    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_selectMode)            // в режиме выбора эта же кнопка удаляет все отмеченные
        {
            DeleteChecked();
            return;
        }

        if (_current == null)
        {
            MessageBox.Show("Выберите заметку для удаления.", AppTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var answer = MessageBox.Show($"Удалить заметку «{_current.Title}»?", "Подтверждение",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        _notes.Remove(_current);
        StorageService.Save(_notes);
        ClearEditor();   // без автосохранения: заметка уже удалена
        RefreshList();
    }

    // =====================================================================
    //  РЕЖИМ ВЫБОРА И МАССОВОЕ УДАЛЕНИЕ
    // =====================================================================

    /// <summary>«Выбрать» / «Отмена» — включает и выключает режим выбора.</summary>
    private void BtnSelect_Click(object? sender, EventArgs e) => SetSelectMode(!_selectMode);

    private void SetSelectMode(bool on)
    {
        _selectMode = on;
        _checked.Clear();
        UpdateSelectUi();
        RefreshList();                // перестраиваем список (заодно сбрасывается случайное выделение)
    }

    /// <summary>Обновляет подписи кнопок режима выбора.</summary>
    private void UpdateSelectUi()
    {
        _selectBtn.Text = _selectMode ? "✖ Отмена" : "☑ Выбрать";
        // Одна и та же кнопка «Удалить» показывает счётчик, пока включён режим выбора
        _delBtn.Text = _selectMode ? $"🗑 Удалить ({_checked.Count})" : "🗑 Удалить";
    }

    /// <summary>В режиме выбора клик по заметке ставит или снимает галочку.</summary>
    private void List_MouseDown(object? sender, MouseEventArgs e)
    {
        if (!_selectMode) return;
        int index = _list.IndexFromPoint(e.Location);        // какая заметка под курсором
        if (index < 0 || index >= _list.Items.Count) return;

        var note = (Note)_list.Items[index];
        if (!_checked.Add(note.Id)) _checked.Remove(note.Id); // Add вернёт false, если уже была отмечена
        UpdateSelectUi();
        _list.Invalidate();                                   // перерисовать список
    }

    /// <summary>«Удалить (N)» — удаляет все отмеченные заметки сразу после подтверждения.</summary>
    private void DeleteChecked()
    {
        if (_checked.Count == 0)
        {
            MessageBox.Show("Отметьте заметки, которые нужно удалить.", AppTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var answer = MessageBox.Show($"Удалить выбранные заметки ({_checked.Count})?", "Подтверждение",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;

        bool currentRemoved = _current != null && _checked.Contains(_current.Id);
        _notes.RemoveAll(n => _checked.Contains(n.Id));   // удаляем сразу все отмеченные
        StorageService.Save(_notes);
        if (currentRemoved) ClearEditor();                // если открытая заметка удалена — чистим редактор
        SetSelectMode(false);                             // выходим из режима выбора
    }

    // =====================================================================
    //  ЭКСПОРТ В ZIP И ВЫХОД ИЗ АККАУНТА
    // =====================================================================

    /// <summary>«В ZIP» — выбираем, куда сохранить архив, и упаковываем все заметки.</summary>
    private void BtnExport_Click(object? sender, EventArgs e)
    {
        if (_dirty) SaveCurrent(auto: true);   // чтобы в архив попали последние правки
        if (_notes.Count == 0)
        {
            MessageBox.Show("Пока нет заметок для экспорта.", AppTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "ZIP-архив (*.zip)|*.zip",
            FileName = $"notes_{StorageService.CurrentUser}_{DateTime.Now:yyyyMMdd_HHmm}.zip"
        };
        if (dialog.ShowDialog() != DialogResult.OK) return;

        try
        {
            StorageService.ExportZip(_notes, dialog.FileName);
            MessageBox.Show($"Готово! Заметок в архиве: {_notes.Count}", AppTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось создать архив:\n" + ex.Message, AppTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>«Выйти» — закрываем форму; Program.cs увидит LoggedOut и снова покажет окно входа.</summary>
    private void BtnLogout_Click(object? sender, EventArgs e)
    {
        LoggedOut = true;
        Close();   // OnFormClosing автоматически сохранит несохранённые правки
    }

    // =====================================================================
    //  ГОРЯЧИЕ КЛАВИШИ И ЗАКРЫТИЕ ОКНА
    // =====================================================================

    /// <summary>Перехватывает сочетания клавиш для всего окна.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.S: BtnSave_Click(null, EventArgs.Empty); return true;
            case Keys.Control | Keys.N: BtnNew_Click(null, EventArgs.Empty); return true;
            case Keys.Control | Keys.F: _searchBox.Focus(); _searchBox.SelectAll(); return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>При закрытии окна не теряем несохранённый текст.</summary>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_dirty) SaveCurrent(auto: true);
        base.OnFormClosing(e);
    }
}
