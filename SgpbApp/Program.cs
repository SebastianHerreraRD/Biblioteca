using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using SgpbApp;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options => options.LoginPath = "/login");
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery();
builder.Services.AddSingleton(new Store(Environment.GetEnvironmentVariable("SGPB_FILE") ?? "biblioteca.json"));

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

// Campo oculto que protege los formularios contra peticiones falsificadas (CSRF).
string Token(HttpContext context, IAntiforgery antiforgery)
{
    var tokens = antiforgery.GetAndStoreTokens(context);
    return $"<input type=\"hidden\" name=\"{tokens.FormFieldName}\" value=\"{tokens.RequestToken}\">";
}
IResult Html(string content, int status = 200) => Results.Content(content, "text/html; charset=utf-8", statusCode: status);

app.MapGet("/", () => Results.Redirect("/books"));
app.MapGet("/login", (HttpContext c, IAntiforgery a) => Html(Views.Login(Token(c, a))));
app.MapPost("/login", async (HttpContext c, IAntiforgery a) =>
{
    if (!await a.IsRequestValidAsync(c)) return Results.BadRequest();
    var form = await c.Request.ReadFormAsync();
    var user = form["username"].ToString(); var pass = form["password"].ToString();
    string? error = null;
    if (user.Length == 0 || pass.Length == 0) error = "Usuario y contraseña son obligatorios.";
    else if (user.Length > 20 || pass.Length > 20) error = "Usuario y contraseña admiten máximo 20 caracteres.";
    // Credenciales de demostración para el proyecto; no usar así en un sistema real.
    else if (user != "admin" || pass != "Admin123!") error = "Usuario o contraseña incorrectos.";
    if (error is not null) return Html(Views.Login(Token(c, a), error));
    var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, user)], CookieAuthenticationDefaults.AuthenticationScheme);
    await c.SignInAsync(new ClaimsPrincipal(identity));
    return Results.Redirect("/books");
});

var secure = app.MapGroup("").RequireAuthorization();
secure.MapPost("/logout", async (HttpContext c, IAntiforgery a) =>
{
    if (!await a.IsRequestValidAsync(c)) return Results.BadRequest();
    await c.SignOutAsync();
    return Results.Redirect("/login");
});

// ---------------- LIBROS ----------------
IResult BooksPage(HttpContext c, IAntiforgery a, Store s, string query = "", string? message = null, string? error = null, int status = 200)
{
    var data = s.Load();
    var books = data.Books.Where(b => b.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                                   || b.Author.Contains(query, StringComparison.OrdinalIgnoreCase));
    return Html(Views.Books(Token(c, a), books, query, message, error, data), status);
}

secure.MapGet("/books", (HttpContext c, IAntiforgery a, Store s, string? q, string? msg) =>
{
    var query = (q ?? "").Trim();
    if (query.Length > 50) return BooksPage(c, a, s, "", null, "La búsqueda admite máximo 50 caracteres.");
    var message = msg switch
    {
        "created" => "Libro registrado correctamente.",
        "updated" => "Libro actualizado correctamente.",
        "deleted" => "Libro eliminado correctamente.",
        _ => null
    };
    return BooksPage(c, a, s, query, message);
});

secure.MapGet("/books/new", (HttpContext c, IAntiforgery a) => Html(Views.BookForm(Token(c, a), 0, "", "", "", "")));
secure.MapGet("/books/{id:int}/edit", (int id, HttpContext c, IAntiforgery a, Store s) =>
{
    var book = s.Load().Books.FirstOrDefault(b => b.Id == id);
    return book is null ? BooksPage(c, a, s, "", null, "El libro no existe.", 404)
        : Html(Views.BookForm(Token(c, a), id, book.Title, book.Author, book.Year.ToString(), book.Copies.ToString()));
});

async Task<IResult> SaveBook(int id, HttpContext c, IAntiforgery a, Store s)
{
    if (!await a.IsRequestValidAsync(c)) return Results.BadRequest();
    var data = s.Load();
    var current = data.Books.FirstOrDefault(b => b.Id == id);
    if (id != 0 && current is null) return BooksPage(c, a, s, "", null, "El libro no existe.", 404);

    var form = await c.Request.ReadFormAsync();
    string title = form["title"].ToString(), author = form["author"].ToString(), year = form["year"].ToString(), copies = form["copies"].ToString();
    var error = Validator.Book(title, author, year, copies, out var t, out var au, out var y, out var n);
    var active = current is null ? 0 : data.Loans.Count(l => l.IsActive && l.BookId == id);
    if (error is null && n < active) error = "Las copias no pueden ser menos que los préstamos activos.";
    if (error is not null) return Html(Views.BookForm(Token(c, a), id, title, author, year, copies, error));

    if (current is null) data.Books.Add(new Book(Store.NextId(data.Books.Select(b => b.Id)), t, au, y, n, n));
    else data.Books[data.Books.IndexOf(current)] = current with { Title = t, Author = au, Year = y, Copies = n, Available = n - active };
    s.Save(data);
    return Results.Redirect(id == 0 ? "/books?msg=created" : "/books?msg=updated");
}
secure.MapPost("/books/new", (HttpContext c, IAntiforgery a, Store s) => SaveBook(0, c, a, s));
secure.MapPost("/books/{id:int}/edit", (int id, HttpContext c, IAntiforgery a, Store s) => SaveBook(id, c, a, s));

