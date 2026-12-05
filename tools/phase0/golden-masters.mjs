#!/usr/bin/env node
// Phase 0 / M0-05 — Golden-master harness for the legacy analytics screens.
//
// Records the *structured content* of the matrix pages (table cells, field values,
// headings) and of the JSON chart/indicator endpoints. Phase 5 compares the Laravel
// implementation against these fixtures.
//
//   BP_USER=… BP_PASS=… node tools/phase0/golden-masters.mjs record --label base
//   BP_USER=… BP_PASS=… node tools/phase0/golden-masters.mjs verify --label base
//
// Credentials come only from the environment; they are never written to disk.
// Volatile values (timestamps, session ids, viewport-dependent canvas attributes)
// are normalised away so the fixtures stay stable between runs.
import { chromium } from 'playwright';
import fs from 'node:fs/promises';
import crypto from 'node:crypto';
import path from 'node:path';

const BASE = process.env.BP_BASE_URL || 'https://bplaboral.free.nf';
const FIXTURES = 'artifacts/phase0/golden';

const PAGES = [
  { slug: 'matriz-nomina-adm',      url: '/matriz-nomina/?ca=1' },
  { slug: 'matriz-nomina-taller',   url: '/matriz-nomina/?ca=2' },
  { slug: 'matriz-jerarquizacion',  url: '/matriz-jerarquizacion/?ca=1' },
  { slug: 'matriz-resultados',      url: '/matriz-resultados/?ca=1&as=1' },
  { slug: 'matriz-percentiles',     url: '/matriz-resultados/percentiles.php?ca=1' },
  { slug: 'matriz-indicadores',     url: '/matriz-resultados/indicadores.php?ca=1' },
  { slug: 'matriz-beneficios',      url: '/matriz-beneficios/' },
  { slug: 'matriz-desempeno',       url: '/matriz-desempeno/?ca=1' },
  { slug: 'cargos-adm',             url: '/cargos/?ca=1' },
  { slug: 'cargos-taller',          url: '/cargos/?ca=2' },
];

const ENDPOINTS = [
  { slug: 'json-nomina-grafica',           url: '/matriz-nomina/datos_grafica.php' },
  { slug: 'json-jerarquizacion-grafica',   url: '/matriz-jerarquizacion/datos_grafica.php' },
  { slug: 'json-jerarquizacion-indicadores', url: '/matriz-jerarquizacion/datos_indicadores.php' },
  { slug: 'json-resultados-grafica',       url: '/matriz-resultados/datos_grafica.php' },
  { slug: 'json-resultados-indicadores',   url: '/matriz-resultados/datos_indicadores.php' },
  { slug: 'json-desempeno-grafica',        url: '/matriz-desempeno/datos_grafica.php' },
];

const sha = (v) => crypto.createHash('sha256').update(v).digest('hex');

function normalise(text) {
  return text
    .replace(/\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}:\d{2}/g, '<TS>')
    .replace(/\d{2}\/\d{2}\/\d{4}/g, '<DATE>')
    .replace(/\b[a-f0-9]{32,}\b/gi, '<HEX>')
    .replace(/width="\d+" height="\d+"/g, 'width="<W>" height="<H>"')
    .replace(/\s+/g, ' ')
    .trim();
}

async function structured(page) {
  return page.evaluate(() => {
    const tables = [...document.querySelectorAll('table')].map((t) => ({
      headers: [...t.querySelectorAll('thead th')].map((th) => th.textContent.trim()),
      rows: [...t.querySelectorAll('tbody tr')].map((tr) =>
        [...tr.querySelectorAll('td')].map((td) => td.textContent.trim())),
    }));
    const fields = [...document.querySelectorAll('input[name],select[name],textarea[name]')]
      .map((el) => [el.getAttribute('name'), el.type === 'checkbox' ? String(el.checked) : el.value])
      .filter(([n]) => n);
    const headings = [...document.querySelectorAll('h1,h2,h3')].map((h) => h.textContent.trim());
    return { title: document.title, headings, tables, fields };
  });
}

