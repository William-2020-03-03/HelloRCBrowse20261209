using HelloWorld.UiTests.PageObjects;
using OpenQA.Selenium;

namespace HelloWorld.UiTests.Support;

// SpecFlow shares this object between Hooks and Steps within one scenario.
public sealed class TestSession
{
    public IWebDriver Driver
    {
        get;
        set;
    } = null!;

    public HelloWorldPage Page
    {
        get;
        set;
    } = null!;
}
