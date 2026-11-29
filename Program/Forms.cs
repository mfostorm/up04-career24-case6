using System.Data;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Net.Mail;
using MySql.Data.MySqlClient;

namespace Career24;

internal static class Ui
{
    public static readonly Color Navy = Color.FromArgb(28, 50, 76);
    public static readonly Color Accent = Color.FromArgb(34, 90, 145);
    public static readonly Color Background = Color.FromArgb(244, 247, 251);
    public static readonly Font DefaultFont = new("Segoe UI", 10);
    public static readonly Font TitleFont = new("Segoe UI", 17, FontStyle.Bold);

    public static Button Button(string text, Action action, bool primary = false)
    {
        var button = new ReadableButton { Text = text, AutoSize = true, MinimumSize = new Size(90, 34),
            Padding = new Padding(8, 0, 8, 0), Margin = new Padding(0, 0, 8, 4), FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = primary ? Accent : Color.FromArgb(48, 96, 145), ForeColor = Color.White };
        button.FlatAppearance.BorderColor = button.BackColor;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(29, 77, 122);
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(23, 60, 97);
        button.Click += (_, _) => action();
        return button;
    }

    public static Label Label(string value) => new() { Text = value, AutoSize = true, ForeColor = Navy,
        Margin = new Padding(0, 6, 8, 6) };

    public static FlowLayoutPanel Bar() => new() { AutoSize = true, Dock = DockStyle.Top, WrapContents = true,
        Padding = new Padding(0, 2, 0, 6) };

    public static TextBox Text(string accessible, string hint = "", int max = 120) =>
        new() { AccessibleName = accessible, PlaceholderText = hint, MaxLength = max, MinimumSize = new Size(100, 0),
            Margin = new Padding(0, 4, 10, 4) };

    public static TextBox Password(string accessible, string hint) =>
        new() { AccessibleName = accessible, PlaceholderText = hint, MaxLength = 120, PasswordChar = '*', Dock = DockStyle.Fill };

    public static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle, RowHeadersVisible = false, RowTemplate = { Height = 29 },
        AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(244, 248, 252) },
        DefaultCellStyle = new DataGridViewCellStyle { SelectionBackColor = Color.FromArgb(213, 230, 247),
            SelectionForeColor = Navy, NullValue = "—" }
    };

    public static void Bind(DataGridView grid, DataTable table)
    {
        grid.DataSource = table;
        if (grid.Columns.Contains("id"))
            grid.Columns["id"]!.Visible = false;
        foreach (DataGridViewColumn col in grid.Columns)
            if (col.ValueType == typeof(DateTime))
                col.DefaultCellStyle.Format = col.HeaderText == "Дата и время" ? "dd.MM.yyyy HH:mm" : "dd.MM.yyyy";
    }

    public static uint SelectedId(DataGridView grid) =>
        grid.CurrentRow?.DataBoundItem is DataRowView view ? Convert.ToUInt32(view.Row["id"]) :
        throw new InvalidOperationException("Сначала выберите строку.");

    public static void Status(Label target, string text, bool error = false)
    {
        target.ForeColor = error ? Color.FromArgb(148, 39, 39) : Navy;
        target.Text = text;
    }

    public static void Run(Label status, Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is InvalidOperationException or MySqlException)
        {
            ShowDatabaseError(status, ex);
        }
    }

    public static void ShowDatabaseError(Label status, Exception error)
    {
        string message = error is MySqlException sql ? sql.Number switch
        {
            1062 => "Обнаружена повторяющаяся запись. Проверьте введённые значения.",
            1451 => "Нельзя удалить запись, пока на неё ссылаются другие записи.",
            1452 => "Связанная запись недоступна. Обновите список и повторите действие.",
            3819 => "Запись не прошла проверку целостности. Проверьте значения.",
            _ => $"Ошибка MySQL ({sql.Number}). Проверьте подключение и повторите действие."
        } : error.Message;
        Status(status, message, true);
    }

}

