// Both paths use the same raster scale and PDF layout for easier comparison.
export const RASTER_SCALE = 2;
export async function svgToCanvas(svgElement) {
  const source = svgElement.cloneNode(true);
  const { width, height } = source.viewBox.baseVal;
  const svgText = new XMLSerializer().serializeToString(source);
  const blob = new Blob([svgText], { type: 'image/svg+xml;charset=utf-8' });
  const objectUrl = URL.createObjectURL(blob);
  try {
    const image = new Image();
    await new Promise((resolve, reject) => {
      image.onload = resolve;
      image.onerror = () => reject(new Error('SVG 图片加载失败'));
      image.src = objectUrl;
    });
    const canvas = document.createElement('canvas');
    canvas.width = Math.round(width * RASTER_SCALE);
    canvas.height = Math.round(height * RASTER_SCALE);
    const context = canvas.getContext('2d');
    if (!context) throw new Error('浏览器不支持 Canvas 2D');
    context.scale(RASTER_SCALE, RASTER_SCALE);
    context.fillStyle = '#ffffff';
    context.fillRect(0, 0, width, height);
    context.drawImage(image, 0, 0, width, height);
    return canvas;
  } finally {
    URL.revokeObjectURL(objectUrl);
  }
}
export async function htmlToCanvas(htmlElement) {
  if (!window.html2canvas) throw new Error('html2canvas 未加载，请检查 npm install 和网络面板');
  // The caller locks editing while capturing so the source stays consistent.
  return window.html2canvas(htmlElement, { scale: RASTER_SCALE, backgroundColor: '#ffffff', useCORS: true, logging: false, });
}
export function canvasToPng(canvas) {
  return canvas.toDataURL('image/png');
}
export function createPdf(png, canvas, sourceName) {
  if (!window.jspdf?.jsPDF) throw new Error('jsPDF 未加载，请先运行 npm install');
  const pdf = new window.jspdf.jsPDF({ unit: 'mm', format: 'a4', orientation: 'portrait' });
  const pageWidth = pdf.internal.pageSize.getWidth();
  const pageHeight = pdf.internal.pageSize.getHeight();
  const margin = 18;
  const width = pageWidth - margin * 2;
  const height = width * canvas.height / canvas.width;
  pdf.setProperties({ title: `Hello World - ${sourceName}`, subject: 'RC Browse PDF learning demo' });
  pdf.setFont('helvetica', 'bold');
  pdf.setFontSize(20);
  pdf.text('Hello, PDF.', margin, 28);
  pdf.setFont('helvetica', 'normal');
  pdf.setFontSize(10);
  pdf.text(`${sourceName} > Canvas > PNG > PDF`, margin, 39);
  pdf.addImage(png, 'PNG', margin, 50, width, height, undefined, 'FAST');
  pdf.setTextColor(100);
  pdf.text(`Raster image: ${canvas.width} x ${canvas.height} px | Scale: ${RASTER_SCALE}x`, margin, 50 + height + 12);
  pdf.text('Browser-side demo | 1 / 1', margin, pageHeight - margin);
  return pdf;
}
