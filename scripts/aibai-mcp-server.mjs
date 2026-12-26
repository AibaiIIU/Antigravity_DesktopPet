import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import readline from 'node:readline';
import { fileURLToPath } from 'node:url';
import zlib from 'node:zlib';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const PLUGIN_ROOT = path.resolve(__dirname, '..');
const ENV_ROOT = path.resolve(PLUGIN_ROOT, '..', `${path.basename(PLUGIN_ROOT)}_Env`);
const MEMORY_DIR = path.join(ENV_ROOT, 'appdata', 'memory');
const NOTEBOOK_FILE = path.join(MEMORY_DIR, 'knowledge-notebook.md');
const PORT = 47821;

const SKIP_DIRS = new Set([
  'node_modules', '.git', '.vs', '__pycache__', 'venv', 'site-packages',
  'Antigravity_DesktopPet_Env', 'PanelProfile', 'tmp'
]);

function httpReq(method, urlPath, payload = null) {
  return new Promise((resolve) => {
    const body = payload ? JSON.stringify(payload) : '';
    const req = http.request(
      {
        hostname: '127.0.0.1',
        port: PORT,
        path: urlPath,
        method,
        headers: payload
          ? { 'Content-Type': 'application/json; charset=utf-8', 'Content-Length': Buffer.byteLength(body) }
          : {},
        timeout: 2500
      },
      (res) => {
        let raw = '';
        res.setEncoding('utf8');
        res.on('data', (c) => { raw += c; });
        res.on('end', () => {
          try { resolve(raw ? JSON.parse(raw) : { ok: true }); }
          catch { resolve({ ok: true, raw }); }
        });
      }
    );
    req.on('error', (e) => resolve({ ok: false, error: e.message }));
    req.on('timeout', () => { req.destroy(); resolve({ ok: false, error: 'timeout' }); });
    if (payload) req.write(body);
    req.end();
  });
}

// 纯 Node.js 提取 .docx (ZIP 内 word/document.xml) 文本摘要，无需外部依赖
function extractDocxText(filePath, maxChars = 2500) {
  const buf = fs.readFileSync(filePath);
  let offset = 0;
  while (offset + 30 < buf.length) {
    if (buf.readUInt32LE(offset) !== 0x04034b50) break;
    const method = buf.readUInt16LE(offset + 8);
    const compSize = buf.readUInt32LE(offset + 18);
    const nameLen = buf.readUInt16LE(offset + 26);
    const extraLen = buf.readUInt16LE(offset + 28);
    const entryName = buf.subarray(offset + 30, offset + 30 + nameLen).toString('utf8');
    const dataStart = offset + 30 + nameLen + extraLen;
    const dataEnd = dataStart + compSize;
    if (entryName === 'word/document.xml' && dataEnd <= buf.length) {
      const compData = buf.subarray(dataStart, dataEnd);
      const xmlBuf = method === 8 ? zlib.inflateRawSync(compData) : (method === 0 ? compData : null);
      if (!xmlBuf) return '';
      const xml = xmlBuf.toString('utf8');
      const text = xml
        .replace(/<\/w:p>/g, '\n')
        .replace(/<[^>]+>/g, '')
        .replace(/&lt;/g, '<')
        .replace(/&gt;/g, '>')
        .replace(/&amp;/g, '&')
        .replace(/\n{3,}/g, '\n\n')
        .trim();
      return text.slice(0, maxChars);
    }
    if (compSize === 0) break;
    offset = dataEnd;
  }
  return '';
}

