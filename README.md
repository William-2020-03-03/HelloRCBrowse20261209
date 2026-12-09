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
└── server/                 后续后端项目的预留位置，暂未创建
```

## 启动前端

```powershell
cd C:\APACLexisPlus\RCBrowse.RCCustomisation\HelloRCBrowse20261209\client
npm install
npm run check
npm start
```

打开 http://localhost:4309 。当前无需 build。已有依赖随目录一起迁移，无需因这次整理重新安装。

PDF 导出全部在浏览器执行，包含 SVG 和 html2canvas 两条路径。后端项目暂未实现，后续可在仓库根目录新增独立的 `server` 文件夹。
