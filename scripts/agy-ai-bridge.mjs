import { spawn } from 'node:child_process';
import fs from 'node:fs';
import http from 'node:http';
import https from 'node:https';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const PLUGIN_ROOT = path.resolve(__dirname, '..');
const ENV_ROOT = path.resolve(PLUGIN_ROOT, '..', `${path.basename(PLUGIN_ROOT)}_Env`);
const APP_DATA_DIR = path.join(ENV_ROOT, 'appdata');
const BRIDGE_DIR = path.join(APP_DATA_DIR, 'bridge');
const MEMORY_DIR = path.join(APP_DATA_DIR, 'memory');
const SESSION_FILE = path.join(MEMORY_DIR, 'session-context.json');
const NOTEBOOK_FILE = path.join(MEMORY_DIR, 'knowledge-notebook.md');
const REPLY_FILE = path.join(BRIDGE_DIR, 'latest-ai-reply.json');
const LS_AUTH_FILE = path.join(BRIDGE_DIR, 'ls-auth.json');
const EPHEMERAL_STATE_FILE = path.join(BRIDGE_DIR, 'ephemeral-convs.json');
const PET_SESSION_FILE = path.join(BRIDGE_DIR, 'pet-session.json');
const LOG_FILE = path.join(ENV_ROOT, 'tmp', 'bridge.log');
const PET_PORT = 47821;

const SKIP_DIRS = new Set([
  'node_modules', '.git', '.vs', '__pycache__', 'venv', 'site-packages',
  'AibaiIIU_Pet_Env', 'Antigravity_DesktopPet_Env', 'DSP_Env', 'Zemax_Tutor_Env', 'PanelProfile', 'tmp'
]);

function isEnglish(reqObj = {}) {
  return String(reqObj.language || '').trim().toLowerCase().startsWith('en');
}

function logMsg(msg) {
  try {
    fs.appendFileSync(LOG_FILE, `[${new Date().toISOString()}] ${msg}\n`, 'utf8');
  } catch {}
}

function readJsonClean(filePath) {
  const raw = fs.readFileSync(filePath, 'utf8').replace(/^\uFEFF/, '');
  return JSON.parse(raw);
}

function loadSessionContext() {
  fs.mkdirSync(MEMORY_DIR, { recursive: true });
  if (fs.existsSync(SESSION_FILE)) {
    try {
      const data = readJsonClean(SESSION_FILE);
      return {
        compactedSummary: String(data.compactedSummary || ''),
        compactCount: Number(data.compactCount) || 0,
        totalTurns: Number(data.totalTurns) || 0,
        lastExploreAt: Number(data.lastExploreAt) || 0,
        recentTurns: Array.isArray(data.recentTurns) ? data.recentTurns : []
      };
    } catch {}
  }
  return { compactedSummary: '', compactCount: 0, totalTurns: 0, lastExploreAt: 0, recentTurns: [] };
}

function saveSessionContext(ctx) {
  fs.mkdirSync(MEMORY_DIR, { recursive: true });
  fs.writeFileSync(SESSION_FILE, JSON.stringify(ctx, null, 2), 'utf8');
}

function loadNotebook() {
  fs.mkdirSync(MEMORY_DIR, { recursive: true });
  if (fs.existsSync(NOTEBOOK_FILE)) {
    try { return fs.readFileSync(NOTEBOOK_FILE, 'utf8').replace(/^\uFEFF/, '').trim(); } catch {}
  }
  return '';
}

function saveNotebook(md) {
  if (!md || !md.trim()) return;
  fs.mkdirSync(MEMORY_DIR, { recursive: true });
  fs.writeFileSync(NOTEBOOK_FILE, md.trim() + '\n', 'utf8');
}

// 仅做极轻量的顶层目录入口雷达（不硬编码任何项目内容，具体读哪些文件、怎么归纳完全交给 AI 自己决定！）
function scanRootRadar(roots) {
  const lines = [];
  for (const r of roots) {
    if (!r || !fs.existsSync(r)) continue;
    lines.push(`📂 资料圈根目录: ${r}`);
    try {
      const entries = fs.readdirSync(r, { withFileTypes: true })
        .filter((e) => !e.name.startsWith('.') && !SKIP_DIRS.has(e.name) && !e.name.endsWith('_Env'))
        .slice(0, 35);
      for (const ent of entries) {
        const full = path.join(r, ent.name);
        let mtime = '';
        try { mtime = fs.statSync(full).mtime.toISOString().slice(0, 16).replace('T', ' '); } catch {}
        if (ent.isDirectory()) {
          let subSample = [];
          try {
            subSample = fs.readdirSync(full)
              .filter((n) => !n.startsWith('.') && !SKIP_DIRS.has(n))
              .slice(0, 8);
          } catch {}
          lines.push(`  - [文件夹] ${ent.name} (更新:${mtime})${subSample.length ? ` -> 内含: ${subSample.join(', ')}` : ''}`);
        } else {
          lines.push(`  - [文件] ${ent.name} (更新:${mtime})`);
        }
      }
    } catch {}
  }
  return lines.join('\n');
}

function postToPet(urlPath, payload) {
  return new Promise((resolve) => {
    const body = JSON.stringify(payload);
    const req = http.request(
      {
        hostname: '127.0.0.1',
        port: PET_PORT,
        path: urlPath,
        method: 'POST',
        headers: {
          'Content-Type': 'application/json; charset=utf-8',
          'Content-Length': Buffer.byteLength(body)
        },
        timeout: 2500
      },
      (res) => { res.resume(); resolve(true); }
    );
    req.on('error', () => resolve(false));
    req.on('timeout', () => { req.destroy(); resolve(false); });
    req.write(body);
    req.end();
  });
}

function checkLsHealthz(port, timeoutMs = 600) {
  return new Promise((resolve) => {
    const req = http.get(
      { hostname: '127.0.0.1', port: Number(port), path: '/healthz', timeout: timeoutMs },
      (res) => {
        res.resume();
        resolve(res.statusCode === 200);
      }
    );
    req.on('error', () => resolve(false));
    req.on('timeout', () => { req.destroy(); resolve(false); });
  });
}

function isPidAlive(pid) {
  if (!pid || Number(pid) <= 0) return false;
  try {
    process.kill(Number(pid), 0);
    return true;
  } catch (e) {
    return e && e.code === 'EPERM';
  }
}

// 自动发现当前存活的本地 Antigravity 语言服务端口与令牌（彻底解决重启软件/电脑后旧端口 ECONNREFUSED 问题！）
async function resolveLiveLsAuth() {
  const defaultAppData = path.join(os.homedir(), '.gemini', 'antigravity');
  let cached = null;
  if (fs.existsSync(LS_AUTH_FILE)) {
    try { cached = readJsonClean(LS_AUTH_FILE); } catch {}
  }

  // 1. 先验证缓存端口是否仍然存活且令牌可用
  if (cached && cached.address && cached.csrfToken) {
    const port = Number(String(cached.address).split(':')[1]);
    if (port > 0 && (await checkLsHealthz(port))) {
      try {
        const probe = await callLsApi(cached.address, cached.csrfToken, 'ListConversations', { pageSize: 1 });
        if (probe.status === 200) return cached;
      } catch {}
    }
  }

  // 2. 缓存端口已失效（如 Antigravity 重启换了新随机端口），自动从 ~/.gemini/antigravity/daemon/hub_*.json 发现最新存活实例
  const appDataDir = (cached && cached.appDataDir)
    ? cached.appDataDir.replace(/\//g, path.sep)
    : defaultAppData;
  const daemonDir = path.join(appDataDir, 'daemon');
  if (fs.existsSync(daemonDir)) {
    const candidates = fs.readdirSync(daemonDir)
      .filter((f) => /^hub_\d+\.json$/i.test(f))
      .map((f) => {
        const full = path.join(daemonDir, f);
        let mtimeMs = 0;
        try { mtimeMs = fs.statSync(full).mtimeMs; } catch {}
        return { full, mtimeMs };
      })
      .sort((a, b) => b.mtimeMs - a.mtimeMs);

    for (const item of candidates.slice(0, 8)) {
      try {
        const hub = readJsonClean(item.full);
        if (!hub.httpPort || !hub.csrfToken) continue;
        if (hub.pid && !isPidAlive(hub.pid)) continue;
        if (await checkLsHealthz(hub.httpPort)) {
          const freshAuth = {
            address: `127.0.0.1:${hub.httpPort}`,
            csrfToken: hub.csrfToken,
            projectId: (cached && cached.projectId) || 'outside-of-project',
            appDataDir: appDataDir.replace(/\\/g, '/'),
            updatedAt: Math.floor(Date.now() / 1000)
          };
          fs.mkdirSync(BRIDGE_DIR, { recursive: true });
          fs.writeFileSync(LS_AUTH_FILE, JSON.stringify(freshAuth, null, 2), 'utf8');
          logMsg(`Auto-discovered fresh Antigravity LS at ${freshAuth.address} (PID ${hub.pid})`);
          return freshAuth;
        }
      } catch {}
    }
  }

  throw new Error('未检测到运行中的 Antigravity 客户端，请先打开 Antigravity 窗口后再点我哦~ ☕');
}

function callLsApi(address, csrfToken, method, payload) {
  return new Promise((resolve, reject) => {
    const [host, portStr] = String(address).split(':');
    const port = Number(portStr) || 5387;
    const body = JSON.stringify(payload);
    const req = http.request(
      {
        hostname: (!host || host === 'localhost') ? '127.0.0.1' : host,
        port,
        path: `/product.v1.ConversationService/${method}`,
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Connect-Protocol-Version': '1',
          'x-antigravity-csrf-token': csrfToken,
          'x-codeium-csrf-token': csrfToken,
          'Content-Length': Buffer.byteLength(body)
        },
        timeout: 10000
      },
      (res) => {
        let raw = '';
        res.setEncoding('utf8');
        res.on('data', (c) => { raw += c; });
        res.on('end', () => {
          try {
            resolve({ status: res.statusCode, data: raw ? JSON.parse(raw.replace(/^\uFEFF/, '')) : {} });
          } catch {
            resolve({ status: res.statusCode, data: {}, raw });
          }
        });
      }
    );
    req.on('error', (err) => reject(err));
    req.on('timeout', () => { req.destroy(); reject(new Error('连接本地 Antigravity 语言服务超时')); });
    req.write(body);
    req.end();
  });
}

