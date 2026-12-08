using System.Globalization;
using System.Net;

namespace SgpbApp;

// Genera el HTML. E() codifica los textos para evitar inyección de HTML.
// Los id, las clases y los mensajes los usan las pruebas de Selenium.
public static class Views
{
    private static string E(string? text) => WebUtility.HtmlEncode(text ?? "");
    private static string D(DateOnly date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    private const string Css = """
        :root{--ink:#0f1c2e;--muted:#5b6b7f;--line:#e3e8ef;--bg:#f4f6fa;--brand:#7a3e12;--brand-dark:#5e2f0d;
              --brand-soft:#f6ebe0;--ok:#146c43;--ok-bg:#e6f4ec;--bad:#a4262c;--bad-bg:#fdecec;--warn:#8a5a00;--warn-bg:#fff4db}
        *{box-sizing:border-box}
        body{margin:0;font-family:"Segoe UI",system-ui,-apple-system,Roboto,Arial,sans-serif;background:var(--bg);color:var(--ink);line-height:1.5}
        a{color:var(--brand)}
        h1{font-size:1.6rem;margin:0 0 4px;letter-spacing:-.01em}
        .subtitle{color:var(--muted);margin:0 0 22px}
        .topbar{background:#2b1a0e;color:#fff}
        .topbar-inner{max-width:1040px;margin:0 auto;padding:12px 24px;display:flex;align-items:center;justify-content:space-between}
        .brand{display:flex;align-items:center;gap:10px;font-weight:700;font-size:1.05rem;letter-spacing:.02em}
        .brand-mark{width:30px;height:30px;border-radius:8px;background:var(--brand);display:grid;place-items:center;font-size:.85rem}
        .user{display:flex;align-items:center;gap:14px;font-size:.9rem;color:#e6d3bf}
        .user form{margin:0}
        .container{max-width:1040px;margin:0 auto;padding:28px 24px 48px}
        .card{background:#fff;border:1px solid var(--line);border-radius:12px;padding:24px;box-shadow:0 1px 3px rgba(15,28,46,.06)}
        label{display:block;font-weight:600;font-size:.88rem;margin-bottom:5px}
        input{width:100%;padding:10px 12px;margin-bottom:16px;border:1px solid #c3ccd8;border-radius:8px;font:inherit;background:#fff}
        input:focus{outline:3px solid #e4c7a8;border-color:var(--brand)}
        button,.button{display:inline-block;background:var(--brand);color:#fff;border:0;padding:10px 18px;border-radius:8px;font:inherit;font-weight:600;text-decoration:none;cursor:pointer}
        button:hover,.button:hover{background:var(--brand-dark)}
        button:focus-visible,.button:focus-visible,a:focus-visible{outline:3px solid #e4c7a8;outline-offset:2px}
        .btn-light{background:#fff;color:var(--ink);border:1px solid #c3ccd8}
        .btn-light:hover{background:var(--bg)}
        .topbar button{background:transparent;border:1px solid #6b4a30;padding:6px 14px;color:#fff}
        .topbar button:hover{background:#4a2e19}
        .error,.success{padding:12px 14px;border-radius:8px;margin:0 0 18px;border:1px solid;font-weight:500}
        .error{background:var(--bad-bg);color:var(--bad);border-color:#f3c1c3}
        .success{background:var(--ok-bg);color:var(--ok);border-color:#b9dfc9}
        .nav{display:flex;gap:6px;margin:0 0 22px;flex-wrap:wrap}.nav a{padding:8px 16px;border-radius:8px;text-decoration:none;font-weight:600;color:var(--ink);background:#fff;border:1px solid var(--line)}.nav a.active{background:var(--brand);color:#fff;border-color:var(--brand)}
        select{width:100%;padding:10px 12px;margin-bottom:16px;border:1px solid #c3ccd8;border-radius:8px;font:inherit;background:#fff}
        .badge.late{background:var(--bad-bg);color:var(--bad)}tr.overdue{background:#fff7f7}
        .stats{display:grid;grid-template-columns:repeat(3,1fr);gap:14px;margin-bottom:20px}
        .stat{background:#fff;border:1px solid var(--line);border-radius:12px;padding:16px 18px}
        .stat span{display:block;color:var(--muted);font-size:.82rem;text-transform:uppercase;letter-spacing:.05em}
        .stat strong{font-size:1.5rem}
        .toolbar{display:flex;gap:14px;align-items:flex-end;justify-content:space-between;flex-wrap:wrap;margin-bottom:16px}
        .toolbar form{display:flex;gap:10px;align-items:flex-end;flex:1;min-width:260px;max-width:480px}
        .toolbar .field{flex:1}.toolbar input{margin-bottom:0}
        .table-wrap{overflow-x:auto}
        table{width:100%;border-collapse:collapse}
        th{font-size:.78rem;text-transform:uppercase;letter-spacing:.05em;color:var(--muted);background:#f8fafc}
        th,td{padding:12px 14px;text-align:left;border-bottom:1px solid var(--line);overflow-wrap:anywhere}
        tbody tr:hover{background:#f8fbff}
        td.quantity,td.price,th.num{text-align:right}
        td a.edit,td a.delete,td a.return{font-weight:600;text-decoration:none;padding:5px 10px;border-radius:6px;margin-right:4px}
        td a.return{color:var(--ok);background:var(--ok-bg)}
        td a.edit{color:var(--brand);background:var(--brand-soft)}
        td a.delete{color:var(--bad);background:var(--bad-bg)}
        .badge{display:inline-block;padding:3px 10px;border-radius:999px;font-size:.78rem;font-weight:600}
        .badge.ok{background:var(--ok-bg);color:var(--ok)}.badge.low{background:var(--warn-bg);color:var(--warn)}.badge.out{background:var(--bad-bg);color:var(--bad)}
        .empty-state{text-align:center;padding:42px 12px;color:var(--muted);font-size:1.05rem;margin:0}
        .narrow{max-width:520px;margin:0 auto}
        .actions{display:flex;gap:12px;align-items:center;margin-top:6px}
        .hint{color:var(--muted);font-size:.8rem;font-weight:400}
        .login-page{min-height:100vh;display:grid;grid-template-columns:1.1fr 1fr}
        .login-brand{background:linear-gradient(150deg,#2b1a0e,#7a3e12);color:#fff;padding:56px;display:flex;flex-direction:column;justify-content:center}
        .login-brand h2{font-size:2rem;margin:18px 0 10px;letter-spacing:-.02em}
        .login-brand p{color:#f1dcc6;max-width:380px;margin:0}
        .login-form{display:flex;align-items:center;justify-content:center;padding:32px}
        .login-form .card{width:100%;max-width:400px}
        @media (max-width:760px){.login-page{grid-template-columns:1fr}.login-brand{display:none}.stats{grid-template-columns:1fr}
          .topbar-inner,.container{padding-left:16px;padding-right:16px}}
        """;

    private static string Page(string title, string body, string? token = null, string active = "")
    {
        string Tab(string id, string href, string text) =>
            $"<a id=\"{id}\" href=\"{href}\"{(active == id ? " class=\"active\"" : "")}>{text}</a>";
        var bar = token is null ? "" : $"""
            <header class="topbar"><div class="topbar-inner">
              <div class="brand"><span class="brand-mark">BP</span>BiblioPrest</div>
              <div class="user"><span>Bibliotecario</span>
                <form method="post" action="/logout">{token}<button id="btn-logout">Cerrar sesión</button></form></div>
            </div></header>
            """;
        var nav = token is null ? "" : $"<nav class=\"nav\">{Tab("nav-books", "/books", "Libros")}{Tab("nav-members", "/members", "Socios")}{Tab("nav-loans", "/loans", "Préstamos")}</nav>";
        var wrapped = token is null ? body : body.Replace("<main class=\"container\">", "<main class=\"container\">" + nav);
        return $$"""
            <!doctype html>
            <html lang="es">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>{{E(title)}} - BiblioPrest</title>
              <style>{{Css}}</style>
            </head>
            <body>{{bar}}{{wrapped}}</body>
            </html>
            """;
    }

    private static string Alert(string kind, string? text) =>
        string.IsNullOrEmpty(text) ? "" : $"<p id=\"{kind}\" class=\"{kind}\" role=\"{(kind == "error" ? "alert" : "status")}\">{E(text)}</p>";

    private static string Wrap(string inner) => $"<main class=\"container\">{inner}</main>";

    public static string Login(string token, string? error = null) => Page("Iniciar sesión", $"""
        <div class="login-page">
          <section class="login-brand">
            <div class="brand"><span class="brand-mark">BP</span>BiblioPrest</div>
            <h2>Préstamos de biblioteca sin cuadernos</h2>
            <p>Registre libros y socios, y controle cada préstamo y devolución desde un solo lugar.</p>
          </section>
          <section class="login-form"><div class="card">
            <h1>Iniciar sesión</h1>
            <p class="subtitle">Ingrese sus credenciales para continuar.</p>
            {Alert("error", error)}
            <form method="post" action="/login">
              {token}
              <label for="username">Usuario</label><input id="username" name="username" autocomplete="off">
              <label for="password">Contraseña</label><input id="password" name="password" type="password" autocomplete="off">
              <button id="btn-login" style="width:100%">Entrar</button>
            </form>
          </div></section>
        </div>
        """);

    public static string Books(string token, IEnumerable<Book> books, string query, string? message, string? error, Data all)
    {
        var items = books.ToList();
        var rows = string.Concat(items.Select(b => $"""
            <tr data-title="{E(b.Title)}">
              <td class="title">{E(b.Title)}</td>
              <td class="author">{E(b.Author)}</td>
              <td class="year num">{b.Year}</td>
              <td class="copies num">{b.Copies}</td>
              <td class="available num">{b.Available}</td>
              <td><a class="edit" href="/books/{b.Id}/edit">Editar</a><a class="delete" href="/books/{b.Id}/delete">Eliminar</a></td>
            </tr>
            """));
        var empty = query.Length > 0 ? "No se encontraron libros." : "No hay libros registrados.";
        var content = items.Count == 0
            ? $"<p id=\"empty\" class=\"empty-state\">{empty}</p>"
            : $"<div class=\"table-wrap\"><table><thead><tr><th>Título</th><th>Autor</th><th class=\"num\">Año</th><th class=\"num\">Copias</th><th class=\"num\">Disponibles</th><th>Acciones</th></tr></thead><tbody>{rows}</tbody></table></div>";
        var active = all.Loans.Count(l => l.IsActive);
        return Page("Libros", Wrap($"""
              <h1>Catálogo de libros</h1>
              <p class="subtitle">Administre los libros de la biblioteca.</p>
              {Alert("success", message)}{Alert("error", error)}
              <div class="stats">
                <div class="stat"><span>Libros</span><strong>{all.Books.Count}</strong></div>
                <div class="stat"><span>Socios</span><strong>{all.Members.Count}</strong></div>
                <div class="stat"><span>Préstamos activos</span><strong>{active}</strong></div>
              </div>
              <div class="card">
                <div class="toolbar">
                  <form method="get" action="/books">
                    <div class="field"><label for="search">Buscar por título o autor</label><input id="search" name="q" value="{E(query)}"></div>
                    <button id="btn-search">Buscar</button>
                  </form>
                  <a id="btn-new" class="button" href="/books/new">Nuevo libro</a>
                </div>
                {content}
              </div>
            """), token, "nav-books");
    }

    public static string BookForm(string token, int id, string title, string author, string year, string copies, string? error = null)
    {
        var heading = id == 0 ? "Nuevo libro" : "Editar libro";
        var action = id == 0 ? "/books/new" : $"/books/{id}/edit";
        return Page(heading, Wrap($"""
            <div class="narrow">
              <h1>{heading}</h1>
              <p class="subtitle">Complete los datos del libro.</p>
              <div class="card">
                {Alert("error", error)}
                <form method="post" action="{action}">
                  {token}
                  <label for="title">Título <span class="hint">(3 a 100 caracteres)</span></label><input id="title" name="title" value="{E(title)}">
                  <label for="author">Autor <span class="hint">(3 a 60 caracteres)</span></label><input id="author" name="author" value="{E(author)}">
                  <label for="year">Año de publicación <span class="hint">(1500 hasta el año actual)</span></label><input id="year" name="year" value="{E(year)}">
                  <label for="copies">Copias <span class="hint">(1 a 50)</span></label><input id="copies" name="copies" value="{E(copies)}">
                  <div class="actions"><button id="btn-save">Guardar</button><a class="button btn-light" href="/books">Cancelar</a></div>
                </form>
              </div>
            </div>
            """), token, "nav-books");
    }

    public static string ConfirmDelete(string token, Book book) => Page("Eliminar libro", Wrap($"""
        <div class="narrow"><div class="card">
          <h1>Eliminar libro</h1>
          <p class="subtitle">¿Seguro que desea eliminar <strong>{E(book.Title)}</strong>? Esta acción no se puede deshacer.</p>
          <form method="post" action="/books/{book.Id}/delete">
            {token}
            <div class="actions"><button id="btn-confirm" style="background:#a4262c">Sí, eliminar</button>
            <a id="btn-cancel" class="button btn-light" href="/books">Cancelar</a></div>
          </form>
        </div></div>
        """), token, "nav-books");

    public static string Members(string token, IEnumerable<Member> members, string? message)
    {
        var items = members.ToList();
        var rows = string.Concat(items.Select(m => $"""
            <tr data-code="{E(m.Code)}"><td class="name">{E(m.Name)}</td><td class="code">{E(m.Code)}</td></tr>
            """));
        var content = items.Count == 0
            ? "<p id=\"empty\" class=\"empty-state\">No hay socios registrados.</p>"
            : $"<div class=\"table-wrap\"><table><thead><tr><th>Nombre</th><th>Código</th></tr></thead><tbody>{rows}</tbody></table></div>";
        return Page("Socios", Wrap($"""
              <h1>Socios</h1>
              <p class="subtitle">Personas que pueden pedir libros prestados.</p>
              {Alert("success", message)}
              <div class="card">
                <div class="toolbar"><span></span><a id="btn-new" class="button" href="/members/new">Nuevo socio</a></div>
                {content}
              </div>
            """), token, "nav-members");
    }

    public static string MemberForm(string token, string name, string code, string? error = null) => Page("Nuevo socio", Wrap($"""
        <div class="narrow">
          <h1>Nuevo socio</h1>
          <p class="subtitle">Complete los datos del socio.</p>
          <div class="card">
            {Alert("error", error)}
            <form method="post" action="/members/new">
              {token}
              <label for="name">Nombre <span class="hint">(3 a 60 caracteres)</span></label><input id="name" name="name" value="{E(name)}">
              <label for="code">Código <span class="hint">(exactamente 6 dígitos)</span></label><input id="code" name="code" value="{E(code)}">
              <div class="actions"><button id="btn-save">Guardar</button><a class="button btn-light" href="/members">Cancelar</a></div>
            </form>
          </div>
        </div>
        """), token, "nav-members");

    public static string Loans(string token, Data data, string? message, string? error)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var active = data.Loans.Where(l => l.IsActive).OrderBy(l => l.DueDate).ToList();
        var rows = string.Concat(active.Select(l =>
        {
            var member = data.Members.FirstOrDefault(m => m.Id == l.MemberId);
            var book = data.Books.FirstOrDefault(b => b.Id == l.BookId);
            var late = l.DueDate < today;
            var status = late ? "<span class=\"badge late\">Vencido</span>" : "<span class=\"badge ok\">Al día</span>";
            return $"""
                <tr data-book="{E(book?.Title)}" data-member="{E(member?.Code)}" class="{(late ? "overdue" : "")}">
                  <td class="member">{E(member?.Name)}</td><td class="book">{E(book?.Title)}</td>
                  <td class="loan-date">{D(l.LoanDate)}</td><td class="due-date">{D(l.DueDate)}</td>
                  <td class="status">{status}</td>
                  <td><a class="return" href="/loans/{l.Id}/return">Devolver</a></td>
                </tr>
                """;
        }));
        var content = active.Count == 0
            ? "<p id=\"empty\" class=\"empty-state\">No hay préstamos activos.</p>"
            : $"<div class=\"table-wrap\"><table><thead><tr><th>Socio</th><th>Libro</th><th>Fecha de préstamo</th><th>Vence</th><th>Estado</th><th>Acciones</th></tr></thead><tbody>{rows}</tbody></table></div>";
        return Page("Préstamos", Wrap($"""
              <h1>Préstamos activos</h1>
              <p class="subtitle">Libros que están fuera de la biblioteca. Los vencidos aparecen resaltados.</p>
              {Alert("success", message)}{Alert("error", error)}
              <div class="card">
                <div class="toolbar"><span></span><a id="btn-new" class="button" href="/loans/new">Nuevo préstamo</a></div>
                {content}
              </div>
            """), token, "nav-loans");
    }

    public static string LoanForm(string token, Data data, string? error = null)
    {
        var members = string.Concat(data.Members.Select(m => $"<option value=\"{m.Id}\">{E(m.Name)} ({E(m.Code)})</option>"));
        var books = string.Concat(data.Books.Select(b => $"<option value=\"{b.Id}\">{E(b.Title)} ({b.Available} disponibles)</option>"));
        return Page("Nuevo préstamo", Wrap($"""
            <div class="narrow">
              <h1>Nuevo préstamo</h1>
              <p class="subtitle">El préstamo vence a los {Store.LoanDays} días. Cada socio puede tener hasta {Store.MaxActiveLoans} préstamos activos.</p>
              <div class="card">
                {Alert("error", error)}
                <form method="post" action="/loans/new">
                  {token}
                  <label for="member">Socio</label>
                  <select id="member" name="member"><option value="">Seleccione un socio</option>{members}</select>
                  <label for="book">Libro</label>
                  <select id="book" name="book"><option value="">Seleccione un libro</option>{books}</select>
                  <div class="actions"><button id="btn-save">Registrar préstamo</button><a class="button btn-light" href="/loans">Cancelar</a></div>
                </form>
              </div>
            </div>
            """), token, "nav-loans");
    }

    public static string ConfirmReturn(string token, Data data, Loan loan)
    {
        var member = data.Members.FirstOrDefault(m => m.Id == loan.MemberId)?.Name;
        var book = data.Books.FirstOrDefault(b => b.Id == loan.BookId)?.Title;
        return Page("Registrar devolución", Wrap($"""
            <div class="narrow"><div class="card">
              <h1>Registrar devolución</h1>
              <p class="subtitle">¿Confirma que <strong>{E(member)}</strong> devolvió <strong>{E(book)}</strong>?</p>
              <form method="post" action="/loans/{loan.Id}/return">
                {token}
                <div class="actions"><button id="btn-confirm">Sí, registrar devolución</button>
                <a id="btn-cancel" class="button btn-light" href="/loans">Cancelar</a></div>
              </form>
            </div></div>
            """), token, "nav-loans");
    }
}
