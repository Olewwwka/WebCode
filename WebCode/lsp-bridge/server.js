import { spawn } from 'child_process';
import { WebSocketServer } from 'ws';
import {
  WebSocketMessageReader,
  WebSocketMessageWriter,
  toSocket,
} from 'vscode-ws-jsonrpc';
import {
  createMessageConnection,
  StreamMessageReader,
  StreamMessageWriter,
} from 'vscode-jsonrpc';

const wss = new WebSocketServer({ port: 3000 });
console.log('🚀 WebSocket LSP bridge running on ws://localhost:3000/omnisharp-lsp');

wss.on('connection', (socket, req) => {
  if (req.url !== '/omnisharp-lsp') {
    console.log('❌ Invalid path:', req.url);
    socket.close();
    return;
  }

  console.log('🔌 New client connected');

  // Создаём WebSocket reader/writer
  const reader = new WebSocketMessageReader(toSocket(socket));
  const writer = new WebSocketMessageWriter(toSocket(socket));

    const server = spawn('D:\\omnisharp-win-x64-net6.0\\OmniSharp.exe', ['-lsp'], {
        stdio: ['pipe', 'pipe', 'pipe']
    });
  server.stderr.on('data', (data) => {
    console.error('OmniSharp error:', data.toString());
  });

  server.on('exit', (code) => {
    console.error(`OmniSharp exited with code ${code}`);
    socket.close();
  });

  const lspReader = new StreamMessageReader(server.stdout);
  const lspWriter = new StreamMessageWriter(server.stdin);
  const connection = createMessageConnection(lspReader, lspWriter);

  // Пробрасываем сообщения между клиентом и LSP
  reader.listen((msg) => connection.sendNotification(msg.method, msg.params));
  connection.onNotification((method, params) => writer.write({ method, params }));

  connection.listen();
});