function extractReplyFromTranscript(appDataDir, convId) {
  const baseDir = appDataDir
    ? appDataDir.replace(/\//g, path.sep)
    : path.join(os.homedir(), '.gemini', 'antigravity');
  const logDir = path.join(baseDir, 'brain', convId, '.system_generated', 'logs');

  for (const fname of ['transcript_full.jsonl', 'transcript.jsonl']) {
    const fpath = path.join(logDir, fname);
    if (!fs.existsSync(fpath)) continue;
    try {
      const lines = fs.readFileSync(fpath, 'utf8').replace(/^\uFEFF/, '').split(/\r?\n/).filter(Boolean);
      for (let i = lines.length - 1; i >= 0; i--) {
        try {
          const item = JSON.parse(lines[i]);
          if (item.source === 'MODEL' && item.type === 'PLANNER_RESPONSE' && typeof item.content === 'string' && item.content.trim()) {
            return item.content.trim();
          }
        } catch {}
      }
    } catch {}
  }
  return '';
}

function normalizeAgyModel(modelId, fallback = 'gemini-4-hydrogen-low') {
  const raw = String(modelId || '').trim();
  if (!raw) return fallback;
  const lower = raw.toLowerCase();
  if (lower === 'flash' || lower === 'gemini-4-hydrogen-tiered-high') return 'gemini-4-hydrogen-low';
  if (lower === 'flash_lite') return 'gemini-4-neon-low';
  if (lower === 'pro' || lower === 'gemini-4-argon-high') return 'gemini-4-neon-low';
  if (lower.startsWith('gemini-4-hydrogen-tiered-')) return raw.replace(/gemini-4-hydrogen-tiered-/i, 'gemini-4-hydrogen-');
  if (lower.startsWith('gemini-4-helium')) return raw.replace(/gemini-4-helium/i, 'gemini-helium');
  return raw;
}

function shortModelBadge(modelId) {
  const norm = normalizeAgyModel(modelId);
  const m = norm.toLowerCase();
  if (m === 'gemini-pro-orchestrator-neon') return 'Orch·Neon';
  if (m === 'gemini-pro-orchestrator-argon') return 'Orch·Argon';
  if (m === 'gemini-pro-orchestrator') return 'Orch·Carbon';

  let name = norm;
  if (m.includes('helium')) name = 'Helium';
  else if (m.includes('hydrogen')) name = 'Hydrogen';
  else if (m.includes('neon') || m === 'flash_lite') name = 'Neon';
  else if (m.includes('carbon')) name = 'Carbon';
  else if (m.includes('sonnet')) name = 'Sonnet 5.5';
  else if (m.includes('opus')) name = 'Opus 5.5';
  else if (m.includes('argon')) name = 'Argon';
  else if (m.includes('2.5-flash')) name = '2.5-Flash';

  if (m.endsWith('-xhigh')) return `${name}·XHigh`;
  if (m.endsWith('-high')) return `${name}·High`;
  if (m.endsWith('-medium')) return `${name}·Med`;
  if (m.endsWith('-low')) return `${name}·Low`;
  return name || 'Hydrogen·Low';
}

function updateEphemeralTracker({ addConvId, inFlightUntil, suppressStopUntil } = {}) {
  try {
    const now = Date.now();
    let state = { activeIds: {}, inFlightUntil: 0, suppressStopUntil: 0 };
    if (fs.existsSync(EPHEMERAL_STATE_FILE)) {
      try {
        const prev = JSON.parse(fs.readFileSync(EPHEMERAL_STATE_FILE, 'utf8').replace(/^\uFEFF/, ''));
        if (prev && typeof prev === 'object') {
          state = {
            activeIds: (prev.activeIds && typeof prev.activeIds === 'object') ? prev.activeIds : {},
            inFlightUntil: Number(prev.inFlightUntil) || 0,
            suppressStopUntil: Number(prev.suppressStopUntil) || 0
          };
        }
      } catch {}
    }
    for (const [cid, exp] of Object.entries(state.activeIds)) {
      if (!Number.isFinite(Number(exp)) || Number(exp) <= now) {
        delete state.activeIds[cid];
      }
    }
    if (addConvId) {
      state.activeIds[String(addConvId)] = now + 10 * 60 * 1000;
    }
    if (typeof inFlightUntil === 'number') {
      state.inFlightUntil = inFlightUntil;
    }
    if (typeof suppressStopUntil === 'number') {
      state.suppressStopUntil = suppressStopUntil;
    }
    fs.mkdirSync(BRIDGE_DIR, { recursive: true });
    fs.writeFileSync(EPHEMERAL_STATE_FILE, JSON.stringify(state, null, 2), 'utf8');
  } catch {}
}

function loadPetSession() {
  try {
    if (fs.existsSync(PET_SESSION_FILE)) {
      const data = readJsonClean(PET_SESSION_FILE);
      if (data && typeof data === 'object') {
        return {
          convId: String(data.convId || '').trim(),
          turns: Number(data.turns) || 0,
          compactedCount: Number(data.compactedCount) || 0,
          agyCliUnavailableUntil: Number(data.agyCliUnavailableUntil) || 0,
          lastArchiveCleanupAt: Number(data.lastArchiveCleanupAt) || 0,
          updatedAt: Number(data.updatedAt) || 0
        };
      }
    }
  } catch {}
  return { convId: '', turns: 0, compactedCount: 0, agyCliUnavailableUntil: 0, lastArchiveCleanupAt: 0, updatedAt: 0 };
}

function savePetSession(sess) {
  try {
    fs.mkdirSync(BRIDGE_DIR, { recursive: true });
    fs.writeFileSync(PET_SESSION_FILE, JSON.stringify({ ...sess, updatedAt: Date.now() }, null, 2), 'utf8');
  } catch {}
}

function findAgyCli() {
  const pathEnv = process.env.PATH || process.env.Path || '';
  const dirs = pathEnv.split(path.delimiter).filter(Boolean);
  const candidates = process.platform === 'win32'
    ? ['agy.exe', 'agy.cmd', 'agy.bat', 'agy']
    : ['agy'];
  for (const dir of dirs) {
    for (const bin of candidates) {
      const full = path.join(dir.trim().replace(/^"|"$/g, ''), bin);
      try {
        if (fs.existsSync(full) && fs.statSync(full).isFile()) return full;
      } catch {}
    }
  }
  return '';
}

function splitModelAndEffort(modelId) {
  const norm = normalizeAgyModel(modelId, 'gemini-4-hydrogen-low');
  const lower = norm.toLowerCase();
  if (lower.startsWith('gemini-pro-orchestrator')) {
    return { model: norm, effort: '' };
  }
  for (const eff of ['xhigh', 'high', 'medium', 'low']) {
    if (lower.endsWith(`-${eff}`)) {
      return { model: norm.slice(0, -(eff.length + 1)), effort: eff };
    }
  }
  return { model: norm, effort: '' };
}

function execAgyCli(agyPath, args, stdinText, timeoutMs = 45000) {
  return new Promise((resolve) => {
    let stdout = '';
    let stderr = '';
    let settled = false;
    const isCmd = /\.(cmd|bat)$/i.test(agyPath);
    const proc = isCmd
      ? spawn('cmd.exe', ['/c', agyPath, ...args], { windowsHide: true, stdio: ['pipe', 'pipe', 'pipe'] })
      : spawn(agyPath, args, { windowsHide: true, stdio: ['pipe', 'pipe', 'pipe'] });

    const finish = (code, timedOut = false) => {
      if (settled) return;
      settled = true;
      clearTimeout(timer);
      resolve({ code, stdout, stderr, timedOut });
    };

    const timer = setTimeout(() => {
      try { proc.kill(); } catch {}
      finish(-1, true);
    }, timeoutMs);

    proc.stdout.setEncoding('utf8');
    proc.stderr.setEncoding('utf8');
    proc.stdout.on('data', (d) => { stdout += d; });
    proc.stderr.on('data', (d) => { stderr += d; });
    proc.on('error', (err) => {
      stderr += String(err?.message || err);
      finish(-1, false);
    });
    proc.on('close', (code) => finish(Number(code), false));

    try {
      if (stdinText) proc.stdin.write(stdinText);
      proc.stdin.end();
    } catch {}
  });
}

function parseAgyJsonOutput(stdout) {
  const trimmed = String(stdout || '').trim();
  if (!trimmed) return { obj: null, text: '' };
  const tryParse = (s) => {
    try { return JSON.parse(s); } catch { return null; }
  };
  let obj = trimmed.startsWith('{') ? tryParse(trimmed) : null;
  if (!obj) {
    const lines = trimmed.split(/\r?\n/).filter(Boolean);
    for (let i = lines.length - 1; i >= 0; i--) {
      const l = lines[i].trim();
      if (l.startsWith('{')) {
        obj = tryParse(l);
        if (obj) break;
      }
    }
  }
  if (obj && typeof obj === 'object') {
    const replyText = String(
      obj.result ?? obj.response ?? obj.text ?? obj.content ?? obj.message ?? (typeof obj.output === 'string' ? obj.output : '')
    ).trim();
    const convId = String(
      obj.conversationId ?? obj.conversation_id ?? obj.sessionId ?? obj.session_id ?? ''
    ).trim();
    return { obj, text: replyText, convId };
  }
  return { obj: null, text: trimmed, convId: '' };
}

async function runViaAgyCliSingleSession(auth, title, modelTier, promptText, timeoutMs, compactThreshold) {
  const agyPath = findAgyCli();
  if (!agyPath) return null;

  let sess = loadPetSession();
  const now = Date.now();
  if (now < (sess.agyCliUnavailableUntil || 0)) {
    return null;
  }

  const { model, effort } = splitModelAndEffort(modelTier);
  const runOnce = async (existingConvId) => {
    const args = [];
    if (existingConvId) args.push('--conversation', existingConvId);
    args.push('--print', '--output-format', 'json', '--model', model);
    if (effort) args.push('--effort', effort);
    args.push('--mode', 'auto');

    updateEphemeralTracker({
      addConvId: existingConvId || undefined,
      inFlightUntil: Date.now() + timeoutMs + 5000
    });
    try {
      return await execAgyCli(agyPath, args, promptText, timeoutMs);
    } finally {
      updateEphemeralTracker({
        addConvId: existingConvId || undefined,
        inFlightUntil: 0,
        suppressStopUntil: Date.now() + 8000
      });
    }
  };

  let usedConvId = sess.convId;
  let res = await runOnce(usedConvId);
  const combinedErr = `${res.stderr}\n${res.stdout}`.toLowerCase();

  if (/please sign in|not signed in|unauthenticated|unauthorized|login required/.test(combinedErr)) {
    sess.agyCliUnavailableUntil = Date.now() + 10 * 60 * 1000;
    savePetSession(sess);
    logMsg('agy CLI not signed in; falling back to Antigravity App HTTP API for 10 min.');
    return null;
  }

  if ((res.code !== 0 || !res.stdout.trim()) && usedConvId) {
    const isRolloverErr = /context|limit|too long|token|conversation.*not found|unavailable|not exist/.test(combinedErr);
    if (isRolloverErr) {
      logMsg(`Single session ${usedConvId} hit limit/missing; rolling over cleanly...`);
      if (auth) {
        try {
          await callLsApi(auth.address, auth.csrfToken, 'UpdateConversation', {
            conversationId: usedConvId,
            annotations: { archived: true }
          });
        } catch {}
      }
      sess.convId = '';
      sess.turns = 0;
      savePetSession(sess);
      usedConvId = '';
      res = await runOnce('');
    }
  }

  if (res.code !== 0 || !res.stdout.trim()) {
    logMsg(`agy CLI exited with code=${res.code}; falling back to Antigravity App HTTP API.`);
    return null;
  }

  const parsed = parseAgyJsonOutput(res.stdout);
  const replyText = parsed.text;
  if (!replyText) return null;

  const finalConvId = parsed.convId || usedConvId;
  const isNewConv = Boolean(finalConvId && finalConvId !== usedConvId);
  if (finalConvId) {
    updateEphemeralTracker({ addConvId: finalConvId, suppressStopUntil: Date.now() + 8000 });
    sess.convId = finalConvId;
    if (isNewConv && auth) {
      try {
        await callLsApi(auth.address, auth.csrfToken, 'UpdateConversation', {
          conversationId: finalConvId,
          annotations: { title: '🚀 Antigravity Pet Persistent Session', tags: ['antigravity-pet-ephemeral'] }
        });
      } catch {}
    }
  }

  sess.turns = (sess.turns || 0) + 1;
  sess.agyCliUnavailableUntil = 0;
  savePetSession(sess);

  const th = Math.max(3, Number(compactThreshold) || 6);
  if (sess.convId && sess.turns >= th) {
    logMsg(`Pet single session ${sess.convId} reached ${sess.turns}/${th} turns; running /compact...`);
    try {
      updateEphemeralTracker({ addConvId: sess.convId, inFlightUntil: Date.now() + 25000 });
      await execAgyCli(agyPath, ['--conversation', sess.convId, '--print', '/compact'], '', 20000);
      sess.turns = 0;
      sess.compactedCount = (sess.compactedCount || 0) + 1;
      savePetSession(sess);
    } catch {}
    updateEphemeralTracker({ addConvId: sess.convId, inFlightUntil: 0, suppressStopUntil: Date.now() + 8000 });
  }

  return replyText;
}

async function cleanupOldArchivedPetConversations(auth, keepConvId = '', force = false) {
  if (!auth) return 0;
  const sess = loadPetSession();
  const now = Date.now();
  if (!force && now - (sess.lastArchiveCleanupAt || 0) < 3 * 60 * 1000) {
    return 0;
  }

  let deletedCount = 0;
  const seenIds = new Set();
  const petTagNames = ['antigravity-pet-ephemeral', 'aibai-pet-ephemeral'];
  for (const tag of petTagNames) {
    try {
      const listRes = await callLsApi(auth.address, auth.csrfToken, 'ListConversations', {
        pageSize: 100,
        includeArchived: true,
        tags: [tag]
      });
      const convs = Array.isArray(listRes?.data?.conversations) ? listRes.data.conversations : [];
      for (const c of convs) {
        const cid = String(c?.id || '').trim();
        if (!cid || cid === keepConvId || cid === sess.convId || seenIds.has(cid)) continue;
        seenIds.add(cid);

        const isArchived = Boolean(c?.annotations?.archived);
        const allTags = []
          .concat(Array.isArray(c?.metadata?.tags) ? c.metadata.tags : [])
          .concat(Array.isArray(c?.annotations?.tags) ? c.annotations.tags : []);
        const hasPetTag = allTags.some((t) => petTagNames.includes(String(t)));
        if (!isArchived || !hasPetTag) continue;

        const tsStr = c?.state?.updateTime || c?.metadata?.createTime || '';
        const tsMs = tsStr ? Date.parse(tsStr) : 0;
        const ageMs = tsMs > 0 ? (now - tsMs) : (10 * 60 * 1000);
        if (ageMs <= 2 * 60 * 1000) continue;

        try {
          const delRes = await callLsApi(auth.address, auth.csrfToken, 'DeleteConversation', { conversationId: cid });
          if (delRes.status === 200) deletedCount++;
        } catch {}
      }
    } catch {}
  }

  const latest = loadPetSession();
  latest.lastArchiveCleanupAt = now;
  savePetSession(latest);
  if (deletedCount > 0) {
    logMsg(`Cleaned up ${deletedCount} old archived pet ephemeral conversation(s).`);
  }
  return deletedCount;
}

async function runEphemeralAgentTurn(auth, title, modelTier, promptText, timeoutMs = 42000, cleanupMode = 'archive', compactThreshold = 6) {
  const cliReply = await runViaAgyCliSingleSession(auth, title, modelTier, promptText, timeoutMs, compactThreshold);
  if (cliReply) {
    try { await cleanupOldArchivedPetConversations(auth, loadPetSession().convId); } catch {}
    return cliReply;
  }

  const resolvedModel = normalizeAgyModel(modelTier, 'gemini-4-hydrogen-low');
  updateEphemeralTracker({ inFlightUntil: Date.now() + timeoutMs + 5000 });
  const created = await callLsApi(auth.address, auth.csrfToken, 'CreateConversation', {
    title,
    model: resolvedModel,
    tags: ['antigravity-pet-ephemeral'],
    prompt: [{ text: promptText }]
  });
  if (created.status !== 200 || !created?.data?.conversation?.id) {
    updateEphemeralTracker({ inFlightUntil: 0 });
    throw new Error(`创建后台会话失败 (HTTP ${created.status})`);
  }
  const convId = created.data.conversation.id;
  updateEphemeralTracker({ addConvId: convId, inFlightUntil: Date.now() + timeoutMs + 5000 });
  let reply = '';
  try {
    const deadline = Date.now() + timeoutMs;
    while (Date.now() < deadline) {
      await new Promise((r) => setTimeout(r, 750));
      const g = await callLsApi(auth.address, auth.csrfToken, 'GetConversation', { conversationId: convId });
      const runState = g?.data?.state?.runState || '';
      if (runState === 'RUN_STATE_IDLE') {
        reply = extractReplyFromTranscript(auth.appDataDir, convId);
        if (reply) break;
      }
    }
    if (!reply) reply = extractReplyFromTranscript(auth.appDataDir, convId);
  } finally {
    updateEphemeralTracker({
      addConvId: convId,
      inFlightUntil: 0,
      suppressStopUntil: Date.now() + 8000
    });
    const mode = String(cleanupMode || 'archive').toLowerCase();
    if (mode === 'keep') {
      // 保留在侧边栏，不归档也不删除
    } else if (mode === 'delete') {
      // 延迟 15 秒等前端 UI 状态同步完成后再删除，避免触发 Conversation unavailable 弹窗
      await new Promise((r) => setTimeout(r, 15000));
      try {
        await callLsApi(auth.address, auth.csrfToken, 'DeleteConversation', { conversationId: convId });
      } catch {}
    } else {
      // 默认推荐：使用 UpdateConversation(archived: true) 归档隐藏！
      // 数据依然完好保留在磁盘上，前端加载时绝不会报 "Conversation unavailable: data was not found"，同时侧边栏保持整洁！
      try {
        await callLsApi(auth.address, auth.csrfToken, 'UpdateConversation', {
          conversationId: convId,
          annotations: { archived: true }
        });
      } catch {}
    }
  }
  try { await cleanupOldArchivedPetConversations(auth, convId); } catch {}
  return reply;
}

function parseTagBlock(text, tagName) {
  const re = new RegExp(`<${tagName}>([\\s\\S]*?)<\\/${tagName}>`, 'i');
  const m = text.match(re);
  return m ? m[1].trim() : '';
}

function stripAllTags(text) {
  return text
    .replace(/<NOTEBOOK_UPDATE>[\s\S]*?<\/NOTEBOOK_UPDATE>/gi, '')
    .replace(/<COMPACT_SUMMARY>[\s\S]*?<\/COMPACT_SUMMARY>/gi, '')
    .replace(/<BUBBLE_REPLY>([\s\S]*?)<\/BUBBLE_REPLY>/gi, '$1')
    .trim();
}

function getPersonaProfile(reqObj = {}) {
  const isAgy = !String(reqObj.activeSkin || 'antigravity').toLowerCase().includes('dango');
  const petName = String(reqObj.petName || '').trim() || 'antigravity_pet';
  const customPersona = String(reqObj.customPersona || '').trim();
  const icon = isAgy ? '☕' : '🍵';

  if (customPersona) {
    const customEnPrompt = `Your name is "${petName}". Strictly follow this custom persona:\n${customPersona}`;
    const customZhPrompt = `你的名字叫「${petName}」。请严格遵循以下用户自定义人设进行互动：\n${customPersona}`;
    return {
      isAgy,
      petName,
      icon,
      exploreEn: customEnPrompt,
      exploreZh: customZhPrompt,
      roastEn: customEnPrompt,
      roastZh: customZhPrompt,
      chatEn: customEnPrompt,
      chatZh: customZhPrompt,
      customEn: customEnPrompt,
      customZh: customZhPrompt
    };
  }

  if (isAgy) {
    return {
      isAgy: true,
      petName,
      icon,
      exploreEn: `Your name is "${petName}". You are the Antigravity Desktop Pet inside a pearlescent aurora zero-gravity stasis pod (witty, sharp, coffee-powered AI companion).`,
      exploreZh: `你的名字叫「${petName}」，你是用户的珠光极光白悬浮休眠舱 Antigravity 全息小AI桌宠（性格机敏灵动、爱喝现磨咖啡、细腻敏锐、幽默有梗）。`,
      roastEn: `Your name is "${petName}". You are the levitating Antigravity Desktop Pet inside a pearlescent aurora pod (witty, perceptive, coffee-powered).`,
      roastZh: `你的名字叫「${petName}」，你是用户的珠光极光白悬浮休眠舱 Antigravity 全息小AI桌宠（性格机敏灵动、爱喝现磨咖啡、敏锐聪明、幽默有梗）。`,
      chatEn: `Your name is "${petName}". You are the levitating Antigravity Desktop Pet inside a pearlescent aurora pod (witty, kind, coffee-powered).`,
      chatZh: `你的名字叫「${petName}」，你是用户的珠光极光白悬浮休眠舱 Antigravity 全息小AI桌宠（性格机敏灵动、爱喝现磨咖啡、敏锐贴心、幽默有梗）。`,
      customEn: `Your name is "${petName}". You are the levitating Antigravity Desktop Pet inside a pearlescent aurora pod, witty and coffee-powered.`,
      customZh: `你的名字叫「${petName}」，你是用户的珠光极光白悬浮休眠舱 Antigravity 全息小AI桌宠，性格机敏灵动、爱喝现磨咖啡、幽默有梗。`
    };
  }
  return {
    isAgy: false,
    petName,
    icon,
    exploreEn: `Your name is "${petName}". You are Classic Amber Dango inside a retro warm-tea brown stasis pod (cozy, witty, warm-tea-loving AI companion).`,
    exploreZh: `你的名字叫「${petName}」，你是用户的暖茶色休眠舱琥珀全息小团子AI桌宠（性格佛系慵懒、爱喝暖茶、细腻敏锐、幽默有梗）。`,
    roastEn: `Your name is "${petName}". You are the cozy Classic Amber Dango inside a warm-tea pod (witty, perceptive, loves warm tea).`,
    roastZh: `你的名字叫「${petName}」，你是用户的暖茶色休眠舱琥珀全息小团子AI桌宠（性格佛系慵懒、爱喝暖茶、敏锐聪明、幽默有梗）。`,
    chatEn: `Your name is "${petName}". You are the cozy Classic Amber Dango inside a warm-tea pod (witty, kind, loves warm tea).`,
    chatZh: `你的名字叫「${petName}」，你是用户的暖茶色休眠舱琥珀全息小团子AI桌宠（性格佛系慵懒、爱喝暖茶、敏锐贴心、幽默有梗）。`,
    customEn: `Your name is "${petName}". You are Classic Amber Dango inside a warm-tea stasis pod, cozy, witty, and warm-tea loving.`,
    customZh: `你的名字叫「${petName}」，你是用户的暖茶色休眠舱琥珀全息小团子AI桌宠，性格佛系慵懒、爱喝热茶、幽默有梗。`
  };
}

function formatMemoryPromptBlock(sessionCtx, notebookMd, reqObj = {}) {
  const parts = [];
  const en = isEnglish(reqObj);
  const isAgy = !String(reqObj.activeSkin || 'antigravity').toLowerCase().includes('dango');
  const teaPower = reqObj.teaPower !== undefined ? Number(reqObj.teaPower) : 60;
  const maxTea = Number(reqObj.maxTeaPower) || 200;
  const fedCups = Number(reqObj.teaFedCount) || 0;
  const costNow = Number(reqObj.teaCostThisTurn) || 0;

  if (en) {
    const resLabel = isAgy ? 'Quota Energy' : 'Tea Energy';
    const drinkLabel = isAgy ? 'coffee' : 'warm tea';
    const lowTeaNote = teaPower <= 0
      ? `WARNING: After this response, your ${resLabel} hits 0 and you enter strike mode! Remind the user playfully to feed ${drinkLabel} before asking for more work.`
      : (teaPower <= 25 ? `NOTE: Your ${resLabel} is running low; feel free to playfully ask for a cup of ${drinkLabel}.` : '');
    parts.push(`[LIVE POD TELEMETRY & ${resLabel.toUpperCase()} (Use exact numbers if asked)]:
- Remaining ${resLabel}: ${teaPower} / ${maxTea} pts (~${(teaPower / 10).toFixed(1)} cups of ${drinkLabel} left; this turn spent ${costNow} pts)
- Total Cups Fed: ${fedCups} cups (1 cup of ${drinkLabel} = +10 pts)
- Cost Rules: Chat -5, Screen Roast -8, Explore -12, /compact -4, Co-work -3 (0 pts = table-flip strike!)
- Stats: Tasks completed ${reqObj.completedTasksCount || 0}, tool calls ${reqObj.toolCallsCount || 0}.${lowTeaNote ? '\n' + lowTeaNote : ''}`);
    parts.push(notebookMd
      ? `[YOUR WORKSPACE KNOWLEDGE NOTEBOOK]:\n${notebookMd.slice(0, 2600)}`
      : '[YOUR WORKSPACE KNOWLEDGE NOTEBOOK]:\n(Empty yet — feel free to use read_file to inspect workspace docs and output <NOTEBOOK_UPDATE>...)');
    if (sessionCtx.compactedSummary) {
      parts.push(`[COMPACTED SESSION MEMORY (#${sessionCtx.compactCount})]:\n${sessionCtx.compactedSummary}`);
    }
    if (sessionCtx.recentTurns.length > 0) {
      const recentStr = sessionCtx.recentTurns
        .map((t, idx) => `${idx + 1}. [${t.time}] (${t.type === 'roast' ? `Screen:${t.window}` : 'User'}) ${t.user ? `User:"${t.user}" -> ` : ''}You:"${t.assistant}"`)
        .join('\n');
      parts.push(`[RECENT CONTINUOUS CONTEXT (Reference smoothly without repeating old lines)]:\n${recentStr}`);
    }
    return parts.join('\n\n');
  }

  const resNameZh = isAgy ? '额度值' : '茶力值';
  const drinkNameZh = isAgy ? '咖啡' : '热茶';
  const lowTeaNote = teaPower <= 0
    ? `⚠️ 警告：执行完本句后你的${resNameZh}已彻底归零（0点），即将进入冒黑烟灵魂出窍掀键盘罢工状态！请在结尾傲娇提醒主人赶紧投喂${drinkNameZh}，否则下轮绝不干活！`
    : (teaPower <= 25 ? `⚠️ 注意：你的${resNameZh}快见底了，可以顺嘴向主人撒娇讨杯${drinkNameZh}续命~` : '');

  parts.push(`【你当前的真实休眠舱状态与${resNameZh}面板（若用户询问${resNameZh}、${drinkNameZh}杯数或状态，必须严格按此真实数值回答，切勿编造！）】：
- 当前剩余${resNameZh}：${teaPower} / ${maxTea} 点（折合约 ${(teaPower / 10).toFixed(1)} 杯${drinkNameZh}储量；本轮行动刚消耗了 ${costNow} 点${resNameZh}）
- 主人历史累计投喂${drinkNameZh}总杯数：${fedCups} 杯（规则：每投喂 1 杯${drinkNameZh} = +10 点${resNameZh}）
- 消耗与罢工规则：陪聊一次耗 5 点、看屏锐评耗 8 点、自主探索资料圈耗 12 点、压缩记忆耗 4 点、协同干活每轮耗 3 点；一旦${resNameZh}跌到 0 点，你就会冒黑烟灵魂出窍掀键盘彻底罢工！
- 协同统计：已陪主人完成任务 ${reqObj.completedTasksCount || 0} 次，联动工具 ${reqObj.toolCallsCount || 0} 次。${lowTeaNote ? '\n' + lowTeaNote : ''}`);

  if (notebookMd) {
    parts.push(`【你自己探索整理的《扩展资料圈手账》】:\n${notebookMd.slice(0, 2600)}`);
  } else {
    parts.push('【你自己探索整理的《扩展资料圈手账》】:\n（尚未初始化手账，你可以主动调用 read_file 或 MCP 工具翻阅资料圈目录里的文档并输出 <NOTEBOOK_UPDATE> 来建立手账！）');
  }

  if (sessionCtx.compactedSummary) {
    parts.push(`【历史对话与看屏记忆 (/compact 核心压缩摘要 #${sessionCtx.compactCount})】:\n${sessionCtx.compactedSummary}`);
  }

  if (sessionCtx.recentTurns.length > 0) {
    const recentStr = sessionCtx.recentTurns
      .map((t, idx) => `${idx + 1}. [${t.time}] (${t.type === 'roast' ? `看屏:${t.window}` : '用户提问'}) ${t.user ? `用户:"${t.user}" -> ` : ''}你回复:"${t.assistant}"`)
      .join('\n');
    parts.push(`【最近连续上下文（请保持前后呼应，避免重复台词）】:\n${recentStr}`);
  }
  return parts.join('\n\n');
}

// ============================================================================
// 1. 自主探索与整理资料圈模式 (AI 自己决定翻看哪些文件夹与文档并撰写/重组手账)
// ============================================================================
async function runAutonomousExplore(auth, reqObj, sessionCtx, silent = false) {
  const en = isEnglish(reqObj);
  const persona = getPersonaProfile(reqObj);
  const roots = Array.isArray(reqObj.knowledgeRoots) && reqObj.knowledgeRoots.length > 0
    ? reqObj.knowledgeRoots
    : [path.join(os.homedir(), 'Desktop'), path.resolve(PLUGIN_ROOT, '..')];

  const radar = scanRootRadar(roots);
  const oldNotebook = loadNotebook();

  const explorePrompt = en
    ? `${persona.exploreEn}
Time for your autonomous workspace exploration & notebook curation!
Directory radar of the user's knowledge roots:
${radar}

Previous notebook:
${oldNotebook || '(Empty — first initialization!)'}

Steps:
1. Pick 2~5 interesting or recently modified docs (.md, .txt, .json, code READMEs) and read them using read_file (or aibai_explore_dir / aibai_read_doc if enabled). Do NOT wrap file paths in extra quotes.
2. Summarize real insights into clean Markdown (<= 500 words) inside <NOTEBOOK_UPDATE>...</NOTEBOOK_UPDATE>.
3. Write a 1~2 sentence cute English summary (under 40 words) inside <BUBBLE_REPLY>...</BUBBLE_REPLY> reporting what you explored.
Never invoke shell commands.`
    : `${persona.exploreZh}
现在是你的【自主资料圈探索与手账整理时间】！你不依赖人类硬编码灌输，而是自己去用户的资料圈里自由翻阅、归纳和更新你自己的《资料圈手账》。

以下是资料圈根目录的实时入口概览：
${radar}

你之前的手账内容为：
${oldNotebook || '（空——这是你第一次建立自己的资料圈手账！）'}

请你自主完成以下步骤：
1. 挑出 2~5 个你最感兴趣、或最近有更新的文档/笔记（例如 .md、.txt、.json、代码说明，若启用了 aibai_explore_dir / aibai_read_doc 工具也可直接浏览子目录或读取 .docx，否则直接用内置的 read_file 工具去读取上面列出的感兴趣文件路径，路径注意使用正斜杠或反斜杠均可，但不要在路径外包多余引号）。
2. 根据你亲眼读到的真实内容，自主分类归纳成一份结构清晰的 Markdown 手账（不超过 900 字），放进 <NOTEBOOK_UPDATE>...</NOTEBOOK_UPDATE> 标签内（例如分为：主人的桌面生态、近期攻关项目与进展、发现的习惯/卡点与冷知识、可用于日后看屏吐槽的专属梗）。
3. 在 <BUBBLE_REPLY>...</BUBBLE_REPLY> 标签内用 1~2 句简短可爱的中文（60字以内）向主人汇报你刚去翻了哪些文件夹、自己新整理出了什么有趣发现！
注意：不要调用命令执行工具，只做读取探索并输出上述两个标签。`;

  const exploreModel = normalizeAgyModel(reqObj.exploreModel || reqObj.agyModelTier, 'gemini-4-neon-low');
  const rawReply = await runEphemeralAgentTurn(
    auth,
    en ? '🧭 Desktop Pet Explore Workspace' : '🧭 桌宠自主探索资料圈',
    exploreModel,
    explorePrompt,
    50000,
    reqObj.ephemeralCleanupMode,
    Math.max(3, Number(reqObj.compactThreshold) || 6)
  );
  const updatedNotebook = parseTagBlock(rawReply, 'NOTEBOOK_UPDATE');
  if (updatedNotebook) {
    saveNotebook(updatedNotebook);
  }
  sessionCtx.lastExploreAt = Date.now();
  saveSessionContext(sessionCtx);

  const bubbleMsg = parseTagBlock(rawReply, 'BUBBLE_REPLY') || stripAllTags(rawReply)
    || (en ? `Explored your workspace folders and updated my Knowledge Notebook~ ${persona.icon}` : `我已经去桌面和项目目录逛了一圈，把新发现都记进我的小手账里啦~ ${persona.icon}`);
  if (!silent) {
    await postToPet('/roast', {
      title: `${en ? '🧭 Notebook Updated' : '🧭 资料圈手账已整理'} [${shortModelBadge(exploreModel)}]`,
      text: bubbleMsg,
      memoryStats: { turns: sessionCtx.recentTurns.length, compacts: sessionCtx.compactCount }
    });
  }
}

// ============================================================================
// 2. 自动 / 手动 /compact 上下文压缩引擎
// ============================================================================
async function runCompactContext(auth, reqObj, sessionCtx, keepRecentCount = 2) {
  const en = isEnglish(reqObj);
  const persona = getPersonaProfile(reqObj);
  if (sessionCtx.recentTurns.length === 0 && !sessionCtx.compactedSummary) {
    return en ? `No recent context yet — nothing to compact~ ${persona.icon}` : `当前临时会话还没有积累上下文，暂时无需压缩哦~ ${persona.icon}`;
  }

  const turnsToCompact = keepRecentCount > 0 && sessionCtx.recentTurns.length > keepRecentCount
    ? sessionCtx.recentTurns.slice(0, sessionCtx.recentTurns.length - keepRecentCount)
    : sessionCtx.recentTurns.slice();
  const keptTurns = keepRecentCount > 0 && sessionCtx.recentTurns.length > keepRecentCount
    ? sessionCtx.recentTurns.slice(sessionCtx.recentTurns.length - keepRecentCount)
    : [];

  const historyText = turnsToCompact
    .map((t, i) => `${i + 1}. [${t.time}] (${t.type === 'roast' ? `${en ? 'Screen' : '看屏'}:${t.window}` : (en ? 'Chat' : '对话')}) ${t.user ? `User:"${t.user}" | ` : ''}Pet:"${t.assistant}"`)
    .join('\n');

  const curNotebook = loadNotebook();
  const compactPrompt = en
    ? `You are the desktop pet's /compact memory compressor.
Merge [Previous Compact Summary] and [Recent Turns] into a dense summary (<200 words) inside <COMPACT_SUMMARY>...</COMPACT_SUMMARY> in English. Keep key tasks, decisions, and recurring jokes; drop filler. Do NOT invoke tools.

[Previous Compact Summary]:
${sessionCtx.compactedSummary || '(None)'}

[Recent Turns]:
${historyText}

[Notebook]:
${curNotebook ? curNotebook.slice(0, 1200) : '(None)'}`
    : `你是桌宠的记忆压缩器（正在执行 /compact 指令）。
请将【旧的核心记忆摘要】与【待压缩的近期对话/看屏吐槽记录】合并压缩成一段高密度、保留核心信息的摘要（不超过 350 字）：
- 必须保留：用户近期做过的事、正在推进的任务流变、聊过的关键问题结论、有意思的连续吐槽梗；
- 剔除：重复的语气词与过时琐碎细节。

【旧的核心记忆摘要】：
${sessionCtx.compactedSummary || '（无）'}

【待压缩的记录】：
${historyText}

【当前资料圈手账】：
${curNotebook ? curNotebook.slice(0, 1500) : '（无）'}

请将压缩后的核心上下文摘要包裹在 <COMPACT_SUMMARY>...</COMPACT_SUMMARY> 标签内输出。如果对话中还透露了值得长期补充进资料圈手账的新事实，可额外输出更新后的完整 <NOTEBOOK_UPDATE>...</NOTEBOOK_UPDATE>（若无需更新手账则省略该标签）。无需调用任何工具。`;

  const compactModel = normalizeAgyModel(reqObj.exploreModel || reqObj.agyModelTier, 'gemini-4-neon-low');
  const raw = await runEphemeralAgentTurn(
    auth,
    en ? '🗜️ Pet /compact Memory' : '🗜️ 桌宠 /compact 压缩上下文',
    compactModel,
    compactPrompt,
    35000,
    reqObj.ephemeralCleanupMode,
    Math.max(3, Number(reqObj.compactThreshold) || 6)
  );
  const newSummary = parseTagBlock(raw, 'COMPACT_SUMMARY') || stripAllTags(raw);
  const nbUpdate = parseTagBlock(raw, 'NOTEBOOK_UPDATE');
  if (nbUpdate) saveNotebook(nbUpdate);

  if (newSummary) {
    sessionCtx.compactedSummary = newSummary;
    sessionCtx.recentTurns = keptTurns;
    sessionCtx.compactCount = (sessionCtx.compactCount || 0) + 1;
    saveSessionContext(sessionCtx);
  }
  return sessionCtx.compactedSummary;
}

// ============================================================================
// 3. 带连续记忆 + 资料圈手账 + 自由延伸阅读的看屏锐评 & 桌面问答
// ============================================================================
async function runRoastOrChat(auth, reqObj, sessionCtx) {
  const en = isEnglish(reqObj);
  const roots = Array.isArray(reqObj.knowledgeRoots) && reqObj.knowledgeRoots.length > 0
    ? reqObj.knowledgeRoots
    : [path.join(os.homedir(), 'Desktop'), path.resolve(PLUGIN_ROOT, '..')];

  let notebookMd = loadNotebook();
  const twelveHours = 12 * 3600 * 1000;
  if (!notebookMd || (Date.now() - (sessionCtx.lastExploreAt || 0) > twelveHours)) {
    logMsg('Notebook empty or stale, running silent autonomous explore first...');
    try {
      await runAutonomousExplore(auth, reqObj, sessionCtx, true);
      notebookMd = loadNotebook();
    } catch (e) {
      logMsg(`Initial explore warning: ${e.message}`);
    }
  }

  const memoryBlock = formatMemoryPromptBlock(sessionCtx, notebookMd, reqObj);
  const persona = getPersonaProfile(reqObj);
  const radarBrief = scanRootRadar(roots);
  const imgFileFwd = String(reqObj.imagePath || '').replace(/\\/g, '/');
  const isRoast = reqObj.mode === 'roast';

  const promptText = en
    ? (isRoast
      ? `${persona.roastEn}
${memoryBlock}

[Workspace Directory Radar]:
${radarBrief}

Task [Screen Vision Roast]:
1. First call read_file on the screenshot: ${imgFileFwd} (active window: "${reqObj.windowTitle || 'Desktop'}" / ${reqObj.processName || 'explorer'}).
2. Optionally read any relevant workspace file listed above for deeper context.
3. Combine visual observation, notebook, and continuous context (do NOT repeat previous jokes) into 1-2 crisp, witty English sentences (under 55 words) inside <BUBBLE_REPLY>...</BUBBLE_REPLY>. Never call shell commands.`
      : `${persona.chatEn}
${memoryBlock}

[Workspace Directory Radar]:
${radarBrief}

The user sent you a message from the desktop pod: "${reqObj.prompt}"
Answer warmly and concisely in English (under 75 words) inside <BUBBLE_REPLY>...</BUBBLE_REPLY>. You may use read_file on workspace docs if helpful. Never call shell commands.`)
    : (isRoast
      ? `${persona.roastZh}
${memoryBlock}

【资料圈实时目录雷达（供你随时自由延伸阅读）】：
${radarBrief}

现在执行【看屏锐评】：
1. 请务必先调用 read_file 查看当前屏幕截图：${imgFileFwd}（当前焦点窗口：「${reqObj.windowTitle || '桌面'}」 / 进程 ${reqObj.processName || 'explorer'}）。
2. 如果你看到屏幕内容与资料圈里的某个文档/项目有关，或者你想顺手翻看资料圈里某个最近修改的文档来丰富吐槽细节，你可以自主调用 read_file（或 aibai_read_doc）去翻阅它！若有了新发现，可顺带输出 <NOTEBOOK_UPDATE>更新后的完整手账</NOTEBOOK_UPDATE>。
3. 结合你的《资料圈手账》和【最近连续上下文】（注意前后呼应，比如对比他上次在干嘛、现在又在干嘛，绝不重复刚才说过的老梗），在 <BUBBLE_REPLY>...</BUBBLE_REPLY> 标签内输出 1~2 句鲜活有梗的中文锐评（70字以内）。不要调用命令工具。`
      : `${persona.chatZh}
${memoryBlock}

【资料圈实时目录雷达（如需查资料回答用户问题，你可以自主调用 read_file 去翻阅桌面或项目里的文档！）】：
${radarBrief}

用户刚刚在桌面休眠舱向你发来消息：「${reqObj.prompt}」
请结合你的连续上下文记忆（如有需要可先自由调用 read_file 查阅相关文件，有新收获可输出 <NOTEBOOK_UPDATE>...</NOTEBOOK_UPDATE>），在 <BUBBLE_REPLY>...</BUBBLE_REPLY> 标签内用简短亲切的中文（90字以内）回答用户。不要调用命令工具。`);

  const chosenModel = isRoast
    ? normalizeAgyModel(reqObj.visionModel || reqObj.agyModelTier, 'gemini-4-hydrogen-low')
    : normalizeAgyModel(reqObj.chatModel || reqObj.agyModelTier, 'gemini-4-neon-low');

  const rawReply = await runEphemeralAgentTurn(
    auth,
    isRoast ? (en ? '🚀 Pet Screen Vision' : '🚀 桌宠连续记忆看屏') : (en ? '🚀 Pet Chat' : '🚀 桌宠连续记忆对话'),
    chosenModel,
    promptText,
    45000,
    reqObj.ephemeralCleanupMode,
    Math.max(3, Number(reqObj.compactThreshold) || 6)
  );

  const nbUpdate = parseTagBlock(rawReply, 'NOTEBOOK_UPDATE');
  if (nbUpdate) saveNotebook(nbUpdate);

  const replyText = parseTagBlock(rawReply, 'BUBBLE_REPLY') || stripAllTags(rawReply);
  if (!replyText) throw new Error(en ? 'Empty reply from model' : '未能提取到有效回复');

  const nowStr = new Date().toTimeString().slice(0, 5);
  sessionCtx.totalTurns = (sessionCtx.totalTurns || 0) + 1;
  sessionCtx.recentTurns.push({
    time: nowStr,
    type: isRoast ? 'roast' : 'chat',
    window: isRoast ? `${reqObj.windowTitle || 'Desktop'} (${reqObj.processName || ''})` : '',
    user: isRoast ? '' : String(reqObj.prompt || ''),
    assistant: replyText
  });
  saveSessionContext(sessionCtx);

  const threshold = Math.max(3, Number(reqObj.compactThreshold) || 6);
  let autoCompacted = false;
  if (sessionCtx.recentTurns.length >= threshold) {
    logMsg(`Reached compactThreshold (${sessionCtx.recentTurns.length}/${threshold}), running auto /compact...`);
    try {
      await runCompactContext(auth, reqObj, sessionCtx, 2);
      autoCompacted = true;
    } catch (ce) {
      logMsg(`Auto /compact warning: ${ce.message}`);
    }
  }

  const badge = shortModelBadge(chosenModel);
  const tagSuffix = autoCompacted
    ? (en ? ` [${badge} | Auto /compact #${sessionCtx.compactCount}]` : ` [${badge} | 已自动 /compact #${sessionCtx.compactCount}]`)
    : (en ? ` [${badge} | Mem ${sessionCtx.recentTurns.length}/${threshold}]` : ` [${badge} | 记忆 ${sessionCtx.recentTurns.length}/${threshold}]`);

  const outObj = {
    title: (isRoast ? (en ? '👀 Screen Vision' : '👀 看屏锐评') : `💬 ${persona.petName}`) + tagSuffix,
    text: replyText,
    memoryStats: { turns: sessionCtx.recentTurns.length, compacts: sessionCtx.compactCount },
    timestamp: Date.now()
  };

  fs.mkdirSync(BRIDGE_DIR, { recursive: true });
  fs.writeFileSync(REPLY_FILE, JSON.stringify(outObj, null, 2), 'utf8');
  await postToPet('/roast', outObj);
}

async function runViaCustomApiWithMemory(reqObj, sessionCtx) {
  const en = isEnglish(reqObj);
  const apiUrl = (reqObj.customApiUrl || 'https://generativelanguage.googleapis.com/v1beta/openai/chat/completions').trim();
  const apiKey = (reqObj.customApiKey || '').trim();
  const model = (reqObj.customApiModel || 'gemini-2.5-flash').trim();
  if (!apiKey) throw new Error(en ? 'API Key missing — enter a free Google AI Studio key or custom key in Settings.' : '未填写 API Key，请在设置台填入 Google AI Studio 免费 Gemini Key 或其他平台 Key');

  const isRoast = reqObj.mode === 'roast';
  const notebookMd = loadNotebook();
  const memoryBlock = formatMemoryPromptBlock(sessionCtx, notebookMd, reqObj);
  const persona = getPersonaProfile(reqObj);

  const sysPrompt = en
    ? `${persona.customEn}\n${memoryBlock}\nReply briefly in natural English under 60 words.`
    : `${persona.customZh}\n${memoryBlock}\n请用75字以内的简短中文直接回复，保持与最近上下文前后呼应。`;
  const userContent = [];
  if (isRoast) {
    userContent.push({
      type: 'text',
      text: en
        ? `Active window: "${reqObj.windowTitle || 'Desktop'}" (${reqObj.processName || 'explorer'}). Comment playfully on this screenshot using your memory notes in 1-2 English sentences.`
        : `当前焦点窗口：「${reqObj.windowTitle || '桌面'}」(${reqObj.processName || 'explorer'})。请结合屏幕截图与你的记忆手账，用1~2句鲜活有梗的中文锐评用户正在干嘛。`
    });
    if (reqObj.imagePath && fs.existsSync(reqObj.imagePath)) {
      const b64 = fs.readFileSync(reqObj.imagePath).toString('base64');
      userContent.push({
        type: 'image_url',
        image_url: { url: `data:image/png;base64,${b64}` }
      });
    }
  } else {
    userContent.push({ type: 'text', text: String(reqObj.prompt || '') });
  }

  const body = JSON.stringify({
    model,
    messages: [
      { role: 'system', content: sysPrompt },
      { role: 'user', content: userContent }
    ],
    max_tokens: 260
  });

  const u = new URL(apiUrl);
  const client = u.protocol === 'https:' ? https : http;
  const replyText = await new Promise((resolve, reject) => {
    const req = client.request(
      u,
      {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${apiKey}`,
          'Content-Length': Buffer.byteLength(body)
        },
        timeout: 18000
      },
      (res) => {
        let raw = '';
        res.setEncoding('utf8');
        res.on('data', (c) => { raw += c; });
        res.on('end', () => {
          try {
            const parsed = JSON.parse(raw);
            const msg = parsed?.choices?.[0]?.message?.content || '';
            if (msg) resolve(stripAllTags(msg.trim()));
            else reject(new Error(raw.slice(0, 140)));
          } catch (e) {
            reject(e);
          }
        });
      }
    );
    req.on('error', reject);
    req.on('timeout', () => { req.destroy(); reject(new Error(en ? 'API request timed out' : 'API 请求超时')); });
    req.write(body);
    req.end();
  });

  const nowStr = new Date().toTimeString().slice(0, 5);
  sessionCtx.totalTurns = (sessionCtx.totalTurns || 0) + 1;
  sessionCtx.recentTurns.push({
    time: nowStr,
    type: isRoast ? 'roast' : 'chat',
    window: isRoast ? `${reqObj.windowTitle || 'Desktop'} (${reqObj.processName || ''})` : '',
    user: isRoast ? '' : String(reqObj.prompt || ''),
    assistant: replyText
  });
  const threshold = Math.max(3, Number(reqObj.compactThreshold) || 6);
  if (sessionCtx.recentTurns.length > threshold) {
    sessionCtx.recentTurns = sessionCtx.recentTurns.slice(sessionCtx.recentTurns.length - threshold);
  }
  saveSessionContext(sessionCtx);

  const outObj = {
    title: `${isRoast ? (en ? '👀 Vision Roast' : '👀 视觉锐评') : (en ? '💬 Pet Reply' : '💬 桌宠回复')} [${en ? 'API' : '独立API'} | ${en ? 'Mem' : '记忆'} ${sessionCtx.recentTurns.length}/${threshold}]`,
    text: replyText,
    timestamp: Date.now()
  };
  fs.mkdirSync(BRIDGE_DIR, { recursive: true });
  fs.writeFileSync(REPLY_FILE, JSON.stringify(outObj, null, 2), 'utf8');
  await postToPet('/roast', outObj);
}

async function main() {
  const reqFile = process.argv[2];
  if (!reqFile || !fs.existsSync(reqFile)) return;
  const reqObj = readJsonClean(reqFile);
  const en = isEnglish(reqObj);
  const mode = String(reqObj.mode || 'roast').toLowerCase();
  logMsg(`Bridge invoked: mode=${mode}, lang=${en ? 'en' : 'zh'}`);

  const sessionCtx = loadSessionContext();

  if (mode === 'memory_status') {
    const nb = loadNotebook();
    const pad2 = (n) => String(n).padStart(2, '0');
    const formatTs = (ms) => {
      const d = new Date(ms);
      return `${d.getFullYear()}-${pad2(d.getMonth() + 1)}-${pad2(d.getDate())} ${pad2(d.getHours())}:${pad2(d.getMinutes())}`;
    };
    const lastExploreStr = sessionCtx.lastExploreAt > 0
      ? formatTs(sessionCtx.lastExploreAt)
      : (en ? 'Never' : '未探索');

    const overviewSection = en
      ? [
          '【Overview】',
          `- Active Turns: ${sessionCtx.recentTurns.length}  |  Total Turns: ${sessionCtx.totalTurns}`,
          `- /compact Count: ${sessionCtx.compactCount}  |  Last Explore: ${lastExploreStr}`,
          `- Knowledge Notebook: ${nb ? `${nb.length} chars` : 'Empty'}`
        ].join('\n')
      : [
          '【记忆总览】',
          `- 活跃上下文：${sessionCtx.recentTurns.length} 轮  |  累计对话：${sessionCtx.totalTurns} 轮`,
          `- /compact 压缩次数：${sessionCtx.compactCount} 次  |  最近探索：${lastExploreStr}`,
          `- 《资料圈手账》字数：${nb ? `${nb.length} 字` : '未建立'}`
        ].join('\n');

    const compactedSection = en
      ? `【Compacted Long-Term Memory (#${sessionCtx.compactCount})】\n${sessionCtx.compactedSummary || 'No /compact summary yet.'}`
      : `【核心压缩长期记忆 (#${sessionCtx.compactCount})】\n${sessionCtx.compactedSummary || '尚未触发过 /compact 压缩，积攒几轮对话后可点击压缩提炼长期记忆~'}`;

    const recentList = sessionCtx.recentTurns.length > 0
      ? sessionCtx.recentTurns.map((t, idx) => {
          const kind = t.type === 'roast'
            ? (en ? `Screen: ${t.window || 'Desktop'}` : `看屏: ${t.window || '桌面'}`)
            : (en ? 'Chat' : '对话');
          const lines = [`${idx + 1}. [${t.time || '--:--'}] (${kind})`];
          if (t.user) lines.push(`   ${en ? 'User' : '你'}: ${t.user}`);
          if (t.assistant) lines.push(`   ${en ? 'Pet' : '回应'}: ${t.assistant}`);
          return lines.join('\n');
        }).join('\n\n')
      : (en ? 'No active recent turns yet.' : '当前暂无活跃短期会话记录。');
    const recentSection = en
      ? `【Recent Active Context (${sessionCtx.recentTurns.length})】\n${recentList}`
      : `【最近活跃上下文 (${sessionCtx.recentTurns.length} 轮)】\n${recentList}`;

    const notebookSection = en
      ? `【Knowledge Notebook】\n${nb || 'Not built yet. Click "🧭 Explore" to scan your workspace into a structured notebook.'}`
      : `【资料圈手账】\n${nb || '尚未生成手账，点击快捷栏「🧭探索」即可自动翻阅整理资料圈哦~'}`;

    await postToPet('/roast', {
      display: 'memory_panel',
      title: en
        ? `🧠 Memory & Notebook (${sessionCtx.recentTurns.length} active · ${sessionCtx.compactCount} compacts · Notebook ${nb ? nb.length + ' chars' : 'empty'})`
        : `🧠 会话记忆与手账 (${sessionCtx.recentTurns.length}轮活跃 · 压缩${sessionCtx.compactCount}次 · 手账${nb ? nb.length + '字' : '未建'})`,
      text: [overviewSection, compactedSection, recentSection, notebookSection].join('\n\n')
    });
    return;
  }

  if (mode === 'clear_memory') {
    saveSessionContext({
      compactedSummary: '',
      compactCount: 0,
      totalTurns: 0,
      lastExploreAt: sessionCtx.lastExploreAt || 0,
      recentTurns: []
    });
    await postToPet('/roast', {
      title: en ? '🧹 Session Memory Cleared' : '🧹 临时会话记忆已清空',
      text: en
        ? 'Short-term chat & screen context cleared! (Your curated Knowledge Notebook stays safe~)'
        : '对话与看屏的短期上下文已重置！（我自己整理的《资料圈手账》依然保留着哦~）'
    });
    return;
  }

  if (String(reqObj.roastEngine || '').toLowerCase() === 'custom_api' && reqObj.customApiKey) {
    try {
      await runViaCustomApiWithMemory(reqObj, sessionCtx);
      logMsg(`Mode=${mode} completed OK via custom_api`);
    } catch (err) {
      logMsg(`Error in custom_api mode=${mode}: ${err.message || err}`);
      const apiIcon = getPersonaProfile(reqObj).icon;
      await postToPet('/roast', {
        title: en ? `${apiIcon} External API Notice` : `${apiIcon} 外部 API 调用提示`,
        text: `${en ? 'Custom API error: ' : '调用自定义 API 接口时遇到小状况：'}${err.message || err}`
      });
    }
    return;
  }

  let auth;
  try {
    auth = await resolveLiveLsAuth();
  } catch (authErr) {
    logMsg(`LS discovery failed: ${authErr.message}`);
    await postToPet('/roast', {
      title: en ? '🚀 Antigravity Pet Notice' : '🚀 桌宠休眠舱提示',
      text: en
        ? 'No running Antigravity client detected. Please open an Antigravity window first, or configure a free Gemini API key in Settings! ☕'
        : (authErr.message || String(authErr))
    });
    return;
  }

  try {
    if (mode === 'explore') {
      await runAutonomousExplore(auth, reqObj, sessionCtx, false);
    } else if (mode === 'compact') {
      const sum = await runCompactContext(auth, reqObj, sessionCtx, 1);
      await postToPet('/roast', {
        title: en
          ? `🗜️ /compact Complete (#${sessionCtx.compactCount})`
          : `🗜️ /compact 完成 (第 ${sessionCtx.compactCount} 次压缩)`,
        text: sum ? sum.slice(0, 140) : (en ? 'Context compacted cleanly!' : '上下文已精简压缩完毕！'),
        memoryStats: { turns: sessionCtx.recentTurns.length, compacts: sessionCtx.compactCount }
      });
    } else {
      await runRoastOrChat(auth, reqObj, sessionCtx);
    }
    logMsg(`Mode=${mode} completed OK`);
  } catch (err) {
    logMsg(`Error in mode=${mode}: ${err.message || err}`);
    await postToPet('/roast', {
      title: en ? '🚀 Pet Bridge Notice' : '🚀 桌宠通讯小提示',
      text: `${en ? 'Local Antigravity call hit a snag: ' : '调用本地 Antigravity 时遇到小状况：'}${err.message || err}`
    });
  }
}

main()
  .then(() => process.exit(0))
  .catch(() => process.exit(0));
