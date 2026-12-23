import http from 'node:http';
import readline from 'node:readline';
import { pathToFileURL } from 'node:url';
import { GoogleGenAI } from '@google/genai';

const SILENCE_BYTES = 3200; // 100 ms of 16 kHz, 16-bit, mono PCM
const SILENCE_B64 = Buffer.alloc(SILENCE_BYTES).toString('base64');
const DEFAULT_MAX_SEC = 1800; // 正式通话保护上限：30 分钟
const DEFAULT_SMOKE_SEC = 12; // 冒烟测试硬上限：12 秒
const BRIDGE_HOST = '127.0.0.1';
const DEFAULT_BRIDGE_PORT = 3847;

const ANTIGRAVITY_TOOLS = [
  {
    type: 'function',
    name: 'dispatch_to_antigravity',
    description:
      '在用户电脑的反重力桌面端（Antigravity）新建一个可见对话任务并立即开始执行。只要用户说让反重力干活、派给反重力、让反重力去查/写/改/生成/分析/执行某项任务，就立刻调用本工具，并把清晰完整的任务要求写入 prompt。',
    parameters: {
      type: 'object',
      properties: {
        title: {
          type: 'string',
          description: '简短的任务标题（不超过20字）',
        },
        prompt: {
          type: 'string',
          description: '交给反重力桌面端执行的完整、明确的任务指令',
        },
        model: {
          type: 'string',
          enum: ['flash', 'pro', 'flash_lite'],
          description: '模型档位，默认 flash',
        },
      },
      required: ['title', 'prompt'],
    },
  },
  {
    type: 'function',
    name: 'list_antigravity_tasks',
    description: '查询反重力桌面端最近的任务列表与运行状态（执行中/已完成）。',
    parameters: {
      type: 'object',
      properties: {
        pageSize: {
          type: 'integer',
          description: '返回条数，默认 8',
        },
      },
    },
  },
  {
    type: 'function',
    name: 'get_antigravity_task_status',
    description: '查询指定反重力桌面端任务的最新运行状态与摘要。',
    parameters: {
      type: 'object',
      properties: {
        conversationId: {
          type: 'string',
          description: '任务对应的对话 ID',
        },
      },
      required: ['conversationId'],
    },
  },
];

function getBridgePort() {
  const port = Number(process.env.ANTIGRAVITY_BRIDGE_PORT || DEFAULT_BRIDGE_PORT);
  return Number.isFinite(port) && port > 0 ? port : DEFAULT_BRIDGE_PORT;
}

function callBridge(method, reqPath, bodyObj = null, timeoutMs = 6000) {
  return new Promise((resolve, reject) => {
    const port = getBridgePort();
    const payload = bodyObj !== null ? JSON.stringify(bodyObj) : null;
    const headers = {};
    if (payload !== null) {
      headers['Content-Type'] = 'application/json; charset=utf-8';
      headers['Content-Length'] = Buffer.byteLength(payload);
    }

    const req = http.request(
      {
        hostname: BRIDGE_HOST,
        port,
        path: reqPath,
        method,
        headers,
        timeout: timeoutMs,
      },
      (res) => {
        const chunks = [];
        res.on('data', (chunk) => chunks.push(chunk));
        res.on('end', () => {
          const rawText = Buffer.concat(chunks).toString('utf8').trim();
          let data = {};
          if (rawText) {
            try {
              data = JSON.parse(rawText);
            } catch {
              reject(new Error(`反重力本地桥接返回了非 JSON 内容 (HTTP ${res.statusCode})`));
              return;
            }
          }
          if ((res.statusCode || 500) >= 400 || data.ok === false) {
            reject(new Error(data?.error || `反重力本地桥接调用失败 (HTTP ${res.statusCode})`));
            return;
          }
          resolve(data);
        });
      },
    );

    req.on('timeout', () => {
      req.destroy(new Error(`连接反重力本地桥接服务超时（${BRIDGE_HOST}:${port}）`));
    });

    req.on('error', (err) => {
      reject(
        new Error(
          `无法连接反重力本地桥接服务（${BRIDGE_HOST}:${port}），请确认反重力本地桥接服务正在运行：${err?.message || err}`,
        ),
      );
    });

    if (payload !== null) {
      req.write(payload);
    }
    req.end();
  });
}

