#!/usr/bin/env node
// B0-25 / B0-27 capture runner scaffold.
//
// Offline commands (no credentials, no network):
//   node tools/phase0/fixtures/capture-fixtures.mjs validate
//   node tools/phase0/fixtures/capture-fixtures.mjs plan --label TBD
//   node tools/phase0/fixtures/capture-fixtures.mjs plan --tenant 57 --json
//
// Live capture is deliberately gated. It requires all of:
//   --enable-live
//   --confirm-b0-01
//   --confirm-uat-decisions
//   --gates B0-07,B0-11
//   --uat-tenant <id>
//   --tenant <id>
//   BP_USER and BP_PASS in the environment
//
// Record mode is read-only by default: GET/HEAD/OPTIONS and the single login POST are allowed,
// everything else is blocked. --allow-mutations is an explicit opt-in for an approved
// disposable UAT save/reload test. Credentials, cookies and sensitive field values are
// redacted before anything is written to artifacts/. Screenshots are off by default; pass
// --screenshots only when visible page output is required and can be handled as tenant data.
import fs from 'node:fs/promises';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';
import {
  ROOT,
  CAPTURE_ROOT,
  REQUIRED_GATES,
  loadFixtures,
  validateAll,
  buildPlan,
  formatPlan,
} from './fixture-catalogue.mjs';

const BASE = process.env.BP_BASE_URL || 'https://bplaboral.free.nf';

const sha256 = (value) => crypto.createHash('sha256').update(value).digest('hex');

function normalise(text) {
  return String(text)
    .replace(/\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}:\d{2}/g, '<TS>')
    .replace(/\d{2}\/\d{2}\/\d{4}/g, '<DATE>')
    .replace(/\b[a-f0-9]{32,}\b/gi, '<HEX>')
    .replace(/width="\d+" height="\d+"/g, 'width="<W>" height="<H>"')
    .replace(/\s+/g, ' ')
    .trim();
}

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS']);
const REDACTED = '<REDACTED>';
const SENSITIVE_NAME_RE = /(?:pass(?:word)?|token|csrf|xsrf|session|auth|cookie|secret|api[_-]?key)/i;
const secretValues = new Set();
let redactionCount = 0;

function rememberSecret(value) {
  const text = value == null ? '' : String(value);
  if (text.length < 6) return;
  secretValues.add(text);
  const encoded = encodeURIComponent(text);
  if (encoded !== text) secretValues.add(encoded);
  const htmlEscaped = text
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
  if (htmlEscaped !== text) secretValues.add(htmlEscaped);
}

function redact(value) {
  let text = String(value ?? '');
  for (const secret of [...secretValues].sort((a, b) => b.length - a.length)) {
    if (!secret || secret === REDACTED) continue;
    if (!text.includes(secret)) continue;
    const parts = text.split(secret);
    redactionCount += parts.length - 1;
    text = parts.join(REDACTED);
  }
  return text;
}

function isSensitiveName(name) {
  return SENSITIVE_NAME_RE.test(String(name ?? ''));
}

function rememberStructuredSecrets(structured) {
  for (const field of structured.fields ?? []) {
    if (isSensitiveName(field.name) || isSensitiveName(field.id)) rememberSecret(field.value);
  }
  try {
    const url = new URL(structured.url);
    for (const [key, value] of url.searchParams) {
      if (isSensitiveName(key)) rememberSecret(value);
    }
  } catch {
    // about:blank and malformed URLs have no query secrets to collect.
  }
}

function rememberTextSecrets(text) {
  const patterns = [
    /<meta[^>]+(?:csrf|token|xsrf)[^>]*content=["']([^"']{6,})["']/gi,
    /(?:csrf|xsrf|token|session)[^"'\s=]{0,40}[=:]\s*["']([^"']{6,})["']/gi,
  ];
  for (const pattern of patterns) {
    for (const match of String(text).matchAll(pattern)) rememberSecret(match[1]);
  }
}

