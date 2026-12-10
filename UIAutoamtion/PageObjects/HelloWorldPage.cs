using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace HelloWorld.UiTests.PageObjects;

// The page owns element locators and browser interactions. Steps own the assertion.
public sealed class HelloWorldPage
{
    private readonly IWebDriver _driver;
    private readonly string _url;
    private readonly WebDriverWait _wait;
    private readonly By _message = By.Id("hello-message");

    public HelloWorldPage(IWebDriver driver, string url)
    {
        _driver = driver;
        _url = url;
        _wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));
        _wait.PollingInterval = TimeSpan.FromMilliseconds(100);
        _wait.IgnoreExceptionTypes(
            typeof(NoSuchElementException),
            typeof(StaleElementReferenceException));
    }

    public void Open()
    {
        _driver.Navigate().GoToUrl(_url);
    }

    public void WaitUntilReady()
    {
        // Document ready does not guarantee that asynchronously rendered content is visible.
        _wait.Until(driver =>
        {
            return ((IJavaScriptExecutor)driver)
                .ExecuteScript("return document.readyState")
                ?.ToString() == "complete";
        });

        _wait.Until(driver =>
        {
            var element = driver.FindElement(_message);
            return element.Displayed && !string.IsNullOrWhiteSpace(element.Text);
        });
    }

    public string GetMessageText()
    {
        return _driver.FindElement(_message).Text;
    }
}