function exploreDirectory(targetDir, maxDepth = 2, curDepth = 0) {
  if (!fs.existsSync(targetDir)) return { error: `Directory not found: ${targetDir}` };
  const items = [];
  const entries = fs.readdirSync(targetDir, { withFileTypes: true });
  for (const ent of entries.slice(0, 60)) {
    if (ent.name.startsWith('.') || SKIP_DIRS.has(ent.name) || ent.name.endsWith('_Env')) continue;
    const full = path.join(targetDir, ent.name);
    let stat;
    try { stat = fs.statSync(full); } catch { continue; }
    const mtime = stat.mtime.toISOString().slice(0, 16).replace('T', ' ');
    if (ent.isDirectory()) {
      const node = { name: ent.name, type: 'dir', path: full, updated: mtime };
      if (curDepth + 1 < maxDepth) {
        try { node.children = exploreDirectory(full, maxDepth, curDepth + 1).items || []; } catch {}
      }
      items.push(node);
    } else {
      items.push({ name: ent.name, type: 'file', path: full, size: stat.size, updated: mtime });
    }
  }
  return { ok: true, root: targetDir, items };
}

function readDocumentSnippet(filePath, maxChars = 2500) {
  if (!fs.existsSync(filePath)) return { ok: false, error: `File not found: ${filePath}` };
  const ext = path.extname(filePath).toLowerCase();
  if (ext === '.docx') {
    try {
      return { ok: true, path: filePath, content: extractDocxText(filePath, maxChars) };
    } catch (e) {
      return { ok: false, error: `Failed to parse docx: ${e.message}` };
    }
  }
  const textExts = new Set(['.md', '.txt', '.json', '.py', '.m', '.c', '.cpp', '.h', '.cs', '.js', '.mjs', '.ts', '.html', '.csv', '.ini', '.yaml', '.yml']);
  if (!textExts.has(ext)) {
    return { ok: false, error: `Binary or unsupported non-text format (${ext}); use read_file for images/PDFs.` };
  }
  const raw = fs.readFileSync(filePath, 'utf8').replace(/^\uFEFF/, '');
  return { ok: true, path: filePath, truncated: raw.length > maxChars, content: raw.slice(0, maxChars) };
}

const TOOLS = [
  {
    name: 'aibai_status',
    description: 'Get current Antigravity Desktop Pet status, pet name, active skin, language, pose state, Quota/Tea Energy, memory stats, and live multi-project monitor counts.',
    inputSchema: { type: 'object', properties: {} }
  },
  {
    name: 'aibai_control',
    description: 'Control Antigravity Desktop Pet: switch pose (mode: auto/idle/thinking/coding/geek/ready/blocked/nap), toggle/show/hide/refresh Multi-Project Live Monitor (monitor/monitor_show/monitor_hide/monitor_refresh), open side Memory & Notebook panel (memory_status), switch skin/language/outfit, cycle idle activity (play), send inline chat (chat), feed coffee/tea (feed), screen vision roast (roast), explore workspace (explore), /compact, open settings, show/hide, or quit.',
    inputSchema: {
      type: 'object',
      properties: {
        action: {
          type: 'string',
          enum: [
            'show', 'hide', 'feed', 'roast', 'explore', 'compact', 'memory_status',
            'monitor', 'monitor_show', 'monitor_hide', 'monitor_refresh',
            'settings', 'mode', 'skin', 'language', 'outfit', 'play', 'chat', 'quit'
          ]
        },
        value: {
          type: 'string',
          description: 'Optional parameter for mode, skin (antigravity/classic_dango/<custom.png>), language (en/zh), outfit (auto/winter/summer/none), or chat message'
        }
      },
      required: ['action']
    }
  },
  {
    name: 'aibai_speak',
    description: 'Display a custom speech bubble above the Antigravity Desktop Pet (defaults to the configured PetName when title is omitted).',
    inputSchema: {
      type: 'object',
      properties: {
        title: { type: 'string', description: 'Optional bubble title (defaults to configured pet name)' },
        text: { type: 'string', description: 'Bubble body text' }
      },
      required: ['text']
    }
  },
  {
    name: 'aibai_explore_dir',
    description: 'Browse workspace/desktop directories (returns subfolders, filenames, and timestamps) for autonomous Knowledge Notebook updates.',
    inputSchema: {
      type: 'object',
      properties: {
        dirPath: { type: 'string', description: 'Absolute directory path to browse' },
        maxDepth: { type: 'number', description: 'Recursion depth (1-3, default 2)' }
      },
      required: ['dirPath']
    }
  },
  {
    name: 'aibai_read_doc',
    description: 'Read document summary (.md/.txt/.json/.py/.cs/.js/etc., plus direct .docx XML text extraction).',
    inputSchema: {
      type: 'object',
      properties: {
        filePath: { type: 'string', description: 'Absolute file path' },
        maxChars: { type: 'number', description: 'Max characters (default 2500)' }
      },
      required: ['filePath']
    }
  },
  {
    name: 'aibai_get_notebook',
    description: 'Read the pet autonomous workspace knowledge notebook (knowledge-notebook.md).',
    inputSchema: { type: 'object', properties: {} }
  },
  {
    name: 'aibai_save_notebook',
    description: 'Persist updated Markdown content into knowledge-notebook.md.',
    inputSchema: {
      type: 'object',
      properties: {
        markdown: { type: 'string', description: 'Updated Markdown notebook content' }
      },
      required: ['markdown']
    }
  }
];