function redactStructured(value) {
  if (Array.isArray(value)) return value.map(redactStructured);
  if (value !== null && typeof value === 'object') {
    const output = {};
    for (const [key, item] of Object.entries(value)) {
      if (key === 'fields' && Array.isArray(item)) {
        output.fields = item.map((field) => {
          const copy = { ...field };
          copy.value = isSensitiveName(copy.name) || isSensitiveName(copy.id)
            ? REDACTED
            : redact(copy.value);
          return copy;
        });
      } else {
        output[key] = redactStructured(item);
      }
    }
    return output;
  }
  return typeof value === 'string' ? redact(value) : value;
}

function safeError(error) {
  const message = error instanceof Error ? error.message : String(error);
  return redact(message).split('\n')[0];
}

function safeBaseUrl(value) {
  try {
    const url = new URL(value);
    url.username = '';
    url.password = '';
    return url.toString();
  } catch {
    return redact(value);
  }
}

function isLoginPost(request) {
  try {
    const url = new URL(request.url());
    return request.method().toUpperCase() === 'POST' && /^\/login(?:\/|$|\/index\.php$)/i.test(url.pathname);
  } catch {
    return false;
  }
}

async function installRequestGuard(context, { allowMutations, currentFixture }) {
  const guard = {
    read_only: !allowMutations,
    login_complete: false,
    allowed_auth_posts: [],
    allowed_mutations: [],
    blocked: [],
  };
  await context.route('**/*', async (route) => {
    const request = route.request();
    const method = request.method().toUpperCase();
    const url = redact(request.url());
    if (SAFE_METHODS.has(method)) return route.continue();
    if (!guard.login_complete && isLoginPost(request)) {
      guard.allowed_auth_posts.push({ method, url });
      return route.continue();
    }
    if (allowMutations) {
      guard.allowed_mutations.push({ method, url });
      return route.continue();
    }
    guard.blocked.push({ method, url, fixture_id: currentFixture() });
    console.error(`BLOCKED ${method} ${url} (read-only capture; --allow-mutations is off)`);
    return route.abort('blockedbyclient');
  });
  return guard;
}

function parseArgs(argv) {
  const args = { _: [] };
  for (let i = 0; i < argv.length; i += 1) {
    const token = argv[i];
    if (!token.startsWith('--')) {
      args._.push(token);
      continue;
    }
    const eq = token.indexOf('=');
    if (eq > -1) {
      args[token.slice(2, eq)] = token.slice(eq + 1);
      continue;
    }
    const key = token.slice(2);
    const next = argv[i + 1];
    if (next !== undefined && !next.startsWith('--')) {
      args[key] = next;
      i += 1;
    } else {
      args[key] = true;
    }
  }
  return args;
}

function intArg(value, name) {
  if (value === undefined || value === true || value === '') return null;
  const parsed = Number(value);
  if (!Number.isInteger(parsed)) throw new Error(`--${name} must be an integer, got "${value}"`);
  return parsed;
}

function gateList(value) {
  if (value === undefined || value === true || value === '') return [];
  if (Array.isArray(value)) return value.flatMap(gateList);
  return String(value).split(',').map((gate) => gate.trim()).filter(Boolean);
}

async function writeJson(file, data) {
  await fs.mkdir(path.dirname(file), { recursive: true });
  await fs.writeFile(file, `${JSON.stringify(data, null, 2)}\n`);
}