secure.MapGet("/books/{id:int}/delete", (int id, HttpContext c, IAntiforgery a, Store s) =>
{
    var data = s.Load();
    var book = data.Books.FirstOrDefault(b => b.Id == id);
    if (book is null) return BooksPage(c, a, s, "", null, "El libro no existe.", 404);
    if (data.Loans.Any(l => l.IsActive && l.BookId == id))
        return BooksPage(c, a, s, "", null, "No se puede eliminar un libro con préstamos activos.");
    return Html(Views.ConfirmDelete(Token(c, a), book));
});
secure.MapPost("/books/{id:int}/delete", async (int id, HttpContext c, IAntiforgery a, Store s) =>
{
    if (!await a.IsRequestValidAsync(c)) return Results.BadRequest();
    var data = s.Load();
    if (data.Books.All(b => b.Id != id)) return BooksPage(c, a, s, "", null, "El libro no existe.", 404);
    if (data.Loans.Any(l => l.IsActive && l.BookId == id))
        return BooksPage(c, a, s, "", null, "No se puede eliminar un libro con préstamos activos.");
    data.Books.RemoveAll(b => b.Id == id);
    s.Save(data);
    return Results.Redirect("/books?msg=deleted");
});

// ---------------- SOCIOS ----------------
secure.MapGet("/members", (HttpContext c, IAntiforgery a, Store s, string? msg) =>
    Html(Views.Members(Token(c, a), s.Load().Members, msg == "created" ? "Socio registrado correctamente." : null)));
secure.MapGet("/members/new", (HttpContext c, IAntiforgery a) => Html(Views.MemberForm(Token(c, a), "", "")));
secure.MapPost("/members/new", async (HttpContext c, IAntiforgery a, Store s) =>
{
    if (!await a.IsRequestValidAsync(c)) return Results.BadRequest();
    var data = s.Load();
    var form = await c.Request.ReadFormAsync();
    string name = form["name"].ToString(), code = form["code"].ToString();
    var error = Validator.Member(name, code, data.Members, out var n, out var k);
    if (error is not null) return Html(Views.MemberForm(Token(c, a), name, code, error));
    data.Members.Add(new Member(Store.NextId(data.Members.Select(m => m.Id)), n, k));
    s.Save(data);
    return Results.Redirect("/members?msg=created");
});

// ---------------- PRÉSTAMOS ----------------
IResult LoansPage(HttpContext c, IAntiforgery a, Store s, string? message = null, string? error = null)
    => Html(Views.Loans(Token(c, a), s.Load(), message, error));

secure.MapGet("/loans", (HttpContext c, IAntiforgery a, Store s, string? msg) =>
    LoansPage(c, a, s, msg switch { "created" => "Préstamo registrado correctamente.", "returned" => "Devolución registrada correctamente.", _ => null }));
secure.MapGet("/loans/new", (HttpContext c, IAntiforgery a, Store s) => Html(Views.LoanForm(Token(c, a), s.Load())));
secure.MapPost("/loans/new", async (HttpContext c, IAntiforgery a, Store s) =>
{
    if (!await a.IsRequestValidAsync(c)) return Results.BadRequest();
    var data = s.Load();
    var form = await c.Request.ReadFormAsync();
    var member = int.TryParse(form["member"], out var mId) ? data.Members.FirstOrDefault(m => m.Id == mId) : null;
    var book = int.TryParse(form["book"], out var bId) ? data.Books.FirstOrDefault(b => b.Id == bId) : null;

    string? error = null;
    if (member is null) error = "Debe seleccionar un socio.";
    else if (book is null) error = "Debe seleccionar un libro.";
    else if (book.Available < 1) error = "No hay copias disponibles de este libro.";
    else if (data.Loans.Count(l => l.IsActive && l.MemberId == member.Id) >= Store.MaxActiveLoans)
        error = $"El socio ya tiene {Store.MaxActiveLoans} préstamos activos.";
    if (error is not null) return Html(Views.LoanForm(Token(c, a), data, error));

    var today = DateOnly.FromDateTime(DateTime.Today);
    data.Loans.Add(new Loan(Store.NextId(data.Loans.Select(l => l.Id)), member!.Id, book!.Id, today, today.AddDays(Store.LoanDays), null));
    data.Books[data.Books.IndexOf(book)] = book with { Available = book.Available - 1 };
    s.Save(data);
    return Results.Redirect("/loans?msg=created");
});

secure.MapGet("/loans/{id:int}/return", (int id, HttpContext c, IAntiforgery a, Store s) =>
{
    var data = s.Load();
    var loan = data.Loans.FirstOrDefault(l => l.Id == id);
    if (loan is null) return LoansPage(c, a, s, null, "El préstamo no existe.");
    if (!loan.IsActive) return LoansPage(c, a, s, null, "El préstamo ya fue devuelto.");
    return Html(Views.ConfirmReturn(Token(c, a), data, loan));
});
secure.MapPost("/loans/{id:int}/return", async (int id, HttpContext c, IAntiforgery a, Store s) =>
{
    if (!await a.IsRequestValidAsync(c)) return Results.BadRequest();
    var data = s.Load();
    var loan = data.Loans.FirstOrDefault(l => l.Id == id);
    if (loan is null) return LoansPage(c, a, s, null, "El préstamo no existe.");
    if (!loan.IsActive) return LoansPage(c, a, s, null, "El préstamo ya fue devuelto.");
    data.Loans[data.Loans.IndexOf(loan)] = loan with { ReturnDate = DateOnly.FromDateTime(DateTime.Today) };
    var book = data.Books.FirstOrDefault(b => b.Id == loan.BookId);
    if (book is not null) data.Books[data.Books.IndexOf(book)] = book with { Available = book.Available + 1 };
    s.Save(data);
    return Results.Redirect("/loans?msg=returned");
});

app.Run();
