# Hello RC Browse — PDF 导出入门

独立前端练习，用同一段 Hello World 演示两条 PDF 导出路径。使用原生 JavaScript，便于专注阅读转换代码；没有 Angular 或业务后端。`dev-server.mjs` 只是本地静态文件服务器。

## 运行

需要 Node.js 18 或更高版本。在 `client` 目录执行：

```powershell
npm install
npm start
```

打开 http://localhost:4309 。不要双击 HTML 使用 `file://` 打开。

端口被占用时：

```powershell
$env:PORT = '4310'
npm start
```

## 两个按钮

1. **导出 SVG PDF**：序列化 SVG → Blob URL → 浏览器 Image → Canvas → PNG Data URL → jsPDF → `hello-svg.pdf`。
2. **导出 HTML PDF**：HTML/CSS → html2canvas → Canvas → PNG Data URL → jsPDF → `hello-html.pdf`。

两条路径都在浏览器中执行，无上传请求。依赖从本地 node_modules 提供，不需要 CDN。

SVG 路径没有调用 html2canvas。SVG 最终仍转为位图，PDF 中的图片内容不可选中文字；PDF 标题和说明是 jsPDF 原生文本，可以选中。Base64 只是 PNG 的数据编码方式，不是另一种图片格式。

## 读代码顺序

- `index.html`：SVG 和 HTML 两个预览源。
- `src/pdf-export.js`：`svgToCanvas`、`htmlToCanvas`、`canvasToPng`、`createPdf`，两条路径在 PNG 后汇合。
- `src/main.js`：按钮事件、阶段计时、下载、失败提示和防重复点击。
- `dev-server.mjs`：只提供白名单静态资源，不做 PDF 转换。

SVG 和 HTML 均采用 2 倍栅格化。页面显示每个阶段的本机耗时，但两种源的布局、物理像素数可能不同，也存在字体、JIT 和首次加载开销，因此不能仅凭这两个例子得出严格的速度倍数结论。总耗时只计到下载触发完成，不包含用户保存文件时间。

## 手动验证

1. 分别点击两个导出按钮，确认下载对应名称的 PDF。
2. PDF 应为 A4 单页，包含标题、路径说明、Hello World 图片和页脚。
3. 输入「你好，世界！」再次导出，确认图片里的中文正常显示。
4. 导出期间输入框及两个按钮禁用，结束后恢复。
5. 比较渲染和 PNG 编码阶段耗时，理解两条路径的差异。

`npm run check` 执行 JavaScript 语法检查。这里不包含批量编辑、Dapper、PostgreSQL 或锁机制示例；后端项目留待后续实现。
