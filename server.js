const http = require('http');
const fs = require('fs');
const path = require('path');
const JsObfuscator = require('javascript-obfuscator');
const levels = require('./levels');
const css = require('css-tree');

function obfuscateCss(source) {
  // Preserve declaration values, including URLs, calc() and custom properties.
  const tree = css.parse(source, { parseValue: false });
  // Keep selector names intact so HTML and JS can use the original identifiers.
  return css.generate(tree);
}

const PORT = process.env.PORT || 3000;
const MAX = 5 * 1024 * 1024;

function saveOutput(relative, code, root = path.join(__dirname, 'outputs')) {
  if (typeof relative !== 'string' || !/\.(?:c?js|css)$/i.test(relative)) throw Error('Expected a JavaScript or CSS path.');
  const parts = relative.split('/');
  if (parts.length < 2 || parts.some(part =>
    !part || /[\\:*?"<>|\x00-\x1f]|[. ]$/.test(part) ||
    /^(con|prn|aux|nul|com\d|lpt\d)(\.|$)/i.test(part)
  )) throw Error('Invalid folder or file name.');

  const filename = parts.pop();
  let directory = root;
  for (const part of ['', ...parts]) {
    directory = path.join(directory, part);
    if (!fs.existsSync(directory)) fs.mkdirSync(directory);
    if (!fs.lstatSync(directory).isDirectory()) throw Error('Invalid output directory.');
  }
  const temp = path.join(directory, require('crypto').randomUUID() + '.tmp');
  fs.writeFileSync(temp, code, { flag: 'wx' });
  try {
    fs.renameSync(temp, path.join(directory, filename));
  } finally {
    fs.rmSync(temp, { force: true });
  }
  return 'outputs/' + relative;
}

function send(res, code, body, type = 'application/json') {
  res.writeHead(code, { 'Content-Type': type + '; charset=utf-8' });
  res.end(type === 'application/json' ? JSON.stringify(body) : body);
}

function transform({ code, level, target, relativePath, language }) {
  const isCss = relativePath === undefined ? language === 'css' : /\.css$/i.test(relativePath);
  if (!isCss && !Object.hasOwn(levels, level)) throw Error('Unknown level.');
  return !code.trim() ? '' : isCss ? obfuscateCss(code) : JsObfuscator.obfuscate(code, {
    ...levels[level],
    target: target === 'node' ? 'node' : 'browser'
  }).getObfuscatedCode();
}

module.exports = { transform, saveOutput };

if (require.main === module) http.createServer((req, res) => {
  const host = req.headers.host;
  if (![ 'localhost:' + PORT, '127.0.0.1:' + PORT ].includes(host) ||
      (req.headers.origin && req.headers.origin !== 'http://' + host)) {
    return send(res, 403, { error: 'Local requests only.' });
  }
  if (req.method === 'GET' && req.url === '/') {
    return send(res, 200, fs.readFileSync(path.join(__dirname, 'public/index.html')), 'text/html');
  }
  if (req.method !== 'POST' || req.url !== '/obfuscate') return send(res, 404, { error: 'Not found' });
  if (!(req.headers['content-type'] || '').startsWith('application/json')) {
    return send(res, 415, { error: 'Send JSON.' });
  }

  const chunks = [];
  let size = 0;
  req.on('data', c => {
    size += c.length;
    if (size <= MAX) chunks.push(c);
  });
  req.on('end', () => {
    if (size > MAX) return send(res, 413, { error: 'File is larger than 5 MB.' });
    try {
      const { code, level, target, relativePath, language } = JSON.parse(Buffer.concat(chunks).toString());
      if (typeof code !== 'string' || (relativePath === undefined && !code.trim())) {
        return send(res, 400, { error: 'Add some code first.' });
      }
      const started = Date.now();
      const out = transform({ code, level, target, relativePath, language });
      const result = relativePath === undefined ? { code: out } : { code: out, saved: saveOutput(relativePath, out) };
      send(res, 200, { ...result, ms: Date.now() - started });
    } catch (e) {
      send(res, 400, { error: e.message });
    }
  });
}).listen(PORT, '127.0.0.1', () => console.log(`Open http://localhost:${PORT}`));
