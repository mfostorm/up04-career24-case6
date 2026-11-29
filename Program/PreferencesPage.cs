using System.Text.Json;

namespace Career24;

internal sealed class WindowPreferences
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Career24-UP04-Office", "window.json");

    public bool RememberSize { get; set; } = true;
    public int Width { get; set; }
    public int Height { get; set; }

    public static WindowPreferences Load()
    {
        try { return JsonSerializer.Deserialize<WindowPreferences>(File.ReadAllText(FilePath)) ?? new(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
    }
}

internal sealed class PreferencesPage : UserControl
{
    private readonly ToolTip tips = new();

    public PreferencesPage(Database database, Session session, WindowPreferences preferences, string roleTitle)
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(13);
        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 6) };
        Controls.Add(tabs);

        var profile = AddSection(tabs, "Профиль");
        profile.Controls.AddRange([Ui.Label("ФИО: " + session.FullName), Ui.Label("Логин: " + session.Login),
            Ui.Label("Роль: " + roleTitle)]);

        var settings = AddSection(tabs, "Настройки");
        var remember = new CheckBox { Text = "Запоминать размер окна", AutoSize = true, Checked = preferences.RememberSize };
        var settingsStatus = Ui.Label("");
        remember.CheckedChanged += (_, _) =>
        {
            preferences.RememberSize = remember.Checked;
            try
            {
                preferences.Save();
                Ui.Status(settingsStatus, "Настройка сохранена.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Ui.Status(settingsStatus, "Не удалось записать настройку. Проверьте доступ к профилю Windows.", true);
            }
        };
        settings.Controls.AddRange([remember, settingsStatus]);
        tips.SetToolTip(remember, "При следующем входе восстановить размер главного окна.");

        var feedback = AddSection(tabs, "Обратная связь");
        var message = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical,
            Width = 470, Height = 95, MaxLength = 500, AccessibleName = "Сообщение администратору" };
        var status = Ui.Label("");
        var send = Ui.Button("Отправить", () => Ui.Run(status, () =>
        {
            database.SubmitFeedback(session, message.Text);
            message.Clear();
            Ui.Status(status, "Сообщение записано в журнал действий.");
        }), true);
        send.Enabled = false;
        message.TextChanged += (_, _) => send.Enabled = !string.IsNullOrWhiteSpace(message.Text);
        feedback.Controls.AddRange([Ui.Label("Сообщение администратору (до 500 символов)"), message, send, status]);
        tips.SetToolTip(message, "Опишите вопрос или предложение. Сообщение видно администратору в журнале.");
    }

    private static FlowLayoutPanel AddSection(TabControl tabs, string name)
    {
        var page = new TabPage(name) { BackColor = Color.White };
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, AutoScroll = true, Padding = new Padding(12) };
        page.Controls.Add(panel);
        tabs.TabPages.Add(page);
        return panel;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) tips.Dispose();
        base.Dispose(disposing);
    }
}
