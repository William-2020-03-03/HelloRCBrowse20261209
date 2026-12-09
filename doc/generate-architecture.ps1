Add-Type -AssemblyName System.Drawing
$diagramWidth = 1600
$diagramHeight = 1430
$bitmap = [System.Drawing.Bitmap]::new($diagramWidth, $diagramHeight)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$graphics.Clear([System.Drawing.ColorTranslator]::FromHtml('#f6f8f5'))
$svg = [System.Collections.Generic.List[string]]::new()
$svg.Add('<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="1430" viewBox="0 0 1600 1430" role="img" aria-labelledby="title desc">')
$svg.Add('<title id="title">Hello RC Browse PDF 导出架构</title>')
$svg.Add('<desc id="desc">静态服务器提供资源。SVG 经 Image，HTML 经 html2canvas，分别绘制到 Canvas，再编码 PNG，由 jsPDF 组装 PDF 并下载。没有业务后端。</desc>')
$svg.Add('<rect width="1600" height="1430" fill="#f6f8f5"/>')

function Add-Label([float]$x, [float]$y, [string]$value, [int]$size = 25, [string]$color = '#243b31', [bool]$center = $true) {
    $font = [System.Drawing.Font]::new('Microsoft YaHei', $size, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
    $brush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml($color))
    $extent = $graphics.MeasureString($value, $font)
    $left = if ($center) { $x - $extent.Width / 2 } else { $x }
    $graphics.DrawString($value, $font, $brush, $left, $y - $extent.Height / 2)
    $anchor = if ($center) { 'middle' } else { 'start' }
    $escaped = [System.Security.SecurityElement]::Escape($value)
    $svg.Add("<text x=`"$x`" y=`"$y`" fill=`"$color`" font-family=`"Microsoft YaHei, sans-serif`" font-size=`"$size`" text-anchor=`"$anchor`" dominant-baseline=`"central`">$escaped</text>")
    $font.Dispose()
    $brush.Dispose()
}

function Add-Box([int]$x, [int]$y, [int]$width, [int]$height, [string]$title, [string]$detail = '', [string]$fill = '#e9f3ed', [string]$stroke = '#aec9b8') {
    $brush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml($fill))
    $pen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml($stroke), 2)
    $graphics.FillRectangle($brush, $x, $y, $width, $height)
    $graphics.DrawRectangle($pen, $x, $y, $width, $height)
    $svg.Add("<rect x=`"$x`" y=`"$y`" width=`"$width`" height=`"$height`" rx=`"12`" fill=`"$fill`" stroke=`"$stroke`" stroke-width=`"2`"/>")
    if ($title) { Add-Label ($x + $width / 2) ($y + $height / 2 - 17) $title 28 }
    if ($detail) { Add-Label ($x + $width / 2) ($y + $height / 2 + 24) $detail 20 '#64746b' }
    $brush.Dispose()
    $pen.Dispose()
}

function Add-Arrow([int[]]$coordinates, [string]$color = '#789185') {
    $points = [System.Collections.Generic.List[System.Drawing.PointF]]::new()
    $pairs = [System.Collections.Generic.List[string]]::new()
    for ($i = 0; $i -lt $coordinates.Length; $i += 2) { $points.Add([System.Drawing.PointF]::new($coordinates[$i], $coordinates[$i + 1])); $pairs.Add("$($coordinates[$i]),$($coordinates[$i + 1])") }
    $pen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml($color), 3)
    $pen.CustomEndCap = [System.Drawing.Drawing2D.AdjustableArrowCap]::new(4, 5)
    $graphics.DrawLines($pen, $points.ToArray())
    $svg.Add("<polyline points=`"$($pairs -join ' ')`" fill=`"none`" stroke=`"$color`" stroke-width=`"3`" marker-end=`"url(#arrow)`"/>")
    $pen.Dispose()
}

