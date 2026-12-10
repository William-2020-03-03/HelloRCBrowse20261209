# Hello World UI Automation

一个独立的 SpecFlow + Selenium WebDriver + Page Object 入门示例。测试打开本地 HTML，等待页面就绪及 Hello World 元素可见，再用 NUnit 比较文字。无需启动现有 client、server 或 PostgreSQL。

目录名按本次约定保留为 `UIAutoamtion`。

## 架构图

![UI 自动化架构](../doc/ui-automation-architecture.png)

图中为当前学习示例；真实项目的相同分层使用 SpecRun 执行测试。

## 运行

需要 .NET 8 SDK 或更高版本及 .NET 8 Runtime，安装 Microsoft Edge（默认）或 Chrome。Visual Studio 用户可以直接打开 `HelloWorld.UiTests.csproj`，通过“测试资源管理器”运行。

命令行运行：

```powershell
cd C:\APACLexisPlus\RCBrowse.RCCustomisation\HelloRCBrowse20261209\UIAutoamtion
dotnet restore
dotnet build --no-restore
dotnet test --no-build --logger "console;verbosity=normal"
```

预期有 1 个测试通过。第一次 Selenium Manager 可能需要联网获取与本机浏览器匹配的驱动；这与 NuGet restore 下载 .NET 依赖是两件事。若公司网络阻止驱动下载，可安装匹配的官方驱动并放入 PATH 后重试；不要随机下载未知来源的驱动。

默认使用 headless Edge：有真实浏览器执行，但不显示窗口。想看到浏览器，先在运行测试的终端设置：

```powershell
$env:UI_HEADLESS = 'false'
dotnet test --no-build --logger "console;verbosity=normal"
```

浏览器完成测试后会自动关闭。Visual Studio 的测试不会读取另一个终端新设置的环境变量；如果从 VS 运行并想看到窗口，可以在 `BrowserHooks.cs` 中临时把 headless 设为 false。

如果需要改用已安装的 Chrome：

```powershell
$env:UI_BROWSER = 'chrome'
dotnet test --no-build
```

恢复默认设置：

```powershell
Remove-Item Env:UI_BROWSER -ErrorAction SilentlyContinue
Remove-Item Env:UI_HEADLESS -ErrorAction SilentlyContinue
```

## 用例执行顺序

```text
SpecFlow 读取 Features/HelloWorld.feature
  → BeforeScenario：创建 Selenium WebDriver 和 Page Object
  → Given：浏览器打开 TestPage/index.html
  → When：等待 document.readyState == complete
          再等待 #hello-message 可见且文字不为空
  → Then：NUnit 比较实际文字与 "Hello World"
  → AfterScenario：退出并释放浏览器
```

页面会在 load 事件后延迟 600ms 才展示 Hello World。这是页面模拟异步内容，并非测试固定等待。测试不使用 Thread.Sleep，而是每 100ms 检查条件，条件满足就继续；每个显式等待最多 10 秒。

`document.readyState == complete` 只表示文档加载阶段完成，并不保证业务异步内容已经显示，所以还要等待目标元素。

## 文件职责

| 文件 | 职责 |
| --- | --- |
| `Features/HelloWorld.feature` | Given / When / Then 业务描述和预期文字 |
| `Steps/HelloWorldSteps.cs` | 步骤绑定，调用 Page Object 并断言 |
| `PageObjects/HelloWorldPage.cs` | 封装元素定位、打开页面、等待和读取文字 |
| `Hooks/BrowserHooks.cs` | 测试前启动浏览器，测试后关闭 |
| `Support/TestSession.cs` | 同一场景的 Hooks 和 Steps 共享浏览器及页面对象 |
| `TestPage/index.html` | 被测试的最小页面，复制到测试输出目录 |

Page Object 不写业务断言；Steps 不重复写 CSS Selector。SpecFlow 通过场景级构造函数注入共享 TestSession，避免全局静态 Driver。

## 自己做一次失败实验

1. 在 `.feature` 中把预期 `"Hello World"` 改成 `"Hello PostgreSQL"`。
2. 重新执行 `dotnet test`（这次不要用 `--no-build`，因为 Feature 改了需要重新生成测试代码）。
3. 等待仍成功，但断言应失败，并显示期望值与实际值。
4. 改回 `"Hello World"`，再次执行 `dotnet test`，应恢复通过。

还可以临时删除页面的 `message.hidden = false;`，重新构建测试应在元素等待阶段超时，说明“页面加载完”和“目标元素可见”是两个检查。实验后恢复代码。

## 与真实项目的关系

真实项目使用 SpecFlow 2、Selenium 3、SpecRun 和内部 Core 框架。本例使用 SpecFlow 3.9、Selenium 4、NUnit 和 .NET 8，保留 Feature → Steps → Page Object 的结构，省略内部包、账号、环境配置和 CI。

SpecFlow 已停止维护，本例按学习既有项目的目的保留该技术；新的正式项目可另行评估其后继方案。[SpecFlow NuGet 状态](https://www.nuget.org/packages/SpecFlow.NUnit/3.9.74/)

Selenium Manager 用于管理浏览器驱动，不是测试执行器。SpecFlow 生成场景测试，NUnit 执行断言，`dotnet test` 通过测试适配器发现和运行它们。