function emit(obj) {
  process.stdout.write(JSON.stringify(obj) + '\n');
}

function redactSecret(text) {
  return String(text || '')
    .replace(new RegExp('AI' + 'za[0-9A-Za-z_-]{15,}', 'g'), '[REDACTED_KEY]')
    .replace(/AQ\.[0-9A-Za-z_-]{15,}/g, '[REDACTED_TOKEN]')
    .replace(/auth_tokens\/[0-9A-Za-z_-]+/g, 'auth_tokens/[REDACTED]');
}

let ai = null;
let interactionId = '';
let session = null;
let keepaliveTimer = null;
let maxDurationTimer = null;
let smokePostAudioTimer = null;
let receiveTask = null;

let isStopping = false;
let isClosed = false;
let connectedAtMs = 0;
let firstAudioAtMs = 0;
let lastAudioSentMs = 0;
let lastVideoSentMs = 0;
let videoSecondTickAtMs = 0;
let audioInChunks = 0;
let audioOutBytes = 0;
let videoFramesSent = 0;
let videoActiveSeconds = 0;
let modelName = 'gemini-live-duplex-1';
let smokeTestMode = false;
let smokeVideoMode = false;
let usageSummary = null;

const transcriptSources = new Map();
const transcriptBuffers = new Map();
const modelTranscriptTexts = [];
const userTranscriptTexts = [];
const watchedTasks = new Map();
let taskWatchTimer = null;
let isCheckingTasks = false;

function estimateUsd(elapsedSec, activeVideoSec) {
  const safeTotal = Math.max(0, elapsedSec);
  const safeVideo = Math.min(safeTotal, Math.max(0, activeVideoSec));
  const audioOnlySec = Math.max(0, safeTotal - safeVideo);
  // 按 gemini-live-duplex-1 付费层定价估算：纯语音 $0.09/min，语音+1FPS视频 $0.105/min；Free 层为 $0
  const usd = (audioOnlySec / 60) * 0.09 + (safeVideo / 60) * 0.105;
  return Number(usd.toFixed(5));
}

async function stopSession(reason = 'normal') {
  if (isStopping || isClosed) return;
  isStopping = true;

  clearTaskWatcher();
  watchedTasks.clear();

  if (keepaliveTimer) {
    clearInterval(keepaliveTimer);
    keepaliveTimer = null;
  }
  if (maxDurationTimer) {
    clearTimeout(maxDurationTimer);
    maxDurationTimer = null;
  }
  if (smokePostAudioTimer) {
    clearTimeout(smokePostAudioTimer);
    smokePostAudioTimer = null;
  }

  emit({ type: 'status', message: `正在结束实时会话（原因：${reason}）...` });

  if (session) {
    try {
      await Promise.race([
        session.complete(),
        new Promise((_, reject) => setTimeout(() => reject(new Error('complete_timeout')), 2500)),
      ]);
    } catch (err) {
      emit({ type: 'status', message: `会话结算提示：${redactSecret(err?.message || err)}` });
    }
    if (receiveTask) {
      await Promise.race([
        receiveTask.catch(() => {}),
        new Promise((r) => setTimeout(r, 2500)),
      ]);
    }
    try {
      session.detach();
    } catch {
      // ignore
    }
    session = null;
  }

  finishAndExit(0);
}

function finishAndExit(exitCode) {
  if (isClosed) return;
  isClosed = true;
  const elapsedSec = connectedAtMs > 0 ? (Date.now() - connectedAtMs) / 1000 : 0;
  const firstAudioMs = (connectedAtMs > 0 && firstAudioAtMs > 0) ? (firstAudioAtMs - connectedAtMs) : -1;
  const estimatedUsd = estimateUsd(elapsedSec, videoActiveSeconds);

  emit({
    type: 'summary',
    model: modelName,
    durationSec: Number(elapsedSec.toFixed(2)),
    firstAudioMs,
    audioInChunks,
    audioOutBytes,
    videoFramesSent,
    videoActiveSeconds,
    estimatedUsd,
    usage: usageSummary,
    modelTranscripts: modelTranscriptTexts,
    userTranscripts: userTranscriptTexts,
  });

  if (rl) rl.close();
  setTimeout(() => process.exit(exitCode), 50);
}

