namespace Career24;

internal sealed class AdminJournal : UserControl
{
    private static readonly DateTime November = new(2026, 11, 1);
    private readonly Database database;
    private readonly Session session;
    private readonly EntityLayout layout = new();
    private readonly MonthCalendar calendar = new() { MaxSelectionCount = 31, AccessibleName = "Период журнала" };
    private readonly CheckBox byDate = new() { Text = "Фильтр по датам", Checked = true, AutoSize = true };
    private readonly Label total = Card();
    private readonly Label active = Card();
    private readonly Label pending = Card();
    private readonly Label today = Card();
    private readonly Label events = Card();
    private readonly ToolTip tips = new();
    private bool settingMonth;

    public AdminJournal(Database database, Session session)
    {
        this.database = database;
        this.session = session;
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        Padding = new Padding(12, 10, 12, 12);

        var cards = Ui.Bar();
        cards.Controls.AddRange([total, active, pending, today, events]);
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var period = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(5, 9, 0, 0) };
        period.Controls.AddRange([byDate, calendar,
            Ui.Button("Весь выбранный месяц", () => ShowMonth(calendar.SelectionStart)),
            Ui.Button("Ноябрь 2026", () => ShowMonth(November))]);
        body.Controls.Add(period, 0, 0);
        body.Controls.Add(layout, 1, 0);
        Controls.Add(body);
        Controls.Add(cards);

        SelectMonth(November);
        calendar.DateChanged += (_, _) => { if (!settingMonth) Reload(); };
        byDate.CheckedChanged += (_, _) => { calendar.Enabled = byDate.Checked; Reload(); };
        layout.Search.AccessibleName = "Поиск в журнале";
        layout.Search.PlaceholderText = "Логин или действие";
        layout.Toolbar.Controls.AddRange([layout.Search, Ui.Button("Обновить", Reload, true)]);
        layout.BindEnter(Reload);
        layout.Grid.ShowCellToolTips = true;
        layout.Grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        layout.Grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells;
        tips.SetToolTip(calendar, "Выберите день или протяните указатель по датам. Максимум 31 день.");
        tips.SetToolTip(byDate, "Снимите флажок, чтобы показать события за всё время.");
        tips.SetToolTip(layout.Search, "Введите логин, действие или текст комментария и нажмите Enter.");
    }

    private void SelectMonth(DateTime date)
    {
        var first = new DateTime(date.Year, date.Month, 1);
        calendar.SetSelectionRange(first, first.AddMonths(1).AddDays(-1));
    }

    private void ShowMonth(DateTime date)
    {
        settingMonth = true;
        try { SelectMonth(date); }
        finally { settingMonth = false; }
        if (byDate.Checked) Reload();
        else byDate.Checked = true;
    }

    private static Label Card()
    {
        var card = Ui.Label("");
        card.BackColor = Ui.Background;
        card.Padding = new Padding(9, 5, 9, 5);
        return card;
    }

    public void Reload() => Ui.Run(layout.Status, () =>
    {
        AdminStatistics statistics = database.Statistics(session);
        total.Text = $"Всего пользователей  {statistics.Total}";
        active.Text = $"Активны  {statistics.Active}";
        pending.Text = $"Ожидают  {statistics.Pending}";
        today.Text = $"Регистраций сегодня  {statistics.RegisteredToday}";
        events.Text = $"Событий сегодня  {statistics.EventsToday}";
        DateTime? start = byDate.Checked ? calendar.SelectionStart : null;
        DateTime? end = byDate.Checked ? calendar.SelectionEnd : null;
        var rows = database.AuditLog(session, start, end, layout.Search.Text);
        Ui.Bind(layout.Grid, rows);
        layout.Grid.Columns["Дата и время"]!.FillWeight = 130;
        layout.Grid.Columns["№ записи"]!.FillWeight = 57;
        layout.Grid.Columns["Комментарий"]!.FillWeight = 135;
        string range = start.HasValue ? $"{start:dd.MM.yyyy} - {end:dd.MM.yyyy}" : "за всё время";
        Ui.Status(layout.Status, $"Событий {range}: {rows.Rows.Count}");
    });

    protected override void Dispose(bool disposing)
    {
        if (disposing) tips.Dispose();
        base.Dispose(disposing);
    }
}
