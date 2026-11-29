using System.Data;
using CareerOffice;

namespace Career24;

internal sealed class MainForm : Form
{
    private readonly Database database;
    private readonly Session session;
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill, Padding = new Point(17, 7), AccessibleName = "Разделы" };
    private readonly Dictionary<TabPage, Action> refreshers = [];
    private readonly EntityPage? recruitments;
    private readonly TabPage? recruitmentTab;
    private readonly WindowPreferences preferences = WindowPreferences.Load();
    private readonly System.Windows.Forms.Timer clock = new() { Interval = 1000 };

    public MainForm(Database database, Session session, Action signOut)
    {
        this.database = database;
        this.session = session;
        Text = "Кадровое агентство «Карьера» — " + RoleTitle;
        StartPosition = FormStartPosition.CenterScreen;
        Font = Ui.DefaultFont;
        BackColor = Ui.Background;
        ClientSize = new Size(1120, 674);
        MinimumSize = new Size(890, 545);
        if (preferences.RememberSize && preferences.Width > 0 && preferences.Height > 0)
        {
            var screen = Screen.PrimaryScreen!.WorkingArea;
            Size = new Size(Math.Min(preferences.Width, screen.Width), Math.Min(preferences.Height, screen.Height));
        }
        KeyPreview = true;
        KeyDown += (_, args) =>
        {
            if (args.KeyCode != Keys.F1) return;
            args.SuppressKeyPress = true;
            ShowHelp();
        };

        var header = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 75, Padding = new Padding(15, 7, 10, 6),
            BackColor = Color.White, WrapContents = false };
        var title = Ui.Label("Кадровое агентство «Карьера»");
        title.Font = Ui.TitleFont;
        title.Margin = new Padding(0, 9, 22, 4);
        var person = Ui.Label(session.FullName + "  |  " + RoleTitle);
        person.Margin = new Padding(0, 16, 22, 4);
        var outButton = Ui.Button("Выйти", signOut);
        outButton.Margin = new Padding(5, 9, 4, 4);
        var help = Ui.Button("?", ShowHelp);
        help.Name = "helpButton";
        help.AccessibleName = "Справка";
        help.MinimumSize = new Size(38, 34);
        help.Margin = new Padding(5, 9, 4, 4);
        header.Controls.AddRange([title, person, outButton, help]);
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(13, 7, 13, 13) };
        body.Controls.Add(tabs);
        var status = new StatusStrip { SizingGrip = false };
        var time = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleRight };
        status.Items.Add(new ToolStripStatusLabel($"{RoleTitle}  ·  {session.Login}"));
        status.Items.Add(time);
        void UpdateClock() => time.Text = DateTime.Now.ToString("dd.MM.yyyy  HH:mm:ss");
        UpdateClock();
        clock.Tick += (_, _) => UpdateClock();
        clock.Start();
        Controls.Add(body);
        Controls.Add(status);
        Controls.Add(header);

        if (session.Role == Security.Administrator)
        {
            AddUsers();
            var journal = new AdminJournal(database, session);
            AddPage("Журнал действий", journal, journal.Reload);
        }
        else
        {
            foreach (Entity entity in Entities.Business)
            {
                var page = new EntityPage(database, session, entity);
                var tab = AddPage(entity.Caption, page, page.Reload);
                if (entity == Entities.Recruitments)
                {
                    recruitments = page;
                    recruitmentTab = tab;
                }
            }
            AddSelection();
        }
        AddPage("Настройки", new PreferencesPage(database, session, preferences, RoleTitle), () => { });
        tabs.SelectedIndexChanged += (_, _) => RefreshTab();
        Shown += (_, _) => RefreshTab();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (preferences.RememberSize)
        {
            var normalSize = WindowState == FormWindowState.Normal ? Size : RestoreBounds.Size;
            preferences.Width = normalSize.Width;
            preferences.Height = normalSize.Height;
            try { preferences.Save(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) clock.Dispose();
        base.Dispose(disposing);
    }

    private string RoleTitle => session.Role == Security.Administrator ? "Администратор" : "Менеджер";

    private void ShowHelp()
    {
        string[] lines = session.Role == Security.Administrator
            ? [
                "Откройте «Пользователи», чтобы найти зарегистрированную учётную запись.",
                "Выберите ожидающего подтверждения пользователя и нажмите «Активировать как менеджера».",
                "На вкладке «Журнал действий» выберите дату или период и проверьте статистику учётных записей.",
                "В разделе «Настройки» откройте профиль, задайте сохранение размера окна или отправьте сообщение."
            ]
            : [
                "1. Выберите раздел «Вакансии» или «Собеседования». Найдите запись по названию, номеру или имени.",
                "2. Выделите строку и нажмите «Документ…». Выберите Word (DOCX) или PDF и укажите папку.",
                "3. DOCX подходит для дальнейшего редактирования в Word. PDF сохраняет оформленную карточку для просмотра и печати.",
                "Для выгрузки нужен установленный Microsoft Word. Данные выбранной записи берутся из MySQL.",
                "При назначении собеседования выберите день из календаря, а часы и минуты задайте в отдельном поле."
            ];
        HelpWindow.Show(this, "Как работать в «Карьере»", lines);
    }

    private TabPage AddPage(string name, Control child, Action refresh)
    {
        var tab = new TabPage(name) { BackColor = Color.White };
        tab.Controls.Add(child);
        refreshers.Add(tab, refresh);
        tabs.TabPages.Add(tab);
        return tab;
    }

    private void RefreshTab()
    {
        if (tabs.SelectedTab is { } tab && refreshers.TryGetValue(tab, out var refresh)) refresh();
    }

    private void AddUsers()
    {
        var layout = new EntityLayout();
        void Reload()
        {
            Ui.Run(layout.Status, () =>
            {
                var rows = database.Users(session, layout.Search.Text);
                Ui.Bind(layout.Grid, rows);
                Ui.Status(layout.Status, $"Учётных записей в выборке: {rows.Rows.Count}");
            });
        }

        var activate = Ui.Button("Активировать как менеджера", () => Ui.Run(layout.Status, () =>
        {
            uint id = Ui.SelectedId(layout.Grid);
            var row = (DataRowView)layout.Grid.CurrentRow!.DataBoundItem!;
            var choice = MessageBox.Show(this, $"Активировать учётную запись «{row["Логин"]}» как менеджера?",
                "Подтверждение активации", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);
            if (choice != DialogResult.Yes) return;
            database.ActivateManager(session, id);
            Reload();
            Ui.Status(layout.Status, "Запись активирована. Пользователь может войти как менеджер.");
        }));
        activate.Enabled = false;
        layout.Grid.CurrentCellChanged += (_, _) =>
            activate.Enabled = layout.Grid.CurrentRow?.DataBoundItem is DataRowView row &&
                Equals(row["Статус"], "Ожидает активации");
        layout.Toolbar.Controls.AddRange([
            layout.Search,
            Ui.Button("Найти", Reload, true),
            Ui.Button("Все записи", () => { layout.Search.Clear(); Reload(); }),
            activate
        ]);
        layout.Search.TextChanged += (_, _) => Reload();
        layout.BindEnter(Reload);
        layout.Tips.SetToolTip(layout.Search, "Введите часть имени или логина сотрудника.");
        layout.Tips.SetToolTip(activate, "Доступно для учётной записи в ожидании активации.");
        AddPage("Пользователи", layout, Reload);
    }

    private void AddSelection()
    {
        var layout = new EntityLayout();
        var choices = new ComboBox { Width = 440, DropDownWidth = 520, DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = "Активная вакансия", Margin = new Padding(0, 6, 10, 0) };

        void Reload() => Ui.Run(layout.Status, () =>
        {
            var previous = (choices.SelectedItem as Choice)?.Id;
            var active = database.Lookup(session, "activeVacancies");
            choices.Items.Clear();
            choices.Items.AddRange(active.Cast<object>().ToArray());
            if (previous.HasValue)
                choices.SelectedItem = active.Find(c => c.Id == previous.Value);
            layout.Grid.DataSource = null;
            Ui.Status(layout.Status, "Выберите вакансию и нажмите «Найти соискателей».");
        });

        void Find() => Ui.Run(layout.Status, () =>
        {
            if (choices.SelectedItem is not Choice vacancy)
                throw new InvalidOperationException("Выберите активную вакансию.");
            var rows = database.SelectCandidates(session, vacancy.Id);
            Ui.Bind(layout.Grid, rows);
            Ui.Status(layout.Status, rows.Rows.Count == 0
                ? "Подходящих соискателей нет."
                : $"Найдено по должности, городу и опыту: {rows.Rows.Count}");
        });

        layout.Toolbar.Controls.AddRange([
            choices,
            Ui.Button("Найти соискателей", Find, true),
            Ui.Button("Выбрать для подбора", () => Ui.Run(layout.Status, () =>
            {
                if (choices.SelectedItem is not Choice vacancy)
                    throw new InvalidOperationException("Выберите активную вакансию.");
                uint candidate = Ui.SelectedId(layout.Grid);
                uint id = database.Save(session, Entities.Recruitments, null, new Dictionary<string, object?>
                {
                    ["vacancy_id"] = vacancy.Id, ["candidate_id"] = candidate, ["status"] = "На рассмотрении"
                });
                tabs.SelectedTab = recruitmentTab;
                recruitments!.Highlight(id, "Соискатель добавлен в подбор.");
            }))
        ]);
        choices.SelectedIndexChanged += (_, _) =>
        {
            layout.Grid.DataSource = null;
            Ui.Status(layout.Status, "Нажмите «Найти соискателей» для выбранной вакансии.");
        };
        AddPage("Отбор по вакансии", layout, Reload);
    }
}

