# Hello RC Browse

学习示例按前后端目录组织。

```text
HelloRCBrowse20261209/
├── client/                 PDF 导出前端示例
│   ├── src/                JavaScript 和 CSS
│   ├── index.html
│   ├── dev-server.mjs      仅供前端开发的静态文件服务器
│   ├── package.json
│   └── README.md           PDF 导出原理和测试说明
├── doc/                    架构图 PNG
├── 简历项目经历.txt         真实项目 PDF 导出经历，中英文参考
├── server/                 Dapper + Npgsql + PostgreSQL 批量编辑与锁实验
└── UIAutoamtion/            SpecFlow + Selenium + Page Object 入门示例
```

## 启动前端

```powershell
cd C:\APACLexisPlus\RCBrowse.RCCustomisation\HelloRCBrowse20261209\client
npm install
npm run check
npm start
```

打开 http://localhost:4309 。当前无需 build。已有依赖随目录一起迁移，无需因这次整理重新安装。

PDF 导出全部在浏览器执行，包含 SVG 和 html2canvas 两条路径。`server` 是独立的数据库学习 API，前端示例暂不调用它。

## 启动后端

需要 .NET 10 SDK 和 PostgreSQL。在 `server` 目录可选用 Docker 启动学习数据库，再启动 API：

```powershell
cd C:\APACLexisPlus\RCBrowse.RCCustomisation\HelloRCBrowse20261209\server
docker compose up -d --wait
dotnet restore
dotnet build --no-restore
dotnet run --no-build
```

API 默认 http://localhost:5309 。已安装 PostgreSQL 时可以跳过 Docker，配置连接字符串即可。

[后端启动、乐观锁/悲观锁测试说明](server/README.md) · [HTTP 请求](server/requests.http) · [API 测试脚本](server/test-api.ps1)

## UI 自动化示例

先启动 `client`，再由 Selenium 打开 `http://localhost:4309`，等待 HTML 预览中的 `Hello World!` 显示并比较文字。默认显示 Edge，无需配置 runsettings，也不需要 server 或数据库。

```powershell
cd C:\APACLexisPlus\RCBrowse.RCCustomisation\HelloRCBrowse20261209\UIAutoamtion
dotnet restore
dotnet test
```

[UI 自动化结构、运行及失败实验说明](UIAutoamtion/README.md)

![UI 自动化示例架构](doc/ui-automation-architecture.png)

本图描述本仓库的 Hello World 测试结构；真实项目使用 SpecRun，本示例使用 NUnit 执行。

## PDF 架构图

![PDF 导出示例架构](doc/architecture.png)

[查看 PNG](doc/architecture.png) · [简历项目经历](简历项目经历.txt)

本图仅描述 PDF 前端示例：`dev-server.mjs` 仅提供静态文件，两个 PDF 均由浏览器生成。两条路径最终都将内容栅格化为 PNG，再嵌入 PDF，不保留 SVG 矢量。图中的后端尚未实现说明是绘图当时的状态；现已新增独立的 `server` 学习 API，其结构见后端 README。