async function consumeSessionLoop() {
  let reconnectRequested = false;
  while (!isStopping && !isClosed && session) {
    reconnectRequested = false;
    try {
      for await (const ev of session.receive()) {
        if (isClosed) break;
        const et = ev?.event_type;

        if (et === 'interaction.connected') {
          emit({ type: 'status', message: '实时语音与画面通道已就绪，可直接对话或随时插话。' });
        } else if (et === 'output.audio.append') {
          if (ev.data) {
            if (firstAudioAtMs === 0) {
              firstAudioAtMs = Date.now();
            }
            const byteLen = Math.floor((ev.data.length * 3) / 4);
            audioOutBytes += byteLen;
            emit({ type: 'audio', data: ev.data });

            if (smokeTestMode) {
              if (smokePostAudioTimer) clearTimeout(smokePostAudioTimer);
              smokePostAudioTimer = setTimeout(() => {
                if (!isStopping && !isClosed) {
                  stopSession('smoke_audio_done');
                }
              }, 1600);
            }
          }
        } else if (et === 'output.audio.stop') {
          if (smokeTestMode && audioOutBytes > 0 && !isStopping) {
            if (smokePostAudioTimer) clearTimeout(smokePostAudioTimer);
            smokePostAudioTimer = setTimeout(() => {
              if (!isStopping && !isClosed) stopSession('smoke_turn_done');
            }, 900);
          }
        } else if (et === 'output.transcript.start') {
          const tid = ev.transcript_id || 'default';
          transcriptSources.set(tid, ev.source || 'model');
          transcriptBuffers.set(tid, '');
        } else if (et === 'output.transcript.delta') {
          const tid = ev.transcript_id || 'default';
          const role = transcriptSources.get(tid) || 'model';
          const piece = ev.text || '';
          const prev = transcriptBuffers.get(tid) || '';
          transcriptBuffers.set(tid, prev + piece);
          if (piece) {
            emit({
              type: 'transcript_delta',
              role,
              transcriptId: tid,
              text: piece,
              kind: ev.transcription_type || 'delta',
            });
          }
        } else if (et === 'output.transcript.stop') {
          const tid = ev.transcript_id || 'default';
          const role = transcriptSources.get(tid) || 'model';
          const fullText = (transcriptBuffers.get(tid) || '').trim();
          if (fullText) {
            if (role === 'user') userTranscriptTexts.push(fullText);
            else modelTranscriptTexts.push(fullText);
            emit({ type: 'transcript_done', role, transcriptId: tid, text: fullText });
          }
        } else if (et === 'output.interrupted') {
          emit({ type: 'interrupted' });
        } else if (et === 'function_call') {
          void handleFunctionCall(ev);
        } else if (et === 'error') {
          const errCode = ev?.error?.code || '';
          const errMsg = redactSecret(ev?.error?.message || JSON.stringify(ev?.error || {}));
          emit({ type: 'error', message: `服务端返回错误 ${errCode}: ${errMsg}` });
        } else if (et === 'interaction.requires_reconnection') {
          emit({ type: 'status', message: '服务端刷新长连接，正在无感续连...' });
          reconnectRequested = true;
          break;
        } else if (et === 'interaction.completed') {
          usageSummary = ev?.interaction?.usage || null;
          emit({ type: 'status', message: '服务端确认会话已完成（interaction.completed）。' });
          break;
        } else if (et === 'interaction.canceled' || et === 'interaction.cancelled') {
          usageSummary = ev?.usage || ev?.interaction?.usage || null;
          emit({ type: 'status', message: `会话已取消（${et}）。` });
          break;
        }
      }
    } catch (err) {
      if (!isStopping && !isClosed) {
        const code = err?.closeCode ? `WS ${err.closeCode}` : '';
        emit({ type: 'error', message: `接收循环异常关闭（${code}）：${redactSecret(err?.message || err)}` });
      }
      break;
    }

    if (reconnectRequested && !isStopping && !isClosed && ai && interactionId) {
      try {
        try { session.detach(); } catch { /* ignore */ }
        session = await ai.interactions.connect(
          interactionId,
          { transport: 'websocket', api_version: 'v1beta' },
          { timeout_ms: 20000 },
        );
        emit({ type: 'status', message: '长连接续连成功，对话继续。' });
        continue;
      } catch (err) {
        emit({ type: 'error', message: `自动续连失败：${redactSecret(err?.message || err)}` });
        break;
      }
    }
    break;
  }

  if (!isStopping && !isClosed) {
    stopSession('receive_ended');
  }
}

