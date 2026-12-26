import { execFile } from 'node:child_process';
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const PLUGIN_ROOT = path.resolve(__dirname, '..');
const ENV_ROOT = path.resolve(PLUGIN_ROOT, '..', `${path.basename(PLUGIN_ROOT)}_Env`);
const APP_DATA_DIR = path.join(ENV_ROOT, 'appdata');
const BRIDGE_DIR = path.join(APP_DATA_DIR, 'bridge');
const EPHEMERAL_STATE_FILE = path.join(BRIDGE_DIR, 'ephemeral-convs.json');
const PORT = 47821;
const TASK_NAME = 'AntigravityPetLauncher';

function isEnLocale() {
  try {
    const cfgPath = path.join(APP_DATA_DIR, 'config.json');
    if (fs.existsSync(cfgPath)) {
      const cfg = JSON.parse(fs.readFileSync(cfgPath, 'utf8').replace(/^\uFEFF/, ''));
      return String(cfg.Language || '').toLowerCase().startsWith('en');
    }
  } catch {}
  return false;
}

function saveLsAuthFromEnv() {
  try {
    const address = process.env.ANTIGRAVITY_LS_ADDRESS || '';
    const csrfToken = process.env.ANTIGRAVITY_CSRF_TOKEN || '';
    const projectId = process.env.ANTIGRAVITY_PROJECT_ID || '';
    const appDataDir = process.env.ANTIGRAVITY_APP_DATA_DIR || '';
    if (!address || !csrfToken) return;
    fs.mkdirSync(BRIDGE_DIR, { recursive: true });
    fs.writeFileSync(
      path.join(BRIDGE_DIR, 'ls-auth.json'),
      JSON.stringify({ address, csrfToken, projectId, appDataDir, updatedAt: Math.floor(Date.now() / 1000) }, null, 2),
      'utf8'
    );
  } catch {}
}

function readStdin(timeoutMs = 180) {
  return new Promise((resolve) => {
    let data = '';
    const timer = setTimeout(() => resolve(data), timeoutMs);
    process.stdin.setEncoding('utf8');
    process.stdin.on('data', (chunk) => { data += chunk; });
    process.stdin.on('end', () => { clearTimeout(timer); resolve(data); });
    process.stdin.on('error', () => { clearTimeout(timer); resolve(data); });
  });
}

function checkHealth(timeoutMs = 180) {
  return new Promise((resolve) => {
    const req = http.get({ hostname: '127.0.0.1', port: PORT, path: '/health', timeout: timeoutMs }, (res) => {
      res.resume();
      resolve(res.statusCode === 200);
    });
    req.on('timeout', () => { req.destroy(); resolve(false); });
    req.on('error', () => resolve(false));
  });
}

function postJson(urlPath, payload, timeoutMs = 240) {
  return new Promise((resolve) => {
    const body = JSON.stringify(payload);
    const req = http.request(
      {
        hostname: '127.0.0.1',
        port: PORT,
        path: urlPath,
        method: 'POST',
        headers: {
          'Content-Type': 'application/json; charset=utf-8',
          'Content-Length': Buffer.byteLength(body)
        },
        timeout: timeoutMs
      },
      (res) => {
        res.resume();
        resolve(true);
      }
    );
    req.on('timeout', () => { req.destroy(); resolve(false); });
    req.on('error', () => resolve(false));
    req.write(body);
    req.end();
  });
}

function ensurePetLaunched() {
  return new Promise((resolve) => {
    execFile('schtasks.exe', ['/Run', '/TN', TASK_NAME], { timeout: 1500, windowsHide: true }, () => resolve());
  });
}

function formatToolActivity(toolName, toolInput, en = false) {
  const name = String(toolName || '').toLowerCase();
  const filePath = toolInput?.Path || toolInput?.path || '';
  const baseName = filePath ? path.basename(String(filePath)) : '';

  if (name.includes('run_command') || name.includes('command')) {
    const summary = toolInput?.toolSummary || toolInput?.CommandLine || (en ? 'Terminal command' : '终端指令');
    return {
      toolType: 'geek',
      message: en
        ? `🧱 Chalkboard & Blocks running: ${String(summary).slice(0, 34)}`
        : `🧱 积木工程 & 黑板公式推演: ${String(summary).slice(0, 34)}`
    };
  }
  if (name.includes('write_file') || name.includes('plan') || name.includes('subagent') || name.includes('workflow')) {
    return {
      toolType: 'geek',
      message: en
        ? `🧱 Building block architecture: ${baseName || toolName || 'module'}`
        : `🧱 正在搭积木城堡构建模块: ${baseName || toolName || '新模块'}`
    };
  }
  if (name.includes('search') || name.includes('grep') || name.includes('find') || name.includes('list') || name.includes('mcp')) {
    return {
      toolType: 'geek',
      message: en
        ? '🧱 Analyzing formulas on chalkboard...'
        : '🧱 黑板粉笔推演与检索分析中...'
    };
  }
  if (name.includes('edit_file')) {
    return {
      toolType: 'code',
      message: en
        ? `👓 Holo-keyboard editing: ${baseName || 'code file'}`
        : `👓 展开全息键盘编写: ${baseName || '代码文件'}`
    };
  }
  if (name.includes('read_file')) {
    return {
      toolType: 'code',
      message: en
        ? `👓 Inspecting file on holo-screen: ${baseName || 'file'}`
        : `👓 全息屏读取检视: ${baseName || '文件'}`
    };
  }
  return {
    toolType: 'code',
    message: en
      ? `👓 Executing: ${toolName || 'AI task'}`
      : `👓 正在执行: ${toolName || 'AI 协同任务'}`
  };
}

