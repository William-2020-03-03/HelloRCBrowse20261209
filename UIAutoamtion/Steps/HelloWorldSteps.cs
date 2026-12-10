using HelloWorld.UiTests.Support;
using NUnit.Framework;
using TechTalk.SpecFlow;

namespace HelloWorld.UiTests.Steps;

[Binding]
public sealed class HelloWorldSteps
{
    private readonly TestSession _session;

    public HelloWorldSteps(TestSession session)
    {
        _session = session;
    }

    [Given(@"the local Hello World page is open")]
    public void GivenTheLocalHelloWorldPageIsOpen()
    {
        _session.Page.Open();
    }

    [When(@"I wait for the page and message to be ready")]
    public void WhenIWaitForThePageAndMessageToBeReady()
    {
        _session.Page.WaitUntilReady();
    }

    [Then(@"the message should be ""([^""]*)""")]
    public void ThenTheMessageShouldBe(string expected)
    {
        var actual = _session.Page.GetMessageText();
        Assert.That(
            actual,
            Is.EqualTo(expected),
            "页面文字应与 Feature 中声明的预期文字一致。");
    }
}
