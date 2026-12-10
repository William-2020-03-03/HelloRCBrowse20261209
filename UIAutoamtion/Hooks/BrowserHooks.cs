using HelloWorld.UiTests.PageObjects;
using HelloWorld.UiTests.Support;
using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;
using TechTalk.SpecFlow;

namespace HelloWorld.UiTests.Hooks;

[Binding]
public sealed class BrowserHooks
{
    private readonly TestSession _session;

    public BrowserHooks(TestSession session)
    {
        _session = session;
    }

    [BeforeScenario]
    public void StartBrowser()
    {
        var browser = (Environment.GetEnvironmentVariable("UI_BROWSER") ?? "edge").ToLowerInvariant();
        var headless = !string.Equals(
            Environment.GetEnvironmentVariable("UI_HEADLESS"),
            "false",
            StringComparison.OrdinalIgnoreCase);

        // Keep Selenium Manager's driver cache inside the test workspace.
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SE_CACHE_PATH")))
        {
            var cache = Path.Combine(TestContext.CurrentContext.WorkDirectory, ".selenium-cache");
            Directory.CreateDirectory(cache);
            Environment.SetEnvironmentVariable("SE_CACHE_PATH", cache);
        }

        if (browser == "edge")
        {
            var options = new EdgeOptions();
            if (headless)
            {
                options.AddArgument("--headless=new");
            }

            options.AddArgument("--window-size=1100,750");
            _session.Driver = new EdgeDriver(options);
        }
        else if (browser == "chrome")
        {
            var options = new ChromeOptions();
            if (headless)
            {
                options.AddArgument("--headless=new");
            }

            options.AddArgument("--window-size=1100,750");
            _session.Driver = new ChromeDriver(options);
        }
        else
        {
            throw new ArgumentException("UI_BROWSER 仅支持 edge 或 chrome。");
        }

        _session.Driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(15);
        var pagePath = Path.Combine(
            TestContext.CurrentContext.TestDirectory,
            "TestPage",
            "index.html");
        _session.Page = new HelloWorldPage(_session.Driver, new Uri(pagePath).AbsoluteUri);
    }

    [AfterScenario]
    public void StopBrowser()
    {
        if (_session.Driver is null)
        {
            return;
        }

        try
        {
            _session.Driver.Quit();
        }
        finally
        {
            _session.Driver.Dispose();
        }
    }
}
