using System.Net;
using System.Text;

namespace SgpbTests;

public record TestResult(TestCase Test, bool Passed, string Error, double Seconds, IReadOnlyList<string> Screenshots);

public static class Report
{
    public static void Write(string path, DateTime start, IReadOnlyList<TestResult> results)
    {
        static string E(string text) => WebUtility.HtmlEncode(text);
        var passed = results.Count(r => r.Passed);
        var html = new StringBuilder($$"""
            <!doctype html>
            <html lang="es"><head><meta charset="utf-8"><title>Reporte de pruebas</title>
            <style>
              body{font-family:Arial,sans-serif;margin:30px;background:#f3f5f8}
              section{background:#fff;padding:16px;margin:14px 0;border-radius:8px;border-left:8px solid #1a7f37}
              section.fail{border-left-color:#c62828}
              img{width:320px;margin:6px;border:1px solid #ccc}
              pre{white-space:pre-wrap;color:#c62828}
            </style></head><body>
            <h1>Reporte de pruebas automatizadas - SGPB (BiblioPrest)</h1>
            <p>Fecha: {{start:dd/MM/yyyy HH:mm:ss}}</p>
            <h2>Total: {{results.Count}} | Aprobadas: {{passed}} | Fallidas: {{results.Count - passed}}</h2>
            """);

        foreach (var r in results)
        {
            html.Append($"<section class=\"{(r.Passed ? "pass" : "fail")}\">");
            html.Append($"<h3>{r.Test.Id} - {E(r.Test.Name)}: {(r.Passed ? "APROBADA" : "FALLIDA")}</h3>");
            html.Append($"<p>{E(r.Test.Story)} | {E(r.Test.Type)} | {r.Seconds:0.0} s</p>");
            if (!r.Passed) html.Append($"<pre>{E(r.Error)}</pre>");
            foreach (var image in r.Screenshots)
            {
                var source = "capturas/" + Uri.EscapeDataString(image);
                html.Append($"<a href=\"{source}\"><img src=\"{source}\" alt=\"{E(image)}\"></a>");
            }
            html.Append("</section>");
        }

        html.Append("</body></html>");
        File.WriteAllText(path, html.ToString(), Encoding.UTF8);
    }
}
