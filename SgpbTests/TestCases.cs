using OpenQA.Selenium;

namespace SgpbTests;

// 10 historias de usuario, 25 casos: camino feliz, negativos y de límites.
public static class TestCases
{
    private const string Happy = "Camino feliz";
    private const string Negative = "Negativa";
    private const string Limit = "Límites";

    public static List<TestCase> All() =>
    [
        // ---------------- HU01 Iniciar sesión ----------------
        new("CP01", "HU01 Iniciar sesión", Happy, "Entrar con credenciales válidas", t =>
        {
            t.Login();
            Check.True(t.Browser.Exists(By.Id("btn-logout")), "debe mostrarse el catálogo de libros.");
            t.Capture("sesion_iniciada");
        }),

        new("CP02", "HU01 Iniciar sesión", Negative, "Rechazar una contraseña incorrecta", t =>
        {
            t.Login(password: "incorrecta");
            Check.Equal("Usuario o contraseña incorrectos.", t.Browser.Text("error"));
            t.Capture("acceso_rechazado");
            t.Browser.Open("/books");
            Check.True(t.Browser.CurrentUrl.Contains("/login"), "no debe permitir entrar sin sesión.");
            t.Capture("ruta_protegida");
        }),

        new("CP03", "HU01 Iniciar sesión", Limit, "Validar 20 y 21 caracteres", t =>
        {
            t.Login(new string('a', 20), new string('b', 20));
            Check.Equal("Usuario o contraseña incorrectos.", t.Browser.Text("error"));
            t.Capture("20_caracteres");
            t.Login(new string('a', 21), "clave");
            Check.Equal("Usuario y contraseña admiten máximo 20 caracteres.", t.Browser.Text("error"));
            t.Capture("usuario_21");
            t.Login("admin", new string('b', 21));
            Check.Equal("Usuario y contraseña admiten máximo 20 caracteres.", t.Browser.Text("error"));
            t.Capture("clave_21");
        }),

        // ---------------- HU02 Cerrar sesión ----------------
        new("CP04", "HU02 Cerrar sesión", Happy, "Cerrar sesión y volver al inicio", t =>
        {
            t.Login();
            t.Browser.Click("btn-logout");
            Check.True(t.Browser.Exists(By.Id("btn-login")), "debe mostrarse el inicio de sesión.");
            t.Capture("sesion_cerrada");
        }),

        new("CP05", "HU02 Cerrar sesión", Negative, "Pantalla interna tras cerrar sesión", t =>
        {
            t.Login();
            t.Browser.Click("btn-logout");
            t.Browser.Open("/books");
            Check.True(t.Browser.CurrentUrl.Contains("/login"), "/books debe redirigir al inicio de sesión.");
            t.Capture("libros_protegido");
            t.Browser.Open("/loans");
            Check.True(t.Browser.CurrentUrl.Contains("/login"), "/loans debe redirigir al inicio de sesión.");
            t.Capture("prestamos_protegido");
        }),

        // ---------------- HU03 Registrar libro ----------------
        new("CP06", "HU03 Registrar libro", Happy, "Registrar un libro válido", t =>
        {
            t.Login();
            t.Browser.Click("btn-new");
            t.FillBook("Cien años de soledad", "Gabriel García Márquez", "1967", "3");
            Check.Equal("Libro registrado correctamente.", t.Browser.Text("success"));
            Check.Equal("Gabriel García Márquez", t.Browser.Cell("title", "Cien años de soledad", "author"));
            Check.Equal("1967", t.Browser.Cell("title", "Cien años de soledad", "year"));
            Check.Equal("3", t.Browser.Cell("title", "Cien años de soledad", "copies"));
            Check.Equal("3", t.Browser.Cell("title", "Cien años de soledad", "available"));
            t.Capture("libro_registrado");
        }),

        new("CP07", "HU03 Registrar libro", Negative, "Rechazar un título vacío", t =>
        {
            t.Login();
            t.TryBook("");
            Check.Equal("El título es obligatorio.", t.Browser.Text("error"));
            t.Capture("titulo_vacio");
            t.Browser.Open("/books");
            Check.Equal("No hay libros registrados.", t.Browser.Text("empty"));
            t.Capture("no_se_guardo");
        }),

        new("CP08", "HU03 Registrar libro", Limit, "Validar límites de título y copias", t =>
        {
            t.Login();
            t.TryBook("ab");
            Check.Equal("El título debe tener entre 3 y 100 caracteres.", t.Browser.Text("error"));
            t.Capture("titulo_2");
            t.CreateBook("abc");
            var title100 = new string('T', 100);
            t.CreateBook(title100);
            t.Capture("titulo_3_y_100");
            t.TryBook(new string('T', 101));
            Check.Equal("El título debe tener entre 3 y 100 caracteres.", t.Browser.Text("error"));
            t.Capture("titulo_101");

            t.TryBook("Sin copias", copies: "0");
            Check.Equal("Las copias deben estar entre 1 y 50.", t.Browser.Text("error"));
            t.Capture("copias_0");
            t.CreateBook("Una copia", copies: "1");
            t.CreateBook("Cincuenta copias", copies: "50");
            t.TryBook("Demasiadas copias", copies: "51");
            Check.Equal("Las copias deben estar entre 1 y 50.", t.Browser.Text("error"));
            t.Capture("copias_51");
            t.Browser.Open("/books");
            Check.True(!t.Browser.RowExists("title", "Sin copias") && !t.Browser.RowExists("title", "Demasiadas copias"),
                "los libros inválidos no deben guardarse.");
        }),

        // ---------------- HU04 Buscar libros ----------------
        new("CP09", "HU04 Buscar libros", Happy, "Buscar por texto parcial de título o autor", t =>
        {
            t.Login();
            t.CreateBook("Don Quijote", "Miguel de Cervantes", "1605");
            t.CreateBook("El Principito", "Antoine de Saint-Exupery", "1943");
            t.CreateBook("Ficciones", "Jorge Luis Borges", "1944");
            t.Search("QUIJ");
            Check.True(t.Browser.RowExists("title", "Don Quijote"), "debe aparecer Don Quijote.");
            Check.True(!t.Browser.RowExists("title", "El Principito") && !t.Browser.RowExists("title", "Ficciones"),
                "solo debe aparecer el libro buscado.");
            t.Capture("busqueda_titulo");
            t.Search("saint");
            Check.True(t.Browser.RowExists("title", "El Principito"), "debe aparecer El Principito por su autor.");
            Check.True(!t.Browser.RowExists("title", "Don Quijote"), "no debe aparecer Don Quijote.");
            t.Capture("busqueda_autor");
        }),

        new("CP10", "HU04 Buscar libros", Negative, "Buscar un texto sin resultados", t =>
        {
            t.Login();
            t.CreateBook("Ficciones", "Jorge Luis Borges", "1944");
            t.Search("zzzz");
            Check.Equal("No se encontraron libros.", t.Browser.Text("empty"));
            t.Capture("sin_resultados");
        }),

        new("CP11", "HU04 Buscar libros", Limit, "Búsqueda de 50 y de 51 caracteres", t =>
        {
            t.Login();
            t.Search(new string('x', 50));
            Check.Equal("No se encontraron libros.", t.Browser.Text("empty"));
            t.Capture("busqueda_50");
            t.Search(new string('x', 51));
            Check.Equal("La búsqueda admite máximo 50 caracteres.", t.Browser.Text("error"));
            t.Capture("busqueda_51");
        }),

        // ---------------- HU05 Editar libro ----------------
        new("CP12", "HU05 Editar libro", Happy, "Editar los datos de un libro", t =>
        {
            t.Login();
            t.CreateBook("Ficciones", "Jorge Luis Borges", "1944", "2");
            t.Browser.ClickInRow("title", "Ficciones", "edit");
            Check.Equal("Ficciones", t.Browser.Value("title"));
            Check.Equal("Jorge Luis Borges", t.Browser.Value("author"));
            Check.Equal("1944", t.Browser.Value("year"));
            Check.Equal("2", t.Browser.Value("copies"));
            t.Capture("datos_actuales");
            t.FillBook("Ficciones (edición nueva)", "Jorge Luis Borges", "1956", "5");
            Check.Equal("Libro actualizado correctamente.", t.Browser.Text("success"));
            Check.Equal("1956", t.Browser.Cell("title", "Ficciones (edición nueva)", "year"));
            Check.Equal("5", t.Browser.Cell("title", "Ficciones (edición nueva)", "copies"));
            Check.True(!t.Browser.RowExists("title", "Ficciones"), "el título anterior ya no debe aparecer.");
            t.Capture("libro_editado");
        }),

        new("CP13", "HU05 Editar libro", Negative, "Rechazar un año que no es numérico", t =>
        {
            t.Login();
            t.CreateBook("Ficciones", "Jorge Luis Borges", "1944", "2");
            t.Browser.ClickInRow("title", "Ficciones", "edit");
            t.FillBook("Ficciones", "Jorge Luis Borges", "abcd", "2");
            Check.Equal("El año debe ser un número entero.", t.Browser.Text("error"));
            t.Capture("anio_invalido");
            t.Browser.Open("/books");
            Check.Equal("1944", t.Browser.Cell("title", "Ficciones", "year"));
            t.Capture("datos_sin_cambios");
        }),

        // ---------------- HU06 Eliminar libro ----------------
        new("CP14", "HU06 Eliminar libro", Happy, "Eliminar con confirmación y cancelar", t =>
        {
            t.Login();
            t.CreateBook("Libro A");
            t.CreateBook("Libro B");
            t.Browser.ClickInRow("title", "Libro A", "delete");
            t.Capture("pide_confirmacion");
            t.Browser.Click("btn-cancel");
            Check.True(t.Browser.RowExists("title", "Libro A"), "al cancelar, el libro no debe eliminarse.");
            t.Browser.ClickInRow("title", "Libro B", "delete");
            t.Browser.Click("btn-confirm");
            Check.Equal("Libro eliminado correctamente.", t.Browser.Text("success"));
            Check.True(!t.Browser.RowExists("title", "Libro B"), "Libro B debe haber desaparecido.");
            Check.True(t.Browser.RowExists("title", "Libro A"), "Libro A debe seguir en el listado.");
            t.Capture("libro_eliminado");
        }),

        new("CP15", "HU06 Eliminar libro", Negative, "No eliminar un libro con préstamo activo", t =>
        {
            t.Login();
            t.CreateBook("Libro prestado");
            t.CreateMember("Ana Perez", "123456");
            t.CreateLoan("123456", "Libro prestado");
            t.Browser.Open("/books");
            t.Browser.ClickInRow("title", "Libro prestado", "delete");
            Check.Equal("No se puede eliminar un libro con préstamos activos.", t.Browser.Text("error"));
            Check.True(t.Browser.RowExists("title", "Libro prestado"), "el libro debe seguir en el listado.");
            t.Capture("eliminacion_bloqueada");
        }),

        // ---------------- HU07 Registrar socio ----------------
        new("CP16", "HU07 Registrar socio", Happy, "Registrar un socio válido", t =>
        {
            t.Login();
            t.Browser.Click("nav-members");
            t.Browser.Click("btn-new");
            t.Browser.Type("name", "Ana Perez");
            t.Browser.Type("code", "123456");
            t.Browser.Click("btn-save");
            Check.Equal("Socio registrado correctamente.", t.Browser.Text("success"));
            Check.Equal("Ana Perez", t.Browser.Cell("code", "123456", "name"));
            t.Capture("socio_registrado");
        }),

        new("CP17", "HU07 Registrar socio", Negative, "Rechazar un código repetido", t =>
        {
            t.Login();
            t.CreateMember("Ana Perez", "123456");
            t.TryMember("Luis Gomez", "123456");
            Check.Equal("Ya existe un socio con ese código.", t.Browser.Text("error"));
            t.Capture("codigo_repetido");
            t.Browser.Open("/members");
            Check.True(!t.Browser.RowExists("code", "654321") && t.Browser.RowExists("code", "123456"), "solo debe existir el primer socio.");
        }),

        new("CP18", "HU07 Registrar socio", Limit, "Código de 5, 6 y 7 dígitos", t =>
        {
            t.Login();
            t.TryMember("Socio cinco", "12345");
            Check.Equal("El código debe tener exactamente 6 dígitos.", t.Browser.Text("error"));
            t.Capture("codigo_5");
            t.CreateMember("Socio seis", "123456");
            t.TryMember("Socio siete", "1234567");
            Check.Equal("El código debe tener exactamente 6 dígitos.", t.Browser.Text("error"));
            t.Capture("codigo_7");
            t.Browser.Open("/members");
            Check.True(t.Browser.RowExists("code", "123456"), "el código de 6 dígitos debe guardarse.");
            t.Capture("codigo_6");
        }),

        // ---------------- HU08 Registrar préstamo ----------------
        new("CP19", "HU08 Registrar préstamo", Happy, "Registrar un préstamo", t =>
        {
            t.Login();
            t.CreateBook("Ficciones", copies: "2");
            t.CreateMember("Ana Perez", "123456");
            t.CreateLoan("123456", "Ficciones");
            Check.Equal("Ana Perez", t.Browser.Cell("book", "Ficciones", "member"));
            Check.Equal(TestContext.DueDate, t.Browser.Cell("book", "Ficciones", "due-date"));
            t.Capture("prestamo_registrado");
            t.Browser.Click("nav-books");
            Check.Equal("1", t.Browser.Cell("title", "Ficciones", "available"));
            t.Capture("copias_disponibles");
        }),

        new("CP20", "HU08 Registrar préstamo", Negative, "Rechazar un libro sin copias disponibles", t =>
        {
            t.Login();
            t.CreateBook("Una sola copia", copies: "1");
            t.CreateMember("Ana Perez", "123456");
            t.CreateMember("Luis Gomez", "654321");
            t.CreateLoan("123456", "Una sola copia");
            t.TryLoan("654321", "Una sola copia");
            Check.Equal("No hay copias disponibles de este libro.", t.Browser.Text("error"));
            t.Capture("sin_copias");
            t.Browser.Open("/loans");
            Check.True(!t.Browser.RowExists("member", "654321") && t.Browser.RowExists("member", "123456"), "solo debe existir el primer préstamo.");
        }),

        new("CP21", "HU08 Registrar préstamo", Limit, "Tercer préstamo aceptado y cuarto rechazado", t =>
        {
            t.Login();
            foreach (var title in new[] { "Libro 1", "Libro 2", "Libro 3", "Libro 4" }) t.CreateBook(title, copies: "2");
            t.CreateMember("Ana Perez", "123456");
            t.CreateLoan("123456", "Libro 1");
            t.CreateLoan("123456", "Libro 2");
            t.CreateLoan("123456", "Libro 3");
            t.Capture("tres_prestamos");
            t.TryLoan("123456", "Libro 4");
            Check.Equal("El socio ya tiene 3 préstamos activos.", t.Browser.Text("error"));
            t.Capture("cuarto_rechazado");
            t.Browser.Open("/loans");
            Check.True(!t.Browser.RowExists("book", "Libro 4") && t.Browser.RowExists("book", "Libro 3"), "deben existir solo 3 préstamos.");
        }),

        // ---------------- HU09 Registrar devolución ----------------
        new("CP22", "HU09 Registrar devolución", Happy, "Registrar una devolución", t =>
        {
            t.Login();
            t.CreateBook("Ficciones", copies: "1");
            t.CreateMember("Ana Perez", "123456");
            t.CreateLoan("123456", "Ficciones");
            t.Browser.ClickInRow("book", "Ficciones", "return");
            t.Capture("confirmar_devolucion");
            t.Browser.Click("btn-confirm");
            Check.Equal("Devolución registrada correctamente.", t.Browser.Text("success"));
            Check.Equal("No hay préstamos activos.", t.Browser.Text("empty"));
            t.Browser.Click("nav-books");
            Check.Equal("1", t.Browser.Cell("title", "Ficciones", "available"));
            t.Capture("copia_disponible");
        }),

        new("CP23", "HU09 Registrar devolución", Negative, "Rechazar devolver un préstamo ya devuelto", t =>
        {
            t.Login();
            t.CreateBook("Ficciones", copies: "1");
            t.CreateMember("Ana Perez", "123456");
            t.CreateLoan("123456", "Ficciones");
            t.Browser.ClickInRow("book", "Ficciones", "return");
            t.Browser.Click("btn-confirm");
            t.Browser.Open("/loans/1/return");
            Check.Equal("El préstamo ya fue devuelto.", t.Browser.Text("error"));
            t.Capture("ya_devuelto");
            t.Browser.Click("nav-books");
            Check.Equal("1", t.Browser.Cell("title", "Ficciones", "available"));
        }),

        // ---------------- HU10 Préstamos activos y vencidos ----------------
        new("CP24", "HU10 Préstamos activos y vencidos", Happy, "Ver préstamos con su vencimiento", t =>
        {
            t.Login();
            t.CreateBook("Libro vencido", copies: "1");
            t.CreateBook("Libro al día", copies: "1");
            t.CreateMember("Ana Perez", "123456");
            t.CreateLoan("123456", "Libro vencido");
            t.CreateLoan("123456", "Libro al día");
            t.BackdateLoan(1, 10);
            t.Browser.Open("/loans");
            Check.Equal("Vencido", t.Browser.Cell("book", "Libro vencido", "status"));
            Check.Equal("Al día", t.Browser.Cell("book", "Libro al día", "status"));
            Check.Equal(TestContext.DueDate, t.Browser.Cell("book", "Libro al día", "due-date"));
            t.Capture("vencidos_resaltados");
        }),

        new("CP25", "HU10 Préstamos activos y vencidos", Negative, "Mensaje cuando no hay préstamos activos", t =>
        {
            t.Login();
            t.Browser.Click("nav-loans");
            Check.Equal("No hay préstamos activos.", t.Browser.Text("empty"));
            t.Capture("sin_prestamos");
        }),
    ];
}