try {
    $svg.Add('<defs><marker id="arrow" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto"><path d="M0 0 L10 5 L0 10 Z" fill="#789185"/></marker></defs>')
    Add-Label 80 60 'Hello RC Browse · PDF 导出架构' 44 '#243b31' $false
    Add-Label 80 108 '当前 Hello World 示例 / 两条浏览器端转换路径' 23 '#697c70' $false
    Add-Box 40 305 1520 995 '' '' '#ffffff' '#cdd9ce'
    Add-Box 260 150 1080 90 'client/dev-server.mjs · localhost:4309' '只提供 HTML、CSS、JavaScript 和本地依赖；不生成 PDF' '#eef1ec' '#c7d1c6'
    Add-Arrow @(800,240,800,320)
    Add-Label 1040 279 'HTTP 加载静态资源' 20 '#697c70'
    Add-Label 80 342 '浏览器：全部 PDF 转换都在这里执行' 25 '#243b31' $false
    Add-Box 440 380 720 85 'index.html + src/main.js' '编辑文案 → 点击导出按钮 → 等待字体 → 分阶段计时'
    Add-Arrow @(620,465,620,490,420,490,420,520)
    Add-Arrow @(980,465,980,490,1180,490,1180,520) '#9683aa'
    Add-Box 120 520 600 90 'SVG 图表源' 'svgToCanvas：克隆 SVG，序列化为字符串'
    Add-Box 880 520 600 90 'HTML / CSS 内容源' 'htmlToCanvas：读取页面上的预览元素' '#f2edf7' '#d0bfdf'
    Add-Arrow @(420,610,420,645)
    Add-Arrow @(1180,610,1180,645) '#9683aa'
    Add-Box 120 645 600 90 'Blob URL → 浏览器 Image' 'Image 加载 SVG；此时不是 PNG 文件'
    Add-Box 880 645 600 90 'html2canvas' '解析 DOM 和样式，重绘为像素' '#f2edf7' '#d0bfdf'
    Add-Arrow @(420,735,420,770)
    Add-Arrow @(1180,735,1180,770) '#9683aa'
    Add-Box 120 770 600 85 'Canvas 2D · drawImage()' '2 倍栅格化；随后释放 Blob URL'
    Add-Box 880 770 600 85 'Canvas · scale: 2' '得到 HTML 预览的像素画布' '#f2edf7' '#d0bfdf'
    Add-Arrow @(420,855,420,882,800,882,800,915)
    Add-Arrow @(1180,855,1180,882,800,882) '#9683aa'
    Add-Box 440 915 720 80 'canvasToPng() → PNG Data URL' "canvas.toDataURL('image/png')；Base64 编码数据"
    Add-Arrow @(800,995,800,1025)
    Add-Box 440 1025 720 90 'createPdf() → jsPDF' 'A4 排版 + addImage(PNG) + 原生标题 / 页脚'
    Add-Arrow @(800,1115,800,1145)
    Add-Box 440 1145 720 90 '触发浏览器下载' 'hello-svg.pdf 或 hello-html.pdf' '#e0eee5' '#9fbea9'
    Add-Label 800 1265 '导出期间禁用编辑与重复点击；失败提示；finally 恢复交互' 20 '#697c70'
    Add-Label 800 1345 '两条路径最终都是 PNG 位图；PDF 中的图表不保留 SVG 矢量。' 23
    Add-Label 800 1388 'server/ 业务后端与数据库尚未实现，后续独立添加。' 20 '#697c70'
    $svg.Add('</svg>')
    $bitmap.Save((Join-Path $PSScriptRoot 'architecture.png'), [System.Drawing.Imaging.ImageFormat]::Png)
    [System.IO.File]::WriteAllLines((Join-Path $PSScriptRoot 'architecture.svg'), $svg, [System.Text.UTF8Encoding]::new($false))
} finally {
    $graphics.Dispose()
    $bitmap.Dispose()
}