function slugify(value) {
  return String(value)
    .replace(/^\//, '')
    .replace(/[^a-zA-Z0-9._-]+/g, '-')
    .replace(/-+/g, '-')
    .replace(/^-|-$/g, '')
    .slice(0, 80) || 'endpoint';
}

async function extractStructured(page) {
  return page.evaluate(() => {
    const text = (el) => (el?.textContent ?? '').trim().replace(/\s+/g, ' ');
    const tables = [...document.querySelectorAll('table')].map((table, index) => ({
      index,
      id: table.id || null,
      headers: [...table.querySelectorAll('thead th')].map((th) => text(th)),
      rows: [...table.querySelectorAll('tbody tr')].map((tr) =>
        [...tr.querySelectorAll('td')].map((td) => text(td))),
    }));
    const fields = [...document.querySelectorAll('input[name],select[name],textarea[name]')].map((el) => ({
      name: el.getAttribute('name'),
      id: el.id || null,
      type: el.tagName.toLowerCase() === 'select' ? 'select' : (el.type || el.tagName.toLowerCase()),
      value: el.value,
      checked: ['checkbox', 'radio'].includes(el.type) ? el.checked : undefined,
      readonly: el.readOnly === true,
      disabled: el.disabled === true,
    }));
    const headings = [...document.querySelectorAll('h1,h2,h3,h4')].map((el) => text(el));
    const exportLinks = [...document.querySelectorAll('a[href]')]
      .map((a) => ({ text: text(a), href: a.getAttribute('href') }))
      .filter((link) => /\.(xls|xlsx|csv|pdf)(\?|$)/i.test(link.href)
        || /export|excel|pdf|descargar/i.test(`${link.text} ${link.href}`));
    const canvases = [...document.querySelectorAll('canvas')].map((canvas) => ({
      id: canvas.id || null,
      width: canvas.width,
      height: canvas.height,
      ariaLabel: canvas.getAttribute('aria-label'),
    }));
    return {
      title: document.title,
      url: location.href,
      headings,
      summary: {
        puntaje: document.querySelector('#puntaje')?.value ?? null,
        grado: document.querySelector('#grado')?.value ?? null,
        puntajeTotal: text(document.querySelector('#puntajetotal')),
        gradoTotal: text(document.querySelector('#gradototal')),
        puntajeValorado: document.querySelector('#puntajevalorado')?.value ?? null,
        gradoValorado: document.querySelector('#gradovalorado')?.value ?? null,
      },
      fields,
      tables,
      canvases,
      exportLinks,
    };
  });
}

async function capturePage(page, url, dir, prefix, { screenshots = false } = {}) {
  const response = await page.goto(BASE + url, { waitUntil: 'networkidle', timeout: 60000 });
  await page.waitForTimeout(1000);
  const structuredRaw = await extractStructured(page);
  const rawHtml = await page.content();
  rememberStructuredSecrets(structuredRaw);
  rememberTextSecrets(rawHtml);
  const structured = redactStructured(structuredRaw);
  const html = redact(rawHtml);

  const htmlFile = `${prefix}.html`;
  const pngFile = `${prefix}.png`;
  const structuredFile = `${prefix}.json`;
  await fs.writeFile(path.join(dir, htmlFile), html);
  await writeJson(path.join(dir, structuredFile), structured);
  let screenshot = null;
  if (screenshots) {
    const png = await page.screenshot({ fullPage: true });
    await fs.writeFile(path.join(dir, pngFile), png);
    screenshot = { file: pngFile, bytes: png.length, sha256: sha256(png) };
  }

  return {
    url,
    status: response?.status() ?? null,
    final_url: redact(page.url()),
    title: structured.title,
    html: {
      file: htmlFile,
      bytes: Buffer.byteLength(html),
      sha256: sha256(html),
      normalised_sha256: sha256(normalise(html)),
      redacted: true,
    },
    screenshot,
    structured: {
      file: structuredFile,
      sha256: sha256(JSON.stringify(structured)),
      redacted: true,
      fields: structured.fields.length,
      tables: structured.tables.length,
      canvases: structured.canvases.length,
      export_links: structured.exportLinks.length,
      summary: structured.summary,
    },
  };
}

async function captureEndpoint(page, endpoint, dir, index) {
  const response = await page.request.get(BASE + endpoint);
  const raw = await response.text();
  rememberTextSecrets(raw);
  const redacted = redact(raw);
  const normalised = normalise(redacted);
  const file = `${String(index + 1).padStart(2, '0')}-${slugify(endpoint)}.json`;
  const record = {
    endpoint,
    status: response.status(),
    content_type: response.headers()['content-type'] ?? null,
    bytes: Buffer.byteLength(redacted),
    body_sha256: sha256(redacted),
    normalised_sha256: sha256(normalised),
    redacted: true,
    body: normalised,
  };
  await writeJson(path.join(dir, file), record);
  return { ...record, body: undefined, file };
}

async function login(page) {
  const user = process.env.BP_USER;
  const pass = process.env.BP_PASS;
  if (!user || !pass) throw new Error('BP_USER and BP_PASS are required for record mode');
  rememberSecret(user);
  rememberSecret(pass);
  await page.goto(`${BASE}/login/`, { waitUntil: 'networkidle', timeout: 60000 });
  await page.fill('input[name="email"]', user);
  await page.fill('input[name="password"]', pass);
  await Promise.all([
    page.waitForURL((url) => !url.pathname.includes('/login'), { timeout: 60000 }).catch(() => {}),
    page.click('button[name="btn-login"]'),
  ]);
  await page.waitForTimeout(1500);
  if (page.url().includes('/login')) throw new Error('login did not redirect (check BP_USER/BP_PASS)');
}

async function captureFixture(page, job, { readOnly = true, screenshots = false } = {}) {
  const dir = path.join(ROOT, job.output_dir);
  const pagesDir = path.join(dir, 'pages');
  const jsonDir = path.join(dir, 'json');
  await fs.mkdir(pagesDir, { recursive: true });
  await fs.mkdir(jsonDir, { recursive: true });

  const pages = [];
  for (let index = 0; index < job.page_urls.length; index += 1) {
    const prefix = `page-${String(index + 1).padStart(2, '0')}`;
    pages.push(await capturePage(page, job.page_urls[index], pagesDir, prefix, { screenshots }));
  }
  const endpoints = [];
  for (let index = 0; index < job.json_endpoints.length; index += 1) {
    endpoints.push(await captureEndpoint(page, job.json_endpoints[index], jsonDir, index));
  }

  const meta = {
    fixture_id: job.fixture_id,
    catalogue: job.catalogue,
    kind: job.kind,
    matrix: job.matrix,
    tenant_id: job.tenant_id,
    category: job.category,
    source_rows: job.source_rows,
    coverage_tags: job.coverage_tags,
    expected_edge_cases: job.expected_edge_cases,
    expected_observed: job.observed,
    page_urls: job.page_urls,
    json_endpoints: job.json_endpoints,
    captured_at: new Date().toISOString(),
    base: safeBaseUrl(BASE),
    security: { read_only: readOnly, redacted: true, screenshots },
    pages,
    endpoints,
    persisted_row: null,
    persisted_row_note: 'B0-25 requires a separate post-save DB row capture; this scaffold records page state only.',
  };
  await writeJson(path.join(dir, 'fixture.json'), meta);
  return meta;
}

async function cmdValidate(args) {
  const fixtures = await loadFixtures();
  const result = validateAll(fixtures);
  if (args.json) {
    console.log(JSON.stringify(result, null, 2));
  } else {
    console.log(`fixtures: ${result.counts.fixtures} (valuation=${result.counts.valuation.fixtures}, matrix=${result.counts.matrix.fixtures})`);
    console.log(`pages: ${result.counts.pages}; JSON endpoints: ${result.counts.jsonEndpoints}; skipped: ${result.counts.skipped}`);
    console.log(`errors: ${result.errors.length}; warnings: ${result.warnings.length}`);
    for (const error of result.errors) console.log(`ERROR ${error}`);
    for (const warning of result.warnings) console.log(`WARN  ${warning}`);
  }
  if (!result.ok) process.exitCode = 1;
}

async function cmdPlan(args) {
  const fixtures = await loadFixtures();
  const validation = validateAll(fixtures);
  if (!validation.ok) {
    for (const error of validation.errors) console.error(`ERROR ${error}`);
    process.exitCode = 1;
    return;
  }
  const plan = buildPlan(fixtures, {
    label: args.label ?? 'TBD',
    tenant: intArg(args.tenant, 'tenant'),
    catalogue: args.catalogue ?? null,
    gates: gateList(args.gates),
    uatTenant: intArg(args['uat-tenant'], 'uat-tenant'),
  });
  if (args.out) {
    const file = path.resolve(args.out);
    await writeJson(file, plan);
    console.log(`plan written: ${file}`);
  }
  if (args.json) {
    console.log(JSON.stringify(plan, null, 2));
    return;
  }
  console.log(formatPlan(plan));
  if (plan.blocking_reasons.length > 0) {
    console.log(`\nBlocked: ${plan.blocking_reasons.join('; ')}`);
  }
}

async function cmdRecord(args) {
  const fixtures = await loadFixtures();
  const validation = validateAll(fixtures);
  if (!validation.ok) {
    for (const error of validation.errors) console.error(`ERROR ${error}`);
    process.exitCode = 1;
    return;
  }

  rememberSecret(process.env.BP_USER);
  rememberSecret(process.env.BP_PASS);

  const label = args.label ?? 'base';
  const gates = gateList(args.gates);
  const uatTenant = intArg(args['uat-tenant'], 'uat-tenant');
  const tenant = intArg(args.tenant, 'tenant');
  const allowMutations = args['allow-mutations'] === true;
  const screenshots = args.screenshots === true;
  const plan = buildPlan(fixtures, { label, tenant, catalogue: args.catalogue ?? null, gates, uatTenant });

  const missing = [];
  if (args['enable-live'] !== true) missing.push('--enable-live was not supplied');
  if (args['confirm-b0-01'] !== true) missing.push('B0-01 access not confirmed (--confirm-b0-01)');
  if (args['confirm-uat-decisions'] !== true) {
    missing.push('UAT checklist a-d not confirmed (--confirm-uat-decisions)');
  }
  if (!plan.gates.live_capture_allowed) missing.push(...plan.blocking_reasons);
  if (tenant === null) missing.push('--tenant <id> was not supplied (record must be explicitly scoped)');
  if (!process.env.BP_USER || !process.env.BP_PASS) missing.push('BP_USER / BP_PASS are not set');
  if (missing.length > 0) {
    console.error('Refusing live capture. B0-25/B0-27 must not start until the gates are confirmed.');
    for (const reason of [...new Set(missing)]) console.error(`  - ${reason}`);
    console.error('No network calls were made.');
    process.exitCode = 2;
    return;
  }
  if (allowMutations) {
    console.warn('WARNING: --allow-mutations is on. Non-GET requests other than login will be allowed.');
    console.warn('Only use it for an explicitly approved disposable UAT save/reload test.');
  }

  const { chromium } = await import('playwright');
  const outRoot = path.join(ROOT, CAPTURE_ROOT, label);
  let currentFixture = null;
  let guard = null;
  const run = {
    label,
    base: safeBaseUrl(BASE),
    started_at: new Date().toISOString(),
    gates,
    uat_tenant: uatTenant,
    tenant_filter: tenant,
    catalogue_filter: args.catalogue ?? null,
    confirmations: {
      b0_01_access: args['confirm-b0-01'] === true,
      uat_decisions: args['confirm-uat-decisions'] === true,
    },
    security: {
      read_only: !allowMutations,
      mutations_allowed: allowMutations,
      credentials_persisted: false,
      screenshots,
      redacted: true,
      redactions: 0,
    },
    jobs: [],
    errors: [],
  };

  const browser = await chromium.launch({ headless: true });
  try {
    const context = await browser.newContext({ viewport: { width: 1600, height: 1200 } });
    guard = await installRequestGuard(context, {
      allowMutations,
      currentFixture: () => currentFixture,
    });
    console.log(`record: request guard active (${allowMutations ? 'mutations ALLOWED' : 'read-only'})`);
    const page = await context.newPage();
    await login(page);
    guard.login_complete = true;
    for (const cookie of await context.cookies()) rememberSecret(cookie.value);

    for (const job of plan.jobs) {
      currentFixture = job.fixture_id;
      if (job.skip_reason) {
        run.jobs.push({ fixture_id: job.fixture_id, skipped: job.skip_reason });
        console.log(`skip ${job.fixture_id.padEnd(10)} ${job.skip_reason}`);
        continue;
      }
      try {
        const meta = await captureFixture(page, job, { readOnly: !allowMutations, screenshots });
        run.jobs.push({
          fixture_id: job.fixture_id,
          output_dir: job.output_dir,
          pages: meta.pages.length,
          endpoints: meta.endpoints.length,
        });
        console.log(`ok   ${job.fixture_id.padEnd(10)} ${meta.pages.length} page(s), ${meta.endpoints.length} JSON`);
      } catch (error) {
        const message = safeError(error);
        run.errors.push({ fixture_id: job.fixture_id, error: message });
        console.log(`FAIL ${job.fixture_id.padEnd(10)} ${message}`);
      }
    }
  } catch (error) {
    const message = safeError(error);
    run.errors.push({ phase: 'login', error: message });
    console.error(`FAIL login: ${message}`);
  } finally {
    currentFixture = null;
    if (guard) run.guard = guard;
    run.security.redactions = redactionCount;
    await browser.close();
  }

  if (guard?.blocked?.length) {
    run.errors.push({
      phase: 'request-guard',
      error: `${guard.blocked.length} non-read-only request(s) were blocked`,
    });
  }
  run.finished_at = new Date().toISOString();
  await writeJson(path.join(outRoot, 'manifest.json'), run);
  console.log(`\nmanifest: ${path.join(CAPTURE_ROOT, label, 'manifest.json')}`);
  if (run.errors.length > 0) process.exitCode = 1;
}

function help() {
  console.log(`Usage:
  node tools/phase0/fixtures/capture-fixtures.mjs validate [--json]
  node tools/phase0/fixtures/capture-fixtures.mjs plan [--label TBD] [--tenant 57] [--catalogue valuation|matrix] [--gates B0-07,B0-11] [--uat-tenant 57] [--json] [--out FILE]
  node tools/phase0/fixtures/capture-fixtures.mjs record --label base --enable-live --confirm-b0-01 --confirm-uat-decisions --tenant 57 --gates B0-07,B0-11 --uat-tenant 57 [--allow-mutations] [--screenshots]

Offline commands (validate/plan) need no credentials and make no network calls.
Record mode is read-only by default: only login POST is allowed; all other non-GET/HEAD
requests are blocked unless --allow-mutations is passed for an approved disposable UAT test.
Screenshots are off by default; --screenshots captures visible page output.
Record mode is intentionally blocked until B0-01, B0-07, B0-11 and the UAT answers are confirmed.`);
}

async function main() {
  const args = parseArgs(process.argv.slice(2));
  const command = args._[0] ?? 'plan';
  if (command === 'help' || args.help) {
    help();
    return;
  }
  if (command === 'validate') return cmdValidate(args);
  if (command === 'plan') return cmdPlan(args);
  if (command === 'record') return cmdRecord(args);
  console.error(`unknown command "${command}"`);
  help();
  process.exitCode = 1;
}

const isMain = process.argv[1] !== undefined
  && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url);

if (isMain) {
  await main().catch((error) => {
    console.error(redact(error instanceof Error ? error.message : String(error)));
    process.exitCode = 1;
  });
}

export {
  redact,
  rememberSecret,
  redactStructured,
  rememberStructuredSecrets,
  rememberTextSecrets,
  installRequestGuard,
  safeBaseUrl,
  isSensitiveName,
};
