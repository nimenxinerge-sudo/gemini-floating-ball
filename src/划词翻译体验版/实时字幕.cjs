const rl = require('node:readline').createInterface({ input: process.stdin });
const emit = (kind, text, finished = false) => console.log(JSON.stringify({ kind, text, finished }));
let ws, ready = false, timer, ended = false;
function send(data) { ws.send(JSON.stringify(data)); }
function finish() {
  if (ended) return;
  ended = true;
  clearTimeout(timer);
  if (ws && ws.readyState < 2) ws.close();
  rl.close();
  process.stdin.pause();
}
rl.on('line', line => {
  let data;
  try { data = JSON.parse(line); } catch { return; }
  if (!ws && data.key) {
    const endpoint = 'wss://generativelanguage.googleapis.com/ws/google.ai.generativelanguage.v1beta.GenerativeService.BidiGenerateContent';
    ws = new WebSocket(endpoint + '?key=' + encodeURIComponent(data.key));
    timer = setTimeout(() => { emit('error', '连接超时'); finish(); }, 15000);
    ws.onopen = () => send({setup: {
      model:'models/gemini-4-live-translate',
      inputAudioTranscription:{}, outputAudioTranscription:{},
      generationConfig:{responseModalities:['AUDIO'], translationConfig:{targetLanguageCode:data.target, echoTargetLanguage:false}}
    }});
    ws.onmessage = async ({data}) => {
      const msg = JSON.parse(typeof data === 'string' ? data : await data.text());
      if (msg.setupComplete) { clearTimeout(timer); ready = true; emit('ready', '正在监听电脑声音'); }
      const content = msg.serverContent;
      if (content?.inputTranscription) emit('source', content.inputTranscription.text || '', content.inputTranscription.finished === true);
      if (content?.outputTranscription) emit('target', content.outputTranscription.text || '', content.outputTranscription.finished === true);
      if (msg.error) { emit('error', 'API 状态 ' + (msg.error.status || msg.error.code)); finish(); }
      if (msg.goAway) emit('status', '连接即将到期，请准备重新开始');
    };
    ws.onerror = () => emit('status', '连接异常，请检查网络');
    ws.onclose = e => { if (!ended) { emit('error', '字幕连接已结束（' + e.code + '），可重新开始'); finish(); } };
  } else if (ready && data.audio && ws.readyState === WebSocket.OPEN) {
    if (ws.bufferedAmount < 256000) send({realtimeInput:{audio:{mimeType:'audio/pcm;rate=16000',data:data.audio}}});
  }
});
rl.on('close', finish);