internal sealed class EntityLayout : UserControl
{
    public DataGridView Grid { get; } = Ui.Grid();
    public TextBox Search { get; } = Ui.Text("Поиск", "Введите текст для поиска");
    public Label Status { get; } = Ui.Label("");
    public FlowLayoutPanel Toolbar { get; } = Ui.Bar();
    public ToolTip Tips { get; } = new();

    public EntityLayout()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(13, 12, 13, 10);
        BackColor = Color.White;
        Search.Width = 239;
        Search.Margin = new Padding(0, 7, 10, 0);
        Status.Dock = DockStyle.Bottom;
        Status.AutoSize = false;
        Status.Height = 32;
        Status.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(Grid);
        Controls.Add(Status);
        Controls.Add(Toolbar);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Tips.Dispose();
        base.Dispose(disposing);
    }

    public void BindEnter(Action action) => Search.KeyDown += (_, e) =>
    {
        if (e.KeyCode != Keys.Enter) return;
        e.SuppressKeyPress = true;
        action();
    };
}

internal sealed class EntityPage : UserControl
{
    private readonly Database database;
    private readonly Session session;
    private readonly Entity entity;
    private readonly EntityLayout layout = new();
    private readonly System.Windows.Forms.Timer searchDelay = new() { Interval = 220 };
    private readonly ProgressBar progress = new() { Dock = DockStyle.Bottom, Height = 5,
        Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 25, Visible = false, AccessibleName = "Загрузка записей" };
    private readonly List<Button> rowActions = [];
    private TrackBar? salary;
    private int loadVersion;
    private bool loading;