async function login(page) {
  const user = process.env.BP_USER, pass = process.env.BP_PASS;
  if (!user || !pass) {
    console.error('BP_USER and BP_PASS are required'); process.exit(2);
  }
  await page.goto(`${BASE}/login/`, { waitUntil: 'networkidle', timeout: 60000 });
  await page.fill('input[name="email"]', user);
  await page.fill('input[name="password"]', pass);
  await Promise.all([
    page.waitForURL((u) => !u.pathname.includes('/login'), { timeout: 60000 }).catch(() => {}),
    page.click('button[name="btn-login"]'),
  ]);
  if (page.url().includes('/login')) throw new Error('login failed — check credentials');
}

async function main() {
  const mode = process.argv[2] === 'verify' ? 'verify' : 'record';
  const labelIdx = process.argv.indexOf('--label');
  const label = labelIdx > -1 ? process.argv[labelIdx + 1] : 'base';
  const dir = path.join(FIXTURES, label);
  if (mode === 'record') await fs.mkdir(dir, { recursive: true });

  const browser = await chromium.launch({ headless: true });
  const ctx = await browser.newContext({ viewport: { width: 1600, height: 1200 } });
  const page = await ctx.newPage();
  await login(page);

  const manifest = { base: BASE, label, mode, ranAt: new Date().toISOString(), items: {}, mismatches: [] };

  for (const item of [...PAGES, ...ENDPOINTS]) {
    const file = path.join(dir, `${item.slug}.json`);
    try {
      if (item.url.includes('datos_')) {
        const resp = await page.request.get(BASE + item.url);
        const body = await resp.text();
        const normalised = normalise(body);
        const sig = sha(normalised);
        const entry = { url: item.url, kind: 'json', status: resp.status(), sha256: sig, bytes: body.length };
        if (mode === 'record') await fs.writeFile(file, JSON.stringify({ ...entry, body: normalised }, null, 2));
        else {
          const prev = JSON.parse(await fs.readFile(file, 'utf8'));
          if (prev.sha256 !== sig) manifest.mismatches.push({ slug: item.slug, expected: prev.sha256, actual: sig });
        }
        manifest.items[item.slug] = entry;
      } else {
        const resp = await page.goto(BASE + item.url, { waitUntil: 'networkidle', timeout: 60000 });
        await page.waitForTimeout(1500);
        const data = await structured(page);
        const sig = sha(JSON.stringify({ tables: data.tables, fields: data.fields }));
        const entry = { url: item.url, kind: 'page', status: resp?.status(), finalUrl: page.url(),
                        sha256: sig, tables: data.tables.length, fields: data.fields.length };
        if (mode === 'record') await fs.writeFile(file, JSON.stringify({ ...entry, data }, null, 2));
        else {
          const prev = JSON.parse(await fs.readFile(file, 'utf8'));
          if (prev.sha256 !== sig) manifest.mismatches.push({ slug: item.slug, expected: prev.sha256, actual: sig });
        }
        manifest.items[item.slug] = entry;
      }
      console.log(`${mode === 'record' ? 'recorded' : 'checked '} ${item.slug.padEnd(30)} ${manifest.items[item.slug].sha256.slice(0, 12)}`);
    } catch (e) {
      manifest.items[item.slug] = { url: item.url, error: e.message.split('\n')[0] };
      console.log(`FAILED   ${item.slug}: ${e.message.split('\n')[0]}`);
    }
  }

  manifest.mismatches.length
    ? console.log(`\n${manifest.mismatches.length} mismatch(es) — parity broken`)
    : console.log('\n0 mismatches');

  await fs.writeFile(path.join(dir, mode === 'record' ? 'manifest.json' : `verify-${Date.now()}.json`),
    JSON.stringify(manifest, null, 2));
  await browser.close();
  process.exit(mode === 'verify' && manifest.mismatches.length ? 1 : 0);
}

await main();
