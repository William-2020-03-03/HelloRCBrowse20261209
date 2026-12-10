# Hello World UI Automation

用 SpecFlow + Selenium + Page Object 测试现有 PDF 页面：http://localhost:4309 。这个 client 是原生 HTML/JavaScript 页面；UI 测试方式与 Angular 页面相同。

默认显示 Edge 浏览器，不需要 runsettings。目录名按约定保留为 `UIAutoamtion`。

## 1. 先启动 client 页面

在终端执行：

```powershell
cd C:\APACLexisPlus\RCBrowse.RCCustomisation\HelloRCBrowse20261209\client
npm install
npm start
```

如果依赖已安装，可以跳过 npm install。用浏览器确认 http://localhost:4309 正常显示 PDF 示例页面，保持终端运行。

## 2. 用 Visual Studio 运行测试

1. 打开 `UIAutoamtion/HelloWorld.UiTests.csproj`，生成项目。
2. 如果之前选过 `visible.runsettings`，在“测试 → 配置运行设置”中取消该选择。现在无需选择任何 runsettings。
3. 打开“测试 → 测试资源管理器”，找到 `DisplayHelloWorldAfterThePageIsReady`。
4. 右键测试选择“运行”。Selenium 会打开一个新的 Edge 窗口，访问 localhost:4309。
5. 等待页面加载完成，再等待 HTML 预览区的 `#html-message` 可见且有文字，最后比较是否为 `Hello World!`。
6. 测试结束后自动关闭它创建的浏览器，不会关闭你自己打开的浏览器，也不会停止 client 服务。

不需要启动 server 或 PostgreSQL，也不需要修改 client 页面。

## 3. 想慢慢观察：用断点调试

在 `Steps/HelloWorldSteps.cs` 的下面三处按 F9 加断点：

```csharp
_session.Page.Open();
_session.Page.WaitUntilReady();
Assert.That(
```

在测试资源管理器中右键测试，选择“调试”。用 F10 执行当前语句，用 F5 继续到下一个断点。

- 打开页面后，可以看到与自己浏览器相同的 PDF 页面。
- 等待结束后，停在 Assert.That 处，浏览器仍保持打开。
- 查看局部变量 actual 和 expected，它们都应为 `Hello World!`（带感叹号）。
- 最后按 F5，完成测试并关闭自动化浏览器。

浏览器中的 JavaScript 在 C# 断点暂停时仍可能继续运行。当前页面的 Hello World 文案直接显示，等待不一定会花很长时间；测试没有人为添加固定延时。

## 结构

![UI 自动化架构](../doc/ui-automation-architecture.png)

```text
Feature：描述打开页面、等待和预期文字
  → Steps：绑定 Given / When / Then，执行断言
  → Page Object：封装 URL 导航、定位、显式等待和取文字
  → Selenium WebDriver：控制 Edge / Chrome
  → http://localhost:4309：client 的 PDF 页面
```

Hooks 在测试前创建浏览器，结束后关闭；TestSession 在一个场景内共享 Driver 和 Page Object。NUnit 执行 SpecFlow 生成的测试并比较结果。真实项目的同类分层由 SpecRun 执行。

等待分两步：document.readyState 为 complete，再确认 #html-message 可见且文字非空。每个显式等待最多 10 秒，每 100ms 轮询；等待就绪不等于断言文字正确，文字比较由 Then 步骤单独完成。

## 命令行方式（可选）

需要 .NET 8 Runtime 和 .NET 8 或更新的 SDK，安装 Edge（默认）或 Chrome。

```powershell
cd C:\APACLexisPlus\RCBrowse.RCCustomisation\HelloRCBrowse20261209\UIAutoamtion
dotnet restore
dotnet test
```

第一次 Selenium Manager 可能联网下载匹配浏览器的驱动。SpecFlow 3.9 已停止维护，本例用于学习既有项目的 BDD 写法。[NuGet 状态](https://www.nuget.org/packages/SpecFlow.NUnit/3.9.74/)

可选环境变量，仅在需要时设置：

| 变量 | 默认值 | 用途 |
| --- | --- | --- |
| UI_BROWSER | edge | 也可使用已安装的 chrome |
| UI_HEADLESS | 未设置，显示窗口 | true 表示后台运行浏览器 |
| UI_BASE_URL | http://localhost:4309 | client 改端口时使用 |

Visual Studio 运行不需要设置这些变量。命令行后台执行的例子：

```powershell
$env:UI_HEADLESS = 'true'
dotnet test
Remove-Item Env:UI_HEADLESS
```

## 验证断言失败

把 Feature 中预期的 `Hello World!` 暂时改成 `Hello PostgreSQL`，重新生成并运行测试，应出现文字不匹配错误；改回后重新生成应通过。测试不点击 PDF 导出按钮，也不修改页面输入框或下载文件。
