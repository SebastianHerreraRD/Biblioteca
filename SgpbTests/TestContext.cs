using System.Text.Json.Nodes;

namespace SgpbTests;

public record TestCase(string Id, string Story, string Type, string Name, Action<TestContext> Run);

// Datos y pasos disponibles para cada prueba.
public class TestContext(Browser browser, string screenshotFolder, string testId, string dataFile)
{
    private readonly List<string> _screenshots = [];

    public Browser Browser { get; } = browser;
    public IReadOnlyList<string> Screenshots => _screenshots;

    // Fecha del vencimiento esperada para un préstamo hecho hoy.
    public static string DueDate => DateTime.Today.AddDays(7).ToString("dd/MM/yyyy");

    // Toma una captura y la agrega al reporte.
    public void Capture(string step)
    {
        var file = $"{testId}_{_screenshots.Count + 1:00}_{step}.png";
        Browser.Screenshot(Path.Combine(screenshotFolder, file));
        _screenshots.Add(file);
    }

    public void Login(string user = "admin", string password = "Admin123!")
    {
        Browser.Open("/login");
        Browser.Type("username", user);
        Browser.Type("password", password);
        Browser.Click("btn-login");
    }

    // ---------- Libros ----------
    public void FillBook(string title, string author, string year, string copies)
    {
        Browser.Type("title", title);
        Browser.Type("author", author);
        Browser.Type("year", year);
        Browser.Type("copies", copies);
        Browser.Click("btn-save");
    }

    // Abre el formulario, lo llena y guarda, sin comprobar el resultado.
    public void TryBook(string title, string author = "Autor Prueba", string year = "2000", string copies = "1")
    {
        Browser.Open("/books/new");
        FillBook(title, author, year, copies);
    }

    public void CreateBook(string title, string author = "Autor Prueba", string year = "2000", string copies = "1")
    {
        TryBook(title, author, year, copies);
        Check.Equal("Libro registrado correctamente.", Browser.Text("success"));
    }

    public void Search(string text)
    {
        Browser.Type("search", text);
        Browser.Click("btn-search");
    }

    // ---------- Socios ----------
    public void TryMember(string name, string code)
    {
        Browser.Open("/members/new");
        Browser.Type("name", name);
        Browser.Type("code", code);
        Browser.Click("btn-save");
    }

    public void CreateMember(string name, string code)
    {
        TryMember(name, code);
        Check.Equal("Socio registrado correctamente.", Browser.Text("success"));
    }

    // ---------- Préstamos ----------
    public void TryLoan(string memberCode, string bookTitle)
    {
        Browser.Open("/loans/new");
        Browser.Select("member", $"({memberCode})");
        Browser.Select("book", bookTitle + " (");
        Browser.Click("btn-save");
    }

    public void CreateLoan(string memberCode, string bookTitle)
    {
        TryLoan(memberCode, bookTitle);
        Check.Equal("Préstamo registrado correctamente.", Browser.Text("success"));
    }

    // Retrocede las fechas de un préstamo para simular que ya venció.
    public void BackdateLoan(int loanId, int days)
    {
        var data = JsonNode.Parse(File.ReadAllText(dataFile))!;
        foreach (var loan in data["Loans"]!.AsArray().Where(l => l!["Id"]!.GetValue<int>() == loanId))
        {
            loan!["LoanDate"] = DateOnly.Parse(loan["LoanDate"]!.GetValue<string>()).AddDays(-days).ToString("yyyy-MM-dd");
            loan["DueDate"] = DateOnly.Parse(loan["DueDate"]!.GetValue<string>()).AddDays(-days).ToString("yyyy-MM-dd");
        }
        File.WriteAllText(dataFile, data.ToJsonString());
    }
}

public static class Check
{
    public static void True(bool condition, string message)
    {
        if (!condition) throw new Exception("Verificación fallida: " + message);
    }

    public static void Equal(string expected, string actual) =>
        True(expected == actual, $"se esperaba '{expected}' y se obtuvo '{actual}'.");
}
