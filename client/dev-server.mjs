import http from 'node:http';
import { readFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
// Development static server only. All PDF generation happens in the browser.
const routes = new Map([ ['/', ['index.html', 'text/html; charset=utf-8']], ['/src/main.js', ['src/main.js', 'text/javascript; charset=utf-8']], ['/src/pdf-export.js', ['src/pdf-export.js', 'text/javascript; charset=utf-8']], ['/src/styles.css', ['src/styles.css', 'text/css; charset=utf-8']], ['/vendor/html2canvas.js', ['node_modules/html2canvas/dist/html2canvas.min.js', 'text/javascript; charset=utf-8']], ['/vendor/jspdf.js', ['node_modules/jspdf/dist/jspdf.umd.min.js', 'text/javascript; charset=utf-8']], ]);
const port = Number(process.env.PORT || 4309);
const server = http.createServer(async (req, res) => {
  const route = routes.get(new URL(req.url, 'http://localhost').pathname);
  if (!route || !['GET', 'HEAD'].includes(req.method)) {
    res.writeHead(404).end('Not found');
    return;
  }
  try {
    const content = await readFile(new URL(route[0], import.meta.url));
    res.writeHead(200, { 'Content-Type': route[1], 'Cache-Control': 'no-store' });
    res.end(req.method === 'HEAD' ? undefined : content);
  } catch (error) {
    console.error(`Cannot serve ${route[0]}: ${error.message}`);
    res.writeHead(500).end('Cannot load file. Run npm install first.');
  }
});
server.on('error', error => {
  console.error(error.message);
  process.exitCode = 1;
});
server.listen(port, '127.0.0.1', () => {
  console.log(`PDF demo: http://localhost:${port}`);
  console.log(`Project: ${fileURLToPath(new URL('.', import.meta.url))}`);
});
