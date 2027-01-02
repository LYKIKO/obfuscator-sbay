const fs = require('node:fs');
const { transform, saveOutput } = require('./server');
const lines = require('node:readline').createInterface({ input: process.stdin });
lines.on('line', line => {
  try {
    const job = JSON.parse(line);
    if (job.source) job.code = fs.readFileSync(job.source, 'utf8');
    if (Buffer.byteLength(job.code) > 5 * 1024 * 1024) throw Error('File exceeds 5 MB.');
    const code = transform(job);
    if (job.source) saveOutput(job.relativePath, code, job.root);
    console.log(JSON.stringify({ result: job.source ? 'Saved' : code }));
  } catch (error) {
    console.log(JSON.stringify({ error: error.message }));
  }
});

// Desktop waits for dependencies and the input handler before sending source.
if (process.argv.includes('--ready')) console.log('ready');
