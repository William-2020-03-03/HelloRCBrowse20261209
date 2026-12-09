import { svgToCanvas, htmlToCanvas, canvasToPng, createPdf } from './pdf-export.js';
const input = document.querySelector('#message');
const buttons = [...document.querySelectorAll('button')];
input.addEventListener('input', () => {
  const message = input.value.trim() || 'Hello World!';
  const svgMessage = document.querySelector('#svg-message');
  svgMessage.textContent = message;
  // Fit longer messages inside the SVG without clipping or injecting markup.
  svgMessage.removeAttribute('textLength');
  svgMessage.removeAttribute('lengthAdjust');
  if (svgMessage.getComputedTextLength() > 560) {
    svgMessage.setAttribute('textLength', '560');
    svgMessage.setAttribute('lengthAdjust', 'spacingAndGlyphs');
  }
  document.querySelector('#html-message').textContent = message;
});
async function exportExample(kind) {
  const status = document.querySelector(`#${kind}-status`);
  const timings = document.querySelector(`#${kind}-timings`);
  const button = document.querySelector(`#export-${kind}`);
  timings.replaceChildren();
  buttons.forEach(item => {
    item.disabled = true;
  });
  input.disabled = true;
  button.setAttribute('aria-busy', 'true');
  status.classList.remove('error');
  status.textContent = '正在生成，请稍候…';
  const start = performance.now();
  const record = (label, time) => {
    const item = document.createElement('li');
    item.textContent = `${label}：${(performance.now() - time).toFixed(1)} ms`;
    timings.appendChild(item);
  };
  try {
    // Ensure the status can paint and browser fonts are ready before capture.
    await new Promise(resolve => requestAnimationFrame(() => setTimeout(resolve, 0)));
    let stage = performance.now();
    await document.fonts.ready;
    record('准备与字体等待', stage);
    stage = performance.now();
    const canvas = kind === 'svg' ? await svgToCanvas(document.querySelector('#svg-preview')) : await htmlToCanvas(document.querySelector('#html-preview'));
    record(kind === 'svg' ? 'SVG → Canvas' : 'HTML → Canvas', stage);
    stage = performance.now();
    const png = canvasToPng(canvas);
    record('Canvas → PNG 编码', stage);
    stage = performance.now();
    const pdf = createPdf(png, canvas, kind === 'svg' ? 'SVG' : 'HTML / html2canvas');
    record('PNG → PDF 组装', stage);
    stage = performance.now();
    await pdf.save(`hello-${kind}.pdf`, { returnPromise: true });
    record('触发 PDF 下载', stage);
    status.textContent = `已生成 hello-${kind}.pdf · 总耗时 ${(performance.now() - start).toFixed(1)} ms`;
  } catch (error) {
    console.error(error);
    status.classList.add('error');
    status.textContent = `导出失败：${error.message || '未知错误'}。可以再次点击重试。`;
  } finally {
    buttons.forEach(item => {
      item.disabled = false;
    });
    input.disabled = false;
    button.removeAttribute('aria-busy');
  }
}
document.querySelector('#export-svg').addEventListener('click', () => exportExample('svg'));
document.querySelector('#export-html').addEventListener('click', () => exportExample('html'));
