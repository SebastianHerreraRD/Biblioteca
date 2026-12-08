using System.Globalization;
using System.Text.Json;

namespace SgpbApp;

public record Book(int Id, string Title, string Author, int Year, int Copies, int Available);
public record Member(int Id, string Name, string Code);
public record Loan(int Id, int MemberId, int BookId, DateOnly LoanDate, DateOnly DueDate, DateOnly? ReturnDate)
{
    public bool IsActive => ReturnDate is null;
}

public class Data
{
    public List<Book> Books { get; set; } = [];
    public List<Member> Members { get; set; } = [];
    public List<Loan> Loans { get; set; } = [];
}

// Guarda todo (libros, socios y préstamos) en un archivo JSON.
public class Store(string path)
{
    public const int LoanDays = 7;
    public const int MaxActiveLoans = 3;

    public Data Load() =>
        File.Exists(path) ? JsonSerializer.Deserialize<Data>(File.ReadAllText(path)) ?? new Data() : new Data();

    public void Save(Data data) => File.WriteAllText(path, JsonSerializer.Serialize(data));

    public static int NextId(IEnumerable<int> ids) => ids.Any() ? ids.Max() + 1 : 1;
}

public static class Validator
{
    public static string? Book(string title, string author, string yearText, string copiesText,
        out string cleanTitle, out string cleanAuthor, out int year, out int copies)
    {
        cleanTitle = title.Trim(); cleanAuthor = author.Trim(); year = 0; copies = 0;
        var currentYear = DateTime.Today.Year;

        if (cleanTitle.Length == 0) return "El título es obligatorio.";
        if (cleanTitle.Length is < 3 or > 100) return "El título debe tener entre 3 y 100 caracteres.";
        if (cleanAuthor.Length == 0) return "El autor es obligatorio.";
        if (cleanAuthor.Length is < 3 or > 60) return "El autor debe tener entre 3 y 60 caracteres.";
        if (!int.TryParse(yearText, NumberStyles.None, CultureInfo.InvariantCulture, out year))
            return "El año debe ser un número entero.";
        if (year < 1500 || year > currentYear) return $"El año debe estar entre 1500 y {currentYear}.";
        if (!int.TryParse(copiesText, NumberStyles.None, CultureInfo.InvariantCulture, out copies))
            return "Las copias deben ser un número entero.";
        if (copies is < 1 or > 50) return "Las copias deben estar entre 1 y 50.";
        return null;
    }

    public static string? Member(string name, string code, IEnumerable<Member> members, out string cleanName, out string cleanCode)
    {
        cleanName = name.Trim(); cleanCode = code.Trim();
        if (cleanName.Length == 0) return "El nombre es obligatorio.";
        if (cleanName.Length is < 3 or > 60) return "El nombre debe tener entre 3 y 60 caracteres.";
        if (cleanCode.Length == 0) return "El código es obligatorio.";
        var digits = cleanCode;
        if (digits.Length != 6 || !digits.All(c => c is >= '0' and <= '9'))
            return "El código debe tener exactamente 6 dígitos.";
        if (members.Any(m => m.Code == digits)) return "Ya existe un socio con ese código.";
        return null;
    }
}
