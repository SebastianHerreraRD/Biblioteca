using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using SgpbTests;

// 1. Localiza la raíz del proyecto.
var root = new DirectoryInfo(Directory.GetCurrentDirectory());
while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "SgpbApp")))
    root = root.Parent;
if (root is null)
{
    Console.WriteLine("Ejecute las pruebas desde la carpeta SgpbSelenium.");
    return 1;
}

// 2. Prepara las carpetas de resultados.
var start = DateTime.Now;
var resultFolder = Path.Combine(root.FullName, "Resultados", start.ToString("yyyyMMdd_HHmmss"));
var screenshotFolder = Path.Combine(resultFolder, "capturas");
Directory.CreateDirectory(screenshotFolder);
var dataFile = Path.Combine(resultFolder, "datos_prueba.json");

// 3. Inicia la aplicación con datos de prueba separados de los reales.
var listener = new TcpListener(IPAddress.Loopback, 0);
listener.Start();
var port = ((IPEndPoint)listener.LocalEndpoint).Port;
listener.Stop();
var baseUrl = $"http://127.0.0.1:{port}";

var appInfo = new ProcessStartInfo("dotnet") { WorkingDirectory = Path.Combine(root.FullName, "SgpbApp") };
foreach (var argument in new[] { "run", "--no-launch-profile", "--", "--urls", baseUrl, "--Logging:LogLevel:Default=Warning", "--Logging:LogLevel:Microsoft=Warning" })
    appInfo.ArgumentList.Add(argument);
appInfo.Environment["SGPB_FILE"] = dataFile;

Console.WriteLine("Iniciando la aplicación...");
using var app = Process.Start(appInfo)!;
var results = new List<TestResult>();

try
{
    using var http = new HttpClient();
    var ready = false;
    for (var attempt = 0; attempt < 120 && !ready && !app.HasExited; attempt++)
    {
        try { ready = (await http.GetAsync(baseUrl + "/login")).IsSuccessStatusCode; }
        catch (HttpRequestException) { await Task.Delay(1000); }
    }
    if (!ready) throw new Exception("La aplicación no pudo iniciar.");

    // 4. Ejecuta cada caso con un navegador nuevo y sin datos previos.
    foreach (var test in TestCases.All())
    {
        Console.WriteLine($"Ejecutando {test.Id} [{test.Type}] {test.Name}");
        File.Delete(dataFile);
        var timer = Stopwatch.StartNew();
        var error = "";
        IReadOnlyList<string> screenshots = [];

        try
        {
            using var browser = new Browser(baseUrl);
            var context = new SgpbTests.TestContext(browser, screenshotFolder, test.Id, dataFile);
            screenshots = context.Screenshots;
            try
            {
                test.Run(context);
                context.Capture("final");
            }
            catch (Exception ex)
            {
                error = ex.Message;
                try { context.Capture("error"); }
                catch (Exception captureError) { error += " | Sin captura: " + captureError.Message; }
            }
        }
        catch (Exception ex)
        {
            error += " " + ex.Message;
        }

        var passed = error.Length == 0;
        results.Add(new TestResult(test, passed, error, timer.Elapsed.TotalSeconds, screenshots));
        Console.WriteLine(passed ? "  APROBADA" : "  FALLIDA: " + error);
    }
}
finally
{
    if (!app.HasExited) app.Kill(entireProcessTree: true);
}

// 5. Genera el reporte HTML.
var reportPath = Path.Combine(resultFolder, "reporte.html");
Report.Write(reportPath, start, results);
Console.WriteLine($"\nAprobadas: {results.Count(r => r.Passed)} de {results.Count}");
Console.WriteLine("Reporte: " + reportPath);
return results.All(r => r.Passed) ? 0 : 1;