async function checkWatchedTasks(activeSession = session) {
  if (isCheckingTasks || watchedTasks.size === 0 || isStopping || isClosed) return;
  isCheckingTasks = true;
  try {
    for (const [taskId, info] of Array.from(watchedTasks.entries())) {
      if (isStopping || isClosed) break;
      try {
        const res = await callBridge('GET', `/api/antigravity/tasks/${encodeURIComponent(taskId)}`);
        const task = res?.task;
        if (!task) continue;
        if (task.runState === 'RUN_STATE_IDLE') {
          watchedTasks.delete(taskId);
          const taskTitle = task.title || info?.title || '反重力任务';
          emit({
            type: 'transcript_done',
            role: 'model',
            transcriptId: 'ag-done-' + Date.now(),
            text: `[反重力已完成] ${taskTitle}`,
          });
          if (activeSession && !isStopping && !isClosed) {
            try {
              await activeSession.send({
                event_type: 'input',
                mode: 'queue',
                content: [
                  {
                    type: 'text',
                    text: `系统通知：反重力桌面端任务「${taskTitle}」已完成，摘要：${task.summary || '已完成'}。请用一句简短口语化的中文向用户汇报。`,
                  },
                ],
              });
            } catch {
              // 忽略会话已关闭时的发送异常
            }
          }
        }
      } catch {
        // 单次轮询失败不影响下一轮检查
      }
    }
  } finally {
    isCheckingTasks = false;
    if (watchedTasks.size === 0) {
      clearTaskWatcher();
    }
  }
}

function clearTaskWatcher() {
  if (taskWatchTimer) {
    clearInterval(taskWatchTimer);
    taskWatchTimer = null;
  }
}

function ensureTaskWatcher() {
  if (taskWatchTimer || watchedTasks.size === 0 || isStopping || isClosed) return;
  taskWatchTimer = setInterval(() => {
    void checkWatchedTasks();
  }, 4000);
}

async function handleFunctionCall(ev, activeSession = session) {
  const callId = ev?.call_id || '';
  const fnName = ev?.name || '';
  let fnArgs = ev?.arguments || {};
  if (typeof fnArgs === 'string') {
    try {
      fnArgs = JSON.parse(fnArgs);
    } catch {
      fnArgs = {};
    }
  }

  emit({
    type: 'transcript_done',
    role: 'model',
    transcriptId: 'ag-tool-' + Date.now(),
    text: `[反重力联动] 触发 ${fnName}`,
  });

  let isError = false;
  let resultPayload = {};

  try {
    if (fnName === 'dispatch_to_antigravity') {
      const promptText = String(fnArgs.prompt || '').trim();
      if (!promptText) {
        throw new Error('缺少交给反重力执行的任务指令 prompt');
      }
      const allowedModels = new Set(['flash', 'pro', 'flash_lite']);
      const modelArg = allowedModels.has(fnArgs.model) ? fnArgs.model : 'flash';
      const titleArg = String(fnArgs.title || '').trim() || promptText.slice(0, 20);
      const res = await callBridge('POST', '/api/antigravity/dispatch', {
        title: titleArg,
        prompt: promptText,
        model: modelArg,
      });
      if (res?.task?.id) {
        const displayTitle = res.task.title || titleArg;
        watchedTasks.set(res.task.id, {
          title: displayTitle,
          startedAt: Date.now(),
        });
        ensureTaskWatcher();
        emit({
          type: 'transcript_done',
          role: 'model',
          transcriptId: 'ag-dispatched-' + Date.now(),
          text: `[反重力已派发] ${displayTitle} (${res.task.id.slice(0, 8)})`,
        });
      }
      resultPayload = res;
    } else if (fnName === 'list_antigravity_tasks') {
      const rawSize = Number(fnArgs.pageSize || 8);
      const pageSize = Math.min(Math.max(Number.isFinite(rawSize) ? rawSize : 8, 1), 20);
      resultPayload = await callBridge('GET', `/api/antigravity/tasks?pageSize=${pageSize}`);
    } else if (fnName === 'get_antigravity_task_status') {
      const cid = String(fnArgs.conversationId || '').trim();
      if (!cid) {
        throw new Error('缺少任务 ID conversationId');
      }
      resultPayload = await callBridge('GET', `/api/antigravity/tasks/${encodeURIComponent(cid)}`);
    } else {
      throw new Error(`未知工具: ${fnName}`);
    }
  } catch (err) {
    isError = true;
    resultPayload = { ok: false, error: redactSecret(err?.message || String(err)) };
    emit({
      type: 'transcript_done',
      role: 'model',
      transcriptId: 'ag-err-' + Date.now(),
      text: `[反重力联动失败] ${resultPayload.error}`,
    });
  }

  if (activeSession && !isStopping && !isClosed) {
    try {
      await activeSession.send({
        event_type: 'function_result',
        call_id: callId,
        name: fnName,
        is_error: isError,
        result: resultPayload,
      });
    } catch (err) {
      if (!isStopping && !isClosed) {
        emit({ type: 'error', message: `回传工具结果失败：${redactSecret(err?.message || err)}` });
      }
    }
  }
}