const rl = readline.createInterface({ input: process.stdin, terminal: false });

rl.on('line', async (line) => {
  if (!line.trim()) return;
  let msg;
  try { msg = JSON.parse(line); } catch { return; }

  const { id, method, params } = msg;
  if (method === 'initialize') {
    process.stdout.write(JSON.stringify({
      jsonrpc: '2.0',
      id,
      result: {
        protocolVersion: '2024-11-05',
        capabilities: { tools: {} },
        serverInfo: { name: 'antigravity-pet', version: '1.0.9' }
      }
    }) + '\n');
  } else if (method === 'tools/list') {
    process.stdout.write(JSON.stringify({ jsonrpc: '2.0', id, result: { tools: TOOLS } }) + '\n');
  } else if (method === 'tools/call') {
    const name = params?.name;
    const args = params?.arguments || {};
    let resObj = { ok: false };
    try {
      if (name === 'aibai_status') {
        resObj = await httpReq('GET', '/health');
      } else if (name === 'aibai_control') {
        resObj = await httpReq('POST', '/control', { action: args.action, value: args.value || '' });
      } else if (name === 'aibai_speak') {
        const speakPayload = { text: args.text || '' };
        if (args.title && String(args.title).trim()) speakPayload.title = String(args.title).trim();
        resObj = await httpReq('POST', '/roast', speakPayload);
      } else if (name === 'aibai_explore_dir') {
        resObj = exploreDirectory(String(args.dirPath || ''), Math.min(3, Math.max(1, Number(args.maxDepth) || 2)));
      } else if (name === 'aibai_read_doc') {
        resObj = readDocumentSnippet(String(args.filePath || ''), Math.min(6000, Math.max(300, Number(args.maxChars) || 2500)));
      } else if (name === 'aibai_get_notebook') {
        const content = fs.existsSync(NOTEBOOK_FILE) ? fs.readFileSync(NOTEBOOK_FILE, 'utf8') : '';
        resObj = { ok: true, exists: Boolean(content), content };
      } else if (name === 'aibai_save_notebook') {
        fs.mkdirSync(MEMORY_DIR, { recursive: true });
        fs.writeFileSync(NOTEBOOK_FILE, String(args.markdown || ''), 'utf8');
        resObj = { ok: true, savedPath: NOTEBOOK_FILE };
      }
    } catch (e) {
      resObj = { ok: false, error: e.message || String(e) };
    }
    process.stdout.write(JSON.stringify({
      jsonrpc: '2.0',
      id,
      result: { content: [{ type: 'text', text: JSON.stringify(resObj, null, 2) }] }
    }) + '\n');
  } else if (id !== undefined) {
    process.stdout.write(JSON.stringify({ jsonrpc: '2.0', id, result: {} }) + '\n');
  }
});