    public EntityPage(Database database, Session session, Entity entity)
    {
        this.database = database;
        this.session = session;
        this.entity = entity;
        Dock = DockStyle.Fill;
        Controls.Add(layout);

        var edit = Ui.Button("Изменить", () => Edit(true));
        var delete = Ui.Button("Удалить", Delete);
        rowActions.AddRange([edit, delete]);
        layout.Toolbar.Controls.AddRange([
            layout.Search,
            Ui.Button("Найти", Reload, true),
            Ui.Button("Все записи", () => { layout.Search.Clear(); if (salary is not null) salary.Value = 0; Reload(); }),
            Ui.Button("Добавить", () => Edit(false)),
            edit, delete
        ]);
        if (CareerDocuments.CanExport(entity))
        {
            var export = Ui.Button("Документ…", ExportDocument);
            rowActions.Add(export);
            layout.Toolbar.Controls.Add(export);
        }

        if (entity == Entities.Vacancies)
        {
            salary = new TrackBar { Minimum = 0, Maximum = 300, TickFrequency = 50, Width = 150, Height = 30,
                AutoSize = false, AccessibleName = "Минимальная зарплата, тысячи рублей" };
            var salaryLabel = Ui.Label("Зарплата: любая");
            var filter = Ui.Bar();
            filter.Controls.AddRange([salaryLabel, salary]);
            layout.Controls.Add(filter);
            salary.ValueChanged += (_, _) =>
            {
                salaryLabel.Text = salary.Value == 0 ? "Зарплата: любая" : $"Зарплата от {salary.Value:N0} тыс. ₽";
                ScheduleReload();
            };
            layout.Tips.SetToolTip(salary, "Минимальная зарплата в тысячах рублей. Ноль показывает все вакансии.");
        }

        layout.Controls.Add(progress);
        layout.Tips.SetToolTip(layout.Search, "Результаты обновляются по мере ввода.");
        layout.Tips.SetToolTip(delete, "Удаляет выбранную запись после подтверждения.");
        layout.Search.TextChanged += (_, _) => ScheduleReload();
        searchDelay.Tick += (_, _) => Reload();
        layout.BindEnter(Reload);
        layout.Grid.CurrentCellChanged += (_, _) => UpdateActions();
        layout.Grid.CellDoubleClick += (_, e) => { if (!loading && e.RowIndex >= 0) Edit(true); };
        UpdateActions();
    }