internal sealed class ReadableButton : Button
{
    protected override void OnPaint(PaintEventArgs e)
    {
        if (Enabled)
        {
            base.OnPaint(e);
            return;
        }

        e.Graphics.Clear(Color.FromArgb(80, 104, 132));
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

internal sealed class PasswordEye : Button
{
    private readonly TextBox password;
    private readonly ToolTip hint = new();

    public PasswordEye(TextBox password)
    {
        this.password = password;
        Size = new Size(42, 32);
        Margin = new Padding(6, 0, 0, 0);
        FlatStyle = FlatStyle.Flat;
        UseVisualStyleBackColor = false;
        BackColor = Ui.Accent;
        ForeColor = Color.White;
        FlatAppearance.BorderColor = Ui.Accent;
        FlatAppearance.MouseOverBackColor = Color.FromArgb(29, 77, 122);
        SetVisible(false);
    }

    public void HidePassword() => SetVisible(false);

    private void SetVisible(bool visible)
    {
        password.PasswordChar = visible ? '\0' : '*';
        AccessibleName = visible ? "Скрыть пароль" : "Показать пароль";
        hint.SetToolTip(this, AccessibleName);
        Invalidate();
    }

    protected override void OnClick(EventArgs e)
    {
        int start = password.SelectionStart;
        int length = password.SelectionLength;
        SetVisible(password.PasswordChar != '\0');
        password.Select(start, length);
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        base.OnPaint(pevent);
        var g = pevent.Graphics;
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(ClientSize.Width / 2f, ClientSize.Height / 2f);
        g.ScaleTransform(DeviceDpi / 96f, DeviceDpi / 96f);
        using var pen = new Pen(ForeColor, 1.6f);
        using var eye = new GraphicsPath();
        eye.AddBezier(-9, 0, -4, -7, 4, -7, 9, 0);
        eye.AddBezier(9, 0, 4, 7, -4, 7, -9, 0);
        g.DrawPath(pen, eye);
        g.DrawEllipse(pen, -2.5f, -2.5f, 5, 5);
        if (password.PasswordChar == '\0')
            g.DrawLine(pen, -8, 7, 8, -7);
        g.Restore(state);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) hint.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class LoginForm : Form
{
    public event Action<Session>? SignedIn;

    public LoginForm(Database database)
    {
        Text = "Кадровое агентство «Карьера» — Вход";
        Font = Ui.DefaultFont;
        BackColor = Ui.Background;
        ClientSize = new Size(555, 350);
        MinimumSize = new Size(525, 372);
        StartPosition = FormStartPosition.CenterScreen;

        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true,
            Padding = new Padding(35, 22, 35, 18) };
        var title = Ui.Label("Кадровое агентство «Карьера»");
        title.Font = Ui.TitleFont;
        var login = Ui.Text("Логин", "Логин", 32);
        login.Dock = DockStyle.Fill;
        var password = Ui.Password("Пароль", "Пароль");
        password.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        var eye = new PasswordEye(password);
        var passwordRow = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Dock = DockStyle.Fill,
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty };
        passwordRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        passwordRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        passwordRow.Controls.Add(password, 0, 0);
        passwordRow.Controls.Add(eye, 1, 0);
        var status = Ui.Label("");
        status.MaximumSize = new Size(457, 0);
        var buttons = Ui.Bar();
        var signIn = Ui.Button("Войти", () => Ui.Run(status, () =>
        {
            var session = database.SignIn(login.Text, password.Text);
            password.Clear();
            eye.HidePassword();
            SignedIn?.Invoke(session);
        }), true);
        buttons.Controls.Add(signIn);
        buttons.Controls.Add(Ui.Button("Регистрация", () =>
        {
            using var form = new RegistrationForm(database);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                login.Text = form.NewLogin;
                password.Clear();
                eye.HidePassword();
                Ui.Status(status, "Запись создана. После активации администратором можно войти.");
            }
        }));
        content.Controls.Add(title);
        content.Controls.Add(Ui.Label("Вход для сотрудников агентства"));
        content.Controls.Add(Ui.Label("Логин"));
        content.Controls.Add(login);
        content.Controls.Add(Ui.Label("Пароль"));
        content.Controls.Add(passwordRow);
        content.Controls.Add(buttons);
        content.Controls.Add(status);
        Controls.Add(content);
        AcceptButton = signIn;
        ActiveControl = login;
    }
}