function isEphemeralPetHook(payload, evt) {
  try {
    if (Array.isArray(payload.tags) && payload.tags.includes('antigravity-pet-ephemeral')) {
      return true;
    }
    if (!fs.existsSync(EPHEMERAL_STATE_FILE)) return false;
    const raw = fs.readFileSync(EPHEMERAL_STATE_FILE, 'utf8').replace(/^\uFEFF/, '');
    const state = JSON.parse(raw);
    if (!state || typeof state !== 'object') return false;

    const now = Date.now();
    const convId = String(
      payload.conversationId ||
      payload.conversation_id ||
      payload.sessionId ||
      payload.session_id ||
      payload.cascadeId ||
      payload.cascade_id ||
      process.env.ANTIGRAVITY_CONVERSATION_ID ||
      ''
    ).trim();

    if (convId) {
      return Boolean(state.activeIds && Number(state.activeIds[convId]) > now);
    }

    if (evt === 'Stop') {
      if (now < (Number(state.inFlightUntil) || 0) || now < (Number(state.suppressStopUntil) || 0)) {
        return true;
      }
    }
  } catch {}
  return false;
}

async function main() {
  saveLsAuthFromEnv();
  const raw = await readStdin();
  let payload = {};
  try {
    if (raw && raw.trim()) payload = JSON.parse(raw);
  } catch {}

  const en = isEnLocale();
  const evt = payload.hookEventName || payload.hook_event_name || payload.event || '';
  if (isEphemeralPetHook(payload, evt)) {
    process.stdout.write('{}');
    return;
  }
  let alive = await checkHealth();
  if (!alive && (evt === 'SessionStart' || evt === 'PreInvocation')) {
    await ensurePetLaunched();
    alive = await checkHealth(350);
  }

  if (alive) {
    const convId = String(
      payload.conversationId ||
      payload.conversation_id ||
      payload.sessionId ||
      payload.session_id ||
      process.env.ANTIGRAVITY_CONVERSATION_ID ||
      ''
    ).trim();
    const errText = (() => {
      const rawErr = payload.error || payload.tool_error;
      if (!rawErr) return '';
      if (typeof rawErr === 'string') return rawErr.trim().slice(0, 120);
      if (typeof rawErr === 'object' && rawErr.message) return String(rawErr.message).trim().slice(0, 120);
      try { return JSON.stringify(rawErr).slice(0, 120); } catch { return ''; }
    })();

    if (evt === 'PreInvocation') {
      await postJson('/state', {
        conversationId: convId,
        state: 'thinking',
        toolType: 'think',
        message: en ? '🤔 Thinking through the next steps...' : '🤔 收到指令，正在托腮思考方案...'
      });
    } else if (evt === 'PostToolUse') {
      const hasErr = Boolean(payload.error || payload.tool_error);
      if (hasErr) {
        await postJson('/state', {
          conversationId: convId,
          state: 'blocked',
          message: errText
            ? (en ? `👻 Tool error: ${errText}` : `👻 工具报错：${errText}`)
            : (en ? '👻 Tool error! Pod smoking & flipping desk (┻━┻)' : '👻 工具报错啦！休眠舱冒黑烟灵魂出窍中 (┻━┻)')
        });
      } else {
        const toolName = payload.toolCall?.name || payload.tool_name || payload.toolName || '';
        const toolInput = payload.toolCall?.args || payload.tool_input || payload.toolInput || {};
        const info = formatToolActivity(toolName, toolInput, en);
        await postJson('/state', {
          conversationId: convId,
          state: info.toolType === 'geek' ? 'geek' : 'coding',
          toolType: info.toolType,
          isToolCall: true,
          message: info.message
        });
      }
    } else if (evt === 'Stop') {
      const reason = payload.terminationReason || '';
      const isErr = reason === 'ERROR' || Boolean(payload.error);
      if (isErr) {
        await postJson('/state', {
          conversationId: convId,
          state: 'blocked',
          message: errText
            ? (en ? `🚨 Task stopped with error: ${errText}` : `🚨 对话异常中断：${errText}`)
            : (en ? '👻 Task stopped with error — check Project Monitor~' : '👻 任务遇到报错，快打开「📡屏」查看详情~')
        });
      } else {
        await postJson('/state', {
          conversationId: convId,
          state: 'ready',
          message: en ? '🏆 Mission complete! Raising trophy & champagne 🥂✨' : '🏆 任务搞定！高举奖杯与香槟撒星星庆祝 🥂✨'
        });
      }
    }
  }

  process.stdout.write('{}');
}

main()
  .then(() => process.exit(0))
  .catch(() => {
    process.stdout.write('{}');
    process.exit(0);
  });
