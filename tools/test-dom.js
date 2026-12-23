#!/usr/bin/env node
// 界面自检：HTA 里 JS 引用的每个元素 id 都得真在 body 里，onclick 里点名的函数都得真被定义。
// 1.2.0 就是这么翻车的：重排界面时漏了 <input id="skill">，getOpts() 抛异常，
// init() 在 updatePreview() 处半路停摆，界面看着像「什么都没发生」。这类问题静态就能查出来。
//
//   node tools/test-dom.js

const fs = require('fs');
const path = require('path');

const file = process.argv[2] || path.join(__dirname, '..', 'quick-quake.hta');
const src = fs.readFileSync(file, 'utf8');

// <head> 里还有一个同样写法的 JScript 小脚本（启动时藏窗口用），
// 所以脚本起点要从 <body> 之后找，否则 markers 之前的界面全被当成 JS 切掉。
const bodyAt = src.indexOf('<body');
const jsStart = src.indexOf('<script language="JScript">', bodyAt < 0 ? 0 : bodyAt);
const jsEnd = src.lastIndexOf('</script>');
const js = src.slice(jsStart, jsEnd);
const html = src.slice(0, jsStart);

const fail = [];

// 1) HTML 里的 id
const ids = new Set();
for (const m of html.matchAll(/\bid="([^"]+)"/g)) ids.add(m[1]);

// 2) JS 里 $(...) / getElementById(...) 引用的 id（跳过拼出来的）
const used = new Set();
for (const m of js.matchAll(/\$\("([A-Za-z0-9_]+)"\)/g)) used.add(m[1]);
for (const m of js.matchAll(/getElementById\("([A-Za-z0-9_]+)"\)/g)) used.add(m[1]);

// 运行时才建的节点：renderList 里 innerHTML 造出来的
const runtime = new Set(['row_direct']);
for (const m of js.matchAll(/id=\\?"([A-Za-z0-9_]+)\\?"/g)) runtime.add(m[1]);

const missing = [...used].filter((id) => !ids.has(id) && !runtime.has(id)).sort();
if (missing.length) fail.push('JS 引用了不存在的 id：' + missing.join(', '));

// 3) onclick="fn(...)" 里的函数名
const handlers = new Set();
for (const m of html.matchAll(/on(?:click|change|keyup|input)="([A-Za-z0-9_]+)\(/g)) handlers.add(m[1]);

const defined = new Set();
for (const m of js.matchAll(/function\s+([A-Za-z0-9_]+)\s*\(/g)) defined.add(m[1]);

const undef = [...handlers].filter((f) => !defined.has(f)).sort();
if (undef.length) fail.push('onclick 指向未定义的函数：' + undef.join(', '));

// 4) 版本号两处一致
const v1 = (src.match(/version="([\d.]+)"/) || [])[1];
const v2 = (src.match(/var VERSION = "([\d.]+)"/) || [])[1];
if (!v1 || v1 !== v2) fail.push(`版本号不一致：hta:application=${v1} var VERSION=${v2}`);

// 5) 主通道只走 -applaunch
if (!/"-applaunch "\s*\+\s*APPID/.test(js)) fail.push('没找到 -applaunch 拼装');
if (/steam:\/\//.test(js)) fail.push('代码里还有 steam:// 通道');

// 6) 结构平衡：改界面时多删一个 </div> 会让后面的块整体跑到容器外面，
//    表现是「页脚按钮不见了」或「面板只显示一半」，但 JS 一点错都不报。
const open = (html.match(/<div\b/g) || []).length;
const close = (html.match(/<\/div>/g) || []).length;
if (open !== close) fail.push(`div 标签不平衡：开 ${open} 个，闭 ${close} 个`);

// 7) CSS 括号平衡（改样式时漏一个 } 会让后面整段规则失效）
const cssAt = src.indexOf('<style>');
const cssEnd = src.indexOf('</style>');
const css = src.slice(cssAt, cssEnd);
const cb = (css.match(/\{/g) || []).length;
const ce = (css.match(/\}/g) || []).length;
if (cb !== ce) fail.push(`CSS 括号不平衡：{ ${cb} 个，} ${ce} 个`);


// 8) 关于面板：作者不单列（1.3.11）。原来是一整行「作者 AUTHOR = samuelhou」，
//    现在署名接在版本号后面同一行，改回去等于把「字段区清零」这件事又撤了。
if (/abtRow/.test(src)) fail.push('关于面板又出现了 .abtRow（作者独立行）');
if (!/<span id="abtVer">v-<\/span><span class="by">by samuelhou<\/span>/.test(html)) {
  fail.push('关于面板的版本号后面没接 by samuelhou');
}


// 9) 显形流程（1.3.13）：分层窗口 alpha=1 先隐身显示 → GetUpdateRect 等 IE 画完 → 拉满 255。
//    1.3.12 的"屏幕外逼绘制"已证伪（IE 根本不在屏幕外窗口上画），别再回退到 RedrawWindow。
if (!/0x00080000/.test(src)) fail.push('助手没把窗口加成 WS_EX_LAYERED');
if (!/SetLayeredWindowAttributes\(\$hwnd, 0, 1, 2\)/.test(src)) fail.push('助手没先把 alpha 压到 1');
if (!/SetLayeredWindowAttributes\(\$hwnd, 0, 255, 2\)/.test(src)) fail.push('助手没把 alpha 拉回 255');
if (!/GetUpdateRect\(\$hwnd, \[IntPtr\]::Zero, \$false\)/.test(src)) fail.push('没有用 GetUpdateRect 等 WM_PAINT 画完');
if (/RedrawWindow\(\$hwnd/.test(src)) fail.push('又用回 RedrawWindow 逼绘制（对屏幕外窗口无效）');
if (/qqpaint\.tmp/.test(src)) fail.push('还留着 qqpaint.tmp 那套标记');

console.log(`元素 id: ${ids.size} 个，JS 引用 ${used.size} 个，onclick 处理函数 ${handlers.size} 个，函数定义 ${defined.size} 个`);

if (fail.length) {
  for (const f of fail) console.log('FAIL ' + f);
  process.exit(1);
}
console.log('ALL PASS（id / 处理函数 / 版本号 / 启动通道 / 结构平衡 / 关于面板作者不单列 / 显形流程）');