internal sealed class RegistrationForm : Form
{
    public string NewLogin { get; private set; } = "";

    public RegistrationForm(Database database)
    {
        Text = "Карьера — Регистрация сотрудника";
        StartPosition = FormStartPosition.CenterParent;
        Font = Ui.DefaultFont;
        BackColor = Ui.Background;
        ClientSize = new Size(545, 401);
        MinimumSize = new Size(535, 420);

        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 1,
            Padding = new Padding(27, 14, 27, 14) };
        var fullName = Ui.Text("Фамилия, имя и отчество", "Фамилия, имя и отчество", 100);
        var login = Ui.Text("Логин", "Например, recruiter1", 32);
        var password = Ui.Password("Пароль", "Не менее 10 символов");
        var confirmation = Ui.Password("Повтор пароля", "Введите пароль ещё раз");
        fullName.Dock = login.Dock = DockStyle.Fill;
        var status = Ui.Label("");
        status.MaximumSize = new Size(455, 0);
        foreach (var (label, control) in new (string, Control)[]{
            ("ФИО", fullName), ("Логин", login), ("Пароль", password), ("Повтор пароля", confirmation)})
        {
            panel.Controls.Add(Ui.Label(label));
            panel.Controls.Add(control);
        }
        var bar = Ui.Bar();
        var submit = Ui.Button("Зарегистрироваться", () => Ui.Run(status, () =>
        {
            database.Register(fullName.Text, login.Text, password.Text, confirmation.Text);
            NewLogin = Security.NormalizeLogin(login.Text);
            DialogResult = DialogResult.OK;
        }), true);
        var cancel = Ui.Button("Отмена", () => DialogResult = DialogResult.Cancel);
        bar.Controls.AddRange([submit, cancel]);
        panel.Controls.Add(bar);
        panel.Controls.Add(status);
        Controls.Add(panel);
        AcceptButton = submit;
        CancelButton = cancel;
    }
}

internal sealed class RecordForm : Form
{
    private readonly Dictionary<string, Control> inputs = [];
    private readonly Entity entity;
    private readonly DataRow? row;
    private readonly Label status = Ui.Label("");
    private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
    private readonly ToolTip tips = new();

    public IReadOnlyDictionary<string, object?> Values { get; private set; } = new Dictionary<string, object?>();

