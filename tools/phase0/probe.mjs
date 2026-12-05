// Phase 0 / M0-01: reachability + drift probe for the production app.
// Writes JSON to artifacts/phase0/; never prints full HTML.
import { chromium } from 'playwright';
import fs from 'node:fs/promises';

const BASE = process.env.BP_BASE_URL || 'https://bplaboral.free.nf';
const OUT = 'artifacts/phase0/m0-01-probe.json';

const PATHS = (process.env.BP_PROBE_PATHS ||
  '/login/,/registration/,/assets/css/style.css,/assets/css/adminlte.min.css,/assets/js/adminlte.min.js,/.git/config,/.git/HEAD,/layouts/dbconexion_pdo.php,/.env,/app%20(2).zip')
  .split(',');

const b = await chromium.launch({ headless: true });
const ctx = await b.newContext({ viewport: { width: 1440, height: 1000 } });
const results = [];

for (const path of PATHS) {
  const p = await ctx.newPage();
  const r = { path, status: null, finalUrl: null, bytes: 0, sha256: null, contentType: null,
              title: null, challenge: false, error: null };
  try {
    const resp = await p.goto(BASE + path, { waitUntil: 'domcontentloaded', timeout: 45000 });
    await p.waitForTimeout(1500);
    r.status = resp?.status() ?? null;
    r.finalUrl = p.url();
    r.contentType = resp ? resp.headers()['content-type'] || null : null;
    const body = await resp?.body().catch(() => null);
    const html = await p.content();
    r.bytes = body ? body.length : Buffer.byteLength(html);
    const crypto = await import('node:crypto');
    r.sha256 = crypto.createHash('sha256').update(body ?? Buffer.from(html)).digest('hex');
    r.title = await p.title().catch(() => null);
    r.challenge = /__test|slowAES|requires Javascript/.test(html);
    r.headings = await p.$$eval('h1,h2,h3', els => els.map(e => e.textContent.trim()).slice(0, 8)).catch(() => []);
    if (r.contentType?.includes('text/html')) {
      r.firstBytes = html.slice(0, 300).replace(/\s+/g, ' ');
    }
  } catch (e) { r.error = e.message.split('\n')[0]; }
  results.push(r);
  await p.close();
}

await fs.mkdir('artifacts/phase0', { recursive: true });
await fs.writeFile(OUT, JSON.stringify({ base: BASE, ranAt: new Date().toISOString(), results }, null, 2));
for (const r of results) {
  console.log(`${String(r.status ?? 'ERR').padEnd(4)} ${r.bytes.toString().padStart(7)}b ${r.sha256?.slice(0, 12) ?? '------------'} ${r.path}${r.error ? '  ERR: ' + r.error : ''}${r.challenge ? '  [challenge]' : ''}`);
}
await b.close();