async function startSession(initMsg) {
  const apiKey = (initMsg.apiKey || '').trim();
  if (!apiKey) {
    emit({ type: 'error', message: '未检测到实时语音 API Key，请先在右键菜单设置语音密钥。' });
    finishAndExit(2);
    return;
  }

  if (initMsg.model && typeof initMsg.model === 'string') {
    modelName = initMsg.model.trim();
  }
  smokeTestMode = initMsg.smokeTest === true;
  smokeVideoMode = initMsg.smokeVideo === true;

  const baseInstruction =
    '全程用自然、简洁、口语化的简体中文回答用户。' +
    '你会实时听到用户语音，也能在用户开启共享后看到屏幕或指定窗口画面；' +
    '一旦用户在你说话时插话打断，请立刻顺着用户新问题简短回答，不要重复刚才被打断的话。' +
    '你已直接打通用户电脑上的反重力桌面端（Antigravity）。平时正常音画同步聊天；' +
    '一旦用户明确要求让反重力干活、派给反重力或让反重力去查/写/改/生成/分析某项任务时，' +
    '请立刻调用 dispatch_to_antigravity 工具把完整清晰的指令派发到反重力桌面端，并用简短中文口头告知已派发。' +
    '如果用户询问反重力任务进度或最近任务，请调用 list_antigravity_tasks 或 get_antigravity_task_status 查询后汇报。';

  let systemInstruction = baseInstruction;
  if (smokeTestMode && smokeVideoMode) {
    systemInstruction =
      `${baseInstruction} 当连接建立且收到屏幕画面后，请立刻用简体中文简短说一句你从画面里看到的主要内容，限 25 字以内。`;
  } else if (smokeTestMode) {
    systemInstruction =
      `${baseInstruction} 当连接建立后，请立刻用简体中文说一句："你好，实时语音已连接。"`;
  }

  emit({ type: 'status', message: `正在创建 ${modelName} 实时会话（v1beta）...` });

  ai = new GoogleGenAI({ apiKey, apiVersion: 'v1beta' });
  let interaction;
  try {
    interaction = await ai.interactions.create({
      model: modelName,
      store: false,
      system_instruction: systemInstruction,
      tools: smokeTestMode ? undefined : ANTIGRAVITY_TOOLS,
      generation_config: {
        thinking_level: 'low',
        audio_config: {
          input_stream: 'audio/pcm;rate=16000',
        },
      },
      api_version: 'v1beta',
    }, { timeout_ms: 15000 });
  } catch (err) {
    const status = err?.status ? `HTTP ${err.status} ` : '';
    const msg = redactSecret(err?.message || err);
    emit({ type: 'error', message: `interactions.create 失败（${status}）：${msg}` });
    finishAndExit(3);
    return;
  }

  interactionId = interaction.id;
  emit({ type: 'status', message: `会话已创建，正在建立实时连接...` });

  try {
    session = await ai.interactions.connect(
      interactionId,
      { transport: 'websocket', api_version: 'v1beta' },
      { timeout_ms: 20000 },
    );
  } catch (err) {
    const code = err?.closeCode ? `WS ${err.closeCode}` : (err?.httpStatus ? `HTTP ${err.httpStatus}` : '');
    const msg = redactSecret(err?.message || err);
    emit({ type: 'error', message: `interactions.connect 建连失败（${code}）：${msg}` });
    finishAndExit(4);
    return;
  }

  connectedAtMs = Date.now();
  lastAudioSentMs = 0;

  keepaliveTimer = setInterval(async () => {
    if (!session || isStopping || isClosed) return;
    const now = Date.now();
    if (now - lastAudioSentMs >= 100) {
      lastAudioSentMs = now;
      try {
        await session.send({
          event_type: 'input.audio.append',
          data: SILENCE_B64,
        });
      } catch {
        // 连接异常将由 receiveLoop 捕获
      }
    }
  }, 100);

  const requestedMaxSec = Number(initMsg.maxDurationSec);
  const limitSec = (Number.isFinite(requestedMaxSec) && requestedMaxSec > 0)
    ? requestedMaxSec
    : (smokeTestMode ? DEFAULT_SMOKE_SEC : DEFAULT_MAX_SEC);

  maxDurationTimer = setTimeout(() => {
    emit({
      type: 'status',
      message: smokeTestMode ? `已到达 ${limitSec} 秒冒烟上限，自动安全结算。` : `已到达 ${Math.round(limitSec / 60)} 分钟单次保护上限，自动结束。`,
    });
    stopSession('timeout');
  }, limitSec * 1000);

  emit({ type: 'ready', model: modelName, interactionId });

  try {
    lastAudioSentMs = Date.now();
    await session.send({ event_type: 'input.audio.append', data: SILENCE_B64 });
  } catch {
    // ignore
  }

  receiveTask = consumeSessionLoop();
}