    public RecordForm(Database database, Session session, Entity entity, DataRow? row)
    {
        this.entity = entity;
        this.row = row;
        Text = $"{entity.Caption} — {(row is null ? "Добавление" : "Изменение")}";
        Font = Ui.DefaultFont;
        BackColor = Ui.Background;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(655, Math.Min(520, 161 + entity.Fields.Length * 42));
        MinimumSize = new Size(630, 325);
        errors.ContainerControl = this;

        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true,
            Padding = new Padding(22, 19, 22, 12) };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 205));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var field in entity.Fields)
        {
            var value = row?[field.Key];
            var control = MakeInput(database, session, field, value is DBNull ? null : value);
            control.Dock = DockStyle.Top;
            control.AccessibleName = field.Label;
            if (control is not TextBox)
                control.Margin = new Padding(0, 4, 22, 4);
            errors.SetIconPadding(control, 3);
            tips.SetToolTip(control, field.Kind switch
            {
                FieldKind.Reference => "Выберите запись из справочника MySQL.",
                FieldKind.Date => "Дата выбирается из календаря. Время задаётся в соседнем поле.",
                _ when control is MaskedTextBox => "Введите 10–15 цифр. Можно вставить номер с пробелами и знаком +.",
                _ => field.Optional ? "Необязательное поле." : "Заполните поле «" + field.Label + "»."
            });
            inputs.Add(field.Key, control);
            panel.Controls.Add(Ui.Label(field.Label));
            panel.Controls.Add(control);
        }
        var bar = Ui.Bar();
        var save = Ui.Button("Сохранить", () =>
        {
            if (!ValidateFields(null, true)) return;
            DialogResult = DialogResult.OK;
        }, true);
        var cancel = Ui.Button("Отмена", () => DialogResult = DialogResult.Cancel);
        bar.Controls.AddRange([save, cancel]);
        panel.Controls.Add(bar, 0, entity.Fields.Length);
        panel.SetColumnSpan(bar, 2);
        status.MaximumSize = new Size(580, 0);
        panel.Controls.Add(status, 0, entity.Fields.Length + 1);
        panel.SetColumnSpan(status, 2);
        Controls.Add(panel);
        AcceptButton = save;
        CancelButton = cancel;
        foreach (var input in inputs.Values)
        {
            void Update(object? _, EventArgs __) => save.Enabled = ValidateFields(input, false);
            input.Leave += Update;
            switch (input)
            {
                case ComboBox combo: combo.SelectedIndexChanged += Update; break;
                case CheckBox check: check.CheckedChanged += Update; break;
                case MeetingDateInput meeting: meeting.ValueChanged += Update; break;
                case TextBoxBase text: text.TextChanged += Update; break;
            }
        }
        save.Enabled = ValidateFields(null, false);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            errors.Dispose();
            tips.Dispose();
        }
        base.Dispose(disposing);
    }

    private static Control MakeInput(Database db, Session session, Field field, object? value)
    {
        switch (field.Kind)
        {
            case FieldKind.Number:
            case FieldKind.Money:
                return new NumericUpDown { Maximum = field.Maximum,
                    DecimalPlaces = field.Kind == FieldKind.Money ? 2 : 0, ThousandsSeparator = true,
                    Value = value is null ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture) };
            case FieldKind.Check:
                return new CheckBox { Text = "Да", AutoSize = true,
                    Checked = value is not null && Convert.ToBoolean(value), Margin = new Padding(4, 4, 0, 3) };
            case FieldKind.Date:
                return new MeetingDateInput(value is DateTime time ? time : DateTime.Today.AddDays(1).AddHours(10));
            case FieldKind.Reference:
            case FieldKind.Choice:
                var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DropDownWidth = 480 };
                if (field.Kind == FieldKind.Reference)
                {
                    var choices = db.Lookup(session, field.Lookup!);
                    combo.Items.AddRange(choices.Cast<object>().ToArray());
                    if (value is not null)
                        combo.SelectedItem = choices.Find(c => c.Id == Convert.ToUInt32(value));
                }
                else
                {
                    combo.Items.AddRange(field.Choices!);
                    combo.SelectedItem = value?.ToString() ?? field.Choices![0];
                }
                return combo;
            default:
                if (field.Key is "phone" or "contact_phone")
                    return new PhoneInput(value?.ToString());
                var input = Ui.Text(field.Label, max: field.Maximum);
                input.Text = value?.ToString() ?? "";
                if (field.Maximum > 200) { input.Multiline = true; input.Height = 62; input.ScrollBars = ScrollBars.Vertical; }
                return input;
        }
    }

    private bool ValidateFields(Control? changed, bool showAll)
    {
        var values = new Dictionary<string, object?>();
        var problems = new Dictionary<Control, string>();
        foreach (var field in entity.Fields)
        {
            var control = inputs[field.Key];
            object? value = control switch
            {
                TextBox t => string.IsNullOrWhiteSpace(t.Text) ? null : t.Text.Trim(),
                MaskedTextBox phone => phone.Text.Length == 0 ? null : phone.Text,
                ComboBox c when c.SelectedItem is Choice choice => choice.Id,
                ComboBox c => c.SelectedItem,
                NumericUpDown n => n.Value,
                MeetingDateInput date => date.Value,
                CheckBox c => c.Checked,
                _ => null
            };
            if (value is null && !field.Optional)
                problems[control] = $"Заполните поле «{field.Label}».";
            if (control is MaskedTextBox masked && value is string phoneNumber)
            {
                if (!masked.MaskCompleted)
                    problems[control] = "В телефоне должно быть от 10 до 15 цифр.";
                else if (phoneNumber.Length == 11 && phoneNumber[0] == '8')
                    value = "7" + phoneNumber[1..];
            }
            if (field.Key == "email" && value is string email)
            {
                if (!MailAddress.TryCreate(email, out var address) || address.Address != email || !email.Contains('.'))
                    problems[control] = "Проверьте адрес электронной почты.";
                value = email.ToLowerInvariant();
            }
            values[field.Key] = value;
        }

        if (entity == Entities.Candidates)
        {
            if (values["phone"] is null && values["email"] is null)
                problems[inputs["phone"]] = "Укажите телефон или электронную почту.";
            if (row is null && !(bool)values["consent"]!)
                problems[inputs["consent"]] = "Отметьте полученное согласие.";
        }

        if (entity == Entities.Interviews)
        {
            if (row is null || !Equals(values["status"], "Отменено"))
            {
                const string confirmation = "Для сохранения нужны подтверждения обеих сторон.";
                if (!(bool)values["candidate_confirmed"]!) problems[inputs["candidate_confirmed"]] = confirmation;
                if (!(bool)values["employer_confirmed"]!) problems[inputs["employer_confirmed"]] = confirmation;
            }
            var scheduled = (DateTime)values["scheduled_at"]!;
            var original = row?["scheduled_at"] as DateTime?;
            if (scheduled < DateTime.Now && (original is null || original.Value.Ticks / TimeSpan.TicksPerMinute != scheduled.Ticks / TimeSpan.TicksPerMinute))
                problems[inputs["scheduled_at"]] = "Выберите дату и время в будущем.";
        }

        foreach (var input in inputs.Values)
        {
            string? problem = problems.GetValueOrDefault(input);
            if (showAll || changed == input || problem is null || errors.GetError(input).Length > 0)
                errors.SetError(input, problem ?? "");
        }
        if (changed is not null || showAll)
        {
            string? message = changed is not null ? problems.GetValueOrDefault(changed) : null;
            if (message is null && entity == Entities.Interviews && changed is CheckBox)
                message = problems.GetValueOrDefault(inputs["candidate_confirmed"]) ??
                    problems.GetValueOrDefault(inputs["employer_confirmed"]);
            Ui.Status(status, message ?? "", message is not null);
        }

        Values = values;
        return problems.Count == 0;
    }
}

