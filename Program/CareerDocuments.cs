using System.Data;
using System.Globalization;
using CareerOffice;

namespace Career24;

internal static class CareerDocuments
{
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    public static bool CanExport(Entity entity) => entity == Entities.Vacancies || entity == Entities.Interviews;

    public static string FileName(Entity entity, uint id) => entity == Entities.Vacancies
        ? $"Карточка вакансии VAC-{id:D6}"
        : $"Карточка собеседования INT-{id:D6}";

    public static void Export(Database database, Session session, Entity entity, uint id, string filename)
    {
        if (!CanExport(entity))
            throw new InvalidOperationException("Документы формируются для вакансий и собеседований.");

        var row = database.Read(session, entity, id);
        (string Label, string Value)[] fields = entity == Entities.Vacancies
            ? VacancyFields(database, session, row)
            : InterviewFields(database, session, row);
        using var document = new RichTextBox { Font = Ui.DefaultFont, DetectUrls = false };
        using var headline = new Font(Ui.DefaultFont.FontFamily, 17, FontStyle.Bold);
        using var agency = new Font(Ui.DefaultFont.FontFamily, 11);
        using var labelFont = new Font(Ui.DefaultFont, FontStyle.Bold);
        Append(document, "Кадровое агентство «Карьера»\r\n", agency, Color.DimGray);
        Append(document, FileName(entity, id) + "\r\n\r\n", headline, Ui.Navy);
        foreach (var (label, value) in fields)
        {
            Append(document, label + " — ", labelFont, Ui.Navy);
            Append(document, value + "\r\n\r\n", Ui.DefaultFont, Color.Black);
        }
        WordDocuments.Export(document, filename);
    }

    private static (string, string)[] VacancyFields(Database database, Session session, DataRow row)
    {
        var employer = database.Read(session, Entities.Employers, Convert.ToUInt32(row["employer_id"]));
        return [
            ("Должность", Value(row, "title")),
            ("Работодатель", Value(employer, "name")),
            ("Город работы", Value(row, "city")),
            ("Опыт от, лет", Value(row, "min_experience")),
            ("Зарплата от, руб.", Convert.ToDecimal(row["salary_from"]).ToString("N2", Russian)),
            ("Требования", Value(row, "requirements")),
            ("Статус", Value(row, "status"))
        ];
    }

    private static (string, string)[] InterviewFields(Database database, Session session, DataRow row)
    {
        var selection = database.Read(session, Entities.Recruitments, Convert.ToUInt32(row["recruitment_id"]));
        var vacancy = database.Read(session, Entities.Vacancies, Convert.ToUInt32(selection["vacancy_id"]));
        var candidate = database.Read(session, Entities.Candidates, Convert.ToUInt32(selection["candidate_id"]));
        return [
            ("Вакансия", Value(vacancy, "title")),
            ("Соискатель", Value(candidate, "full_name")),
            ("Дата и время", Convert.ToDateTime(row["scheduled_at"]).ToString("dd.MM.yyyy HH:mm", Russian)),
            ("Подтверждение соискателя", YesNo(row, "candidate_confirmed")),
            ("Подтверждение работодателя", YesNo(row, "employer_confirmed")),
            ("Статус", Value(row, "status"))
        ];
    }

    private static string Value(DataRow row, string field) =>
        row.IsNull(field) ? "—" : Convert.ToString(row[field], Russian) ?? "—";

    private static string YesNo(DataRow row, string field) => Convert.ToBoolean(row[field]) ? "Да" : "Ожидается";

    private static void Append(RichTextBox editor, string value, Font font, Color color)
    {
        editor.Select(editor.TextLength, 0);
        editor.SelectionFont = font;
        editor.SelectionColor = color;
        editor.SelectedText = value;
    }
}