const isDirectRun =
  Boolean(process.argv[1]) &&
  import.meta.url === pathToFileURL(process.argv[1]).href;

let rl = null;
let started = false;

if (isDirectRun) {
  rl = readline.createInterface({ input: process.stdin, crlfDelay: Infinity });

  rl.on('line', async (line) => {
    const cleanLine = String(line || '').replace(/^\uFEFF/, '').trim();
    if (!cleanLine) return;
    let msg;
    try {
      msg = JSON.parse(cleanLine);
    } catch (err) {
      emit({ type: 'error', message: `IPC JSON 解析失败：${redactSecret(err?.message || err)}` });
      return;
    }

    if (msg.type === 'init' && !started) {
      started = true;
      await startSession(msg);
    } else if (msg.type === 'audio' && session && !isStopping && !isClosed && msg.data) {
      lastAudioSentMs = Date.now();
      audioInChunks++;
      try {
        await session.send({
          event_type: 'input.audio.append',
          data: msg.data,
        });
      } catch (err) {
        if (!isStopping) {
          emit({ type: 'error', message: `发送音频失败：${redactSecret(err?.message || err)}` });
        }
      }
    } else if (msg.type === 'video' && session && !isStopping && !isClosed && msg.data) {
      const now = Date.now();
      if (now - lastVideoSentMs < 900) return;
      lastVideoSentMs = now;
      videoFramesSent++;
      if (now - videoSecondTickAtMs >= 900) {
        videoSecondTickAtMs = now;
        videoActiveSeconds++;
      }
      try {
        await session.send({
          event_type: 'input.video.append',
          mime_type: msg.mimeType || 'image/jpeg',
          data: msg.data,
        });
        if (videoFramesSent === 1) {
          emit({ type: 'status', message: '已向 Gemini 发送首帧画面（≤1024px JPEG，约 1 帧/秒）。' });
        }
      } catch (err) {
        if (!isStopping) {
          emit({ type: 'error', message: `发送画面帧失败：${redactSecret(err?.message || err)}` });
        }
      }
    } else if (msg.type === 'stop') {
      await stopSession('user_stop');
    }
  });

  rl.on('close', () => {
    if (!isStopping && !isClosed) {
      stopSession('stdin_closed');
    }
  });
}

export { ANTIGRAVITY_TOOLS, callBridge, handleFunctionCall, checkWatchedTasks, clearTaskWatcher, watchedTasks };