internal sealed class MeetingDateInput : FlowLayoutPanel
{
    private readonly DateTimePicker date = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy",
        Width = 128, AccessibleName = "Дата собеседования" };
    private readonly DateTimePicker time = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm",
        ShowUpDown = true, Width = 80, AccessibleName = "Время собеседования" };

    public event EventHandler? ValueChanged;
    public DateTime Value => date.Value.Date.AddHours(time.Value.Hour).AddMinutes(time.Value.Minute);

    public MeetingDateInput(DateTime value)
    {
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        WrapContents = false;
        date.Value = time.Value = value;
        Controls.AddRange([date, time]);
        date.ValueChanged += (_, _) => ValueChanged?.Invoke(this, EventArgs.Empty);
        time.ValueChanged += (_, _) => ValueChanged?.Invoke(this, EventArgs.Empty);
    }
}

internal sealed class PhoneInput : MaskedTextBox
{
    public PhoneInput(string? value) : base("000000000099999")
    {
        TextMaskFormat = MaskFormat.ExcludePromptAndLiterals;
        ResetOnSpace = false;
        SkipLiterals = false;
        Text = string.Concat((value ?? "").Where(char.IsAsciiDigit));
    }

    protected override void WndProc(ref Message message)
    {
        const int paste = 0x0302;
        if (message.Msg != paste)
        {
            base.WndProc(ref message);
            return;
        }

        string clipboard;
        try { clipboard = Clipboard.GetText().Trim(); }
        catch (System.Runtime.InteropServices.ExternalException) { return; }
        string digits = string.Concat(clipboard.Where(char.IsAsciiDigit));
        if (digits.Length is < 10 or > 15 || !clipboard.All(c => char.IsAsciiDigit(c) || "+ ()-".Contains(c)))
            return;
        Text = digits;
        SelectionStart = digits.Length;
    }
}
