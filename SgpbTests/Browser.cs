using System.Diagnostics;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;

namespace SgpbTests;

// Acciones reutilizables sobre el navegador.
public sealed class Browser : IDisposable
{
    private readonly IWebDriver _driver;
    private readonly string _baseUrl;
    private readonly int _pause;

    public Browser(string baseUrl)
    {
        _baseUrl = baseUrl;
        _pause = int.TryParse(Environment.GetEnvironmentVariable("PAUSA_MS"), out var ms) ? ms : 500;
        var headless = Environment.GetEnvironmentVariable("HEADLESS") == "1";

        if (Environment.GetEnvironmentVariable("BROWSER")?.ToLower() == "edge")
        {
            var options = new EdgeOptions();
            options.AddArgument("--window-size=1200,900");
            if (headless) options.AddArgument("--headless=new");
            _driver = new EdgeDriver(options);
        }
        else
        {
            var options = new ChromeOptions();
            options.AddArgument("--window-size=1200,900");
            if (headless) options.AddArgument("--headless=new");
            // Evita los avisos de contraseñas de Chrome durante las pruebas.
            options.AddUserProfilePreference("credentials_enable_service", false);
            options.AddUserProfilePreference("profile.password_manager_leak_detection", false);
            _driver = new ChromeDriver(options);
        }
    }

    public void Open(string path)
    {
        _driver.Navigate().GoToUrl(_baseUrl + path);
        Pause();
    }

    public void Type(string id, string text)
    {
        var field = Find(By.Id(id));
        field.Clear();
        field.SendKeys(text);
    }

    // Hace clic y espera a que cargue la página siguiente.
    public void Click(By by)
    {
        var oldPage = _driver.FindElement(By.TagName("html"));
        Find(by).Click();
        WaitUntil(() =>
        {
            try { _ = oldPage.TagName; return false; }
            catch (WebDriverException) { return true; } // elemento obsoleto o página cambiando
        }, "la página no cambió");
        WaitUntil(() => Equals(((IJavaScriptExecutor)_driver)
            .ExecuteScript("return document.readyState"), "complete"), "la página no terminó de cargar");
        Pause();
    }

    public void Click(string id) => Click(By.Id(id));

    public string Text(string id) => Find(By.Id(id)).Text;

    public string Value(string id) => Find(By.Id(id)).GetDomProperty("value") ?? "";

    public bool Exists(By by) => _driver.FindElements(by).Count > 0;

    // Las filas de las tablas se identifican con un atributo data-* (data-title, data-code, data-book).
    public static By Row(string attribute, string value) => By.XPath($"//tr[@data-{attribute}='{value}']");

    public bool RowExists(string attribute, string value) => Exists(Row(attribute, value));

    private static string ClassTest(string cssClass) =>
        $"contains(concat(' ',normalize-space(@class),' '),' {cssClass} ')";

    public string Cell(string attribute, string value, string column) =>
        Find(By.XPath($"//tr[@data-{attribute}='{value}']//*[{ClassTest(column)}]")).Text;

    // Hace clic en un enlace de la fila (edit, delete, return).
    public void ClickInRow(string attribute, string value, string action) =>
        Click(By.XPath($"//tr[@data-{attribute}='{value}']//*[{ClassTest(action)}]"));

    // Elige la opción de una lista desplegable cuyo texto contiene el fragmento indicado.
    public void Select(string id, string textPart)
    {
        var chosen = ((IJavaScriptExecutor)_driver).ExecuteScript(
            "var s=document.getElementById(arguments[0]);" +
            "for(var i=0;i<s.options.length;i++){if(s.options[i].text.indexOf(arguments[1])>=0){s.selectedIndex=i;return true;}}" +
            "return false;", id, textPart);
        if (!Equals(chosen, true)) throw new Exception($"No existe la opción '{textPart}' en la lista '{id}'.");
    }

    public string CurrentUrl => _driver.Url;

    public void Screenshot(string path) =>
        ((ITakesScreenshot)_driver).GetScreenshot().SaveAsFile(path);

    private IWebElement Find(By by)
    {
        IWebElement? element = null;
        WaitUntil(() =>
        {
            try { element = _driver.FindElements(by).FirstOrDefault(); }
            catch (WebDriverException) { return false; } // la página aún está cambiando
            return element is not null;
        }, $"no se encontró el elemento {by}");
        return element!;
    }

    private static void WaitUntil(Func<bool> condition, string failure)
    {
        var timer = Stopwatch.StartNew();
        while (!condition())
        {
            if (timer.Elapsed > TimeSpan.FromSeconds(10))
                throw new TimeoutException("Tiempo agotado: " + failure);
            Thread.Sleep(100);
        }
    }

    private void Pause() => Thread.Sleep(_pause);

    public void Dispose() => _driver.Quit();
}