    private void ScheduleReload()
    {
        searchDelay.Stop();
        searchDelay.Start();
    }

    private void UpdateActions()
    {
        foreach (var button in rowActions)
            button.Enabled = !loading && layout.Grid.CurrentRow is not null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) searchDelay.Dispose();
        base.Dispose(disposing);
    }

    private void ExportDocument() => Ui.Run(layout.Status, () =>
    {
        uint id = Ui.SelectedId(layout.Grid);
        using var dialog = new SaveFileDialog
        {
            Title = "Сохранить карточку",
            Filter = "Документ Word|*.docx|Документ PDF|*.pdf",
            FileName = CareerDocuments.FileName(entity, id),
            AddExtension = true,
            OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;
        try
        {
            CareerDocuments.Export(database, session, entity, id, dialog.FileName);
            Ui.Status(layout.Status, "Документ сохранён: " + dialog.FileName);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw new InvalidOperationException("Документ не сохранён. " + error.Message, error);
        }
    });

    public void Reload()
    {
        _ = LoadRowsAsync();
    }

    private async Task LoadRowsAsync(uint? highlight = null, string? message = null)
    {
        searchDelay.Stop();
        int version = ++loadVersion;
        string search = layout.Search.Text;
        decimal? threshold = salary is { Value: > 0 } ? salary.Value * 1000m : null;
        loading = true;
        progress.Visible = true;
        layout.UseWaitCursor = true;
        UpdateActions();
        try
        {
            var rows = await Task.Run(() => database.List(session, entity, search, threshold));
            if (IsDisposed || version != loadVersion) return;
            Ui.Bind(layout.Grid, rows);
            if (highlight.HasValue)
            {
                foreach (DataGridViewRow row in layout.Grid.Rows)
                {
                    if (row.DataBoundItem is not DataRowView value || Convert.ToUInt32(value.Row["id"]) != highlight.Value)
                        continue;
                    layout.Grid.CurrentCell = row.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                    break;
                }
            }
            Ui.Status(layout.Status, message ?? $"Записей: {rows.Rows.Count}");
        }
        catch (Exception ex) when (ex is MySql.Data.MySqlClient.MySqlException or InvalidOperationException)
        {
            if (!IsDisposed && version == loadVersion)
                Ui.ShowDatabaseError(layout.Status, ex);
        }
        finally
        {
            if (!IsDisposed && version == loadVersion)
            {
                loading = false;
                progress.Visible = false;
                layout.UseWaitCursor = false;
                UpdateActions();
            }
        }
    }

    private void Edit(bool existing) => Ui.Run(layout.Status, () =>
    {
        uint? id = existing ? Ui.SelectedId(layout.Grid) : null;
        var row = id.HasValue ? database.Read(session, entity, id.Value) : null;
        using var edit = new RecordForm(database, session, entity, row);
        if (edit.ShowDialog(this) != DialogResult.OK) return;
        if (!id.HasValue && entity == Entities.Candidates)
        {
            var matches = database.FindContacts(session, edit.Values["phone"], edit.Values["email"]);
            if (matches.Count > 1)
                throw new InvalidOperationException("Телефон и почта относятся к разным карточкам. Уточните контакты.");
            if (matches.Count == 1)
            {
                if (MessageBox.Show(this, "Найдена карточка с таким контактом. Обновить её введёнными сведениями?",
                        "Проверка дубликатов", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                        MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                id = matches[0];
            }
        }
        uint savedId = database.Save(session, entity, id, edit.Values);
        string suffix = entity == Entities.Vacancies ? $" Номер VAC-{savedId:D6}." :
            entity == Entities.Interviews ? $" Номер INT-{savedId:D6}." : "";
        Highlight(savedId, "Запись сохранена." + suffix);
    });

    private void Delete() => Ui.Run(layout.Status, () =>
    {
        uint id = Ui.SelectedId(layout.Grid);
        string label = Convert.ToString(layout.Grid.CurrentRow!.Cells.Cast<DataGridViewCell>().First(c => c.Visible).Value) ?? $"№ {id}";
        if (MessageBox.Show(this, $"Удалить запись «{label}» из раздела «{entity.Caption}»?", "Подтверждение удаления",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;
        database.Delete(session, entity, id);
        _ = LoadRowsAsync(message: "Запись удалена.");
    });

    public void Highlight(uint id, string message)
    {
        layout.Search.Clear();
        if (salary is not null) salary.Value = 0;
        _ = LoadRowsAsync(id, message);
    }
}
