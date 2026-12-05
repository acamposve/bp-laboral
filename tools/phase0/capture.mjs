#!/usr/bin/env node
// Phase 0 / M0-04: baseline capture of the legacy app (public and authenticated).
//
//   node tools/phase0/capture.mjs public
//   BP_USER=you@example.com BP_PASS=... node tools/phase0/capture.mjs auth
//
// Public mode needs no credentials. Auth mode reads them only from the environment
// and never writes them to disk.
import { chromium } from 'playwright';
import fs from 'node:fs/promises';
import crypto from 'node:crypto';
import path from 'node:path';

const BASE = process.env.BP_BASE_URL || 'https://bplaboral.free.nf';
const OUT = 'artifacts/phase0';
const mode = process.argv[2] || 'public';

// Legacy module map: url + the $seccion guard the page sets (see Legacy/app/*/index.php).
const MODULES = [
  { slug: 'dashboard',            url: '/dashboard/',              guard: 'dashboard' },
  { slug: 'competencias',         url: '/competencias/',            guard: 'p_setup' },
  { slug: 'actividades',          url: '/actividades/',             guard: 'p_setup' },
  { slug: 'productos-servicios',  url: '/productos-servicios/',     guard: 'p_setup' },
  { slug: 'sectores',             url: '/sectores/',                guard: 'p_setup' },
  { slug: 'relacion-externa',     url: '/relacion-externa/',        guard: 'p_setup' },
  { slug: 'frecuencias',          url: '/frecuencias/',             guard: 'p_setup' },
  { slug: 'links',                url: '/links/',                   guard: 'p_setup' },
  { slug: 'glosario',             url: '/glosario/',                guard: 'p_setup' },
  { slug: 'leyesdocumentos',      url: '/leyesdocumentos/',         guard: 'p_setup' },
  { slug: 'leyesdocumentos2',     url: '/leyesdocumentos2/',        guard: 'p_setup' },
  { slug: 'departamentos-adm',    url: '/departamentos/?ca=1',      guard: 'p_departamentos_adm' },
  { slug: 'departamentos-taller', url: '/departamentos/?ca=2',      guard: 'p_departamentos_taller' },
  { slug: 'cargos-adm',           url: '/cargos/?ca=1',             guard: 'p_cargos_adm' },
  { slug: 'cargos-taller',        url: '/cargos/?ca=2',             guard: 'p_cargos_taller' },
  { slug: 'descripcion-adm',      url: '/cargos/?ca=1&des=1',       guard: 'p_descripcion_adm' },
  { slug: 'descripcion-taller',   url: '/cargos/?ca=2&des=1',       guard: 'p_descripcion_taller' },
  { slug: 'valoracion-adm',       url: '/cargos/?ca=1&val=1',       guard: 'p_valoracion_adm' },
  { slug: 'valoracion-taller',    url: '/cargos/?ca=2&val=1',       guard: 'p_valoracion_taller' },
  { slug: 'escalas',              url: '/escalas/',                 guard: 'p_escalas' },
  { slug: 'usuarios',             url: '/usuarios/',                guard: 'p_usuarios' },
  { slug: 'matriz-nomina',        url: '/matriz-nomina/?ca=1',      guard: 'p_nomina' },
  { slug: 'matriz-jerarquizacion',url: '/matriz-jerarquizacion/',   guard: 'p_jerarquizacion' },
  { slug: 'matriz-resultados',    url: '/matriz-resultados/?ca=1&as=1', guard: 'p_resultados' },
  { slug: 'percentiles',          url: '/matriz-resultados/percentiles.php?ca=1', guard: 'p_resultados' },
  { slug: 'indicadores',          url: '/matriz-resultados/indicadores.php?ca=1', guard: 'p_resultados' },
  { slug: 'matriz-beneficios',    url: '/matriz-beneficios/',       guard: 'p_beneficios' },
  { slug: 'matriz-desempeno',     url: '/matriz-desempeno/?ca=1',   guard: 'p_nomina' },
  { slug: 'evaluacion-desempeno', url: '/evaluacion_desempeno/',    guard: 'p_nomina' },
  { slug: 'empresa',              url: '/empresa/',                 guard: 'p_perfil_organizacion' },
  { slug: 'perfil-usuario',       url: '/perfil-usuario/',          guard: 'p_perfil_usuario' },
  { slug: 'nivel-empresarial',    url: '/nivel-empresarial/',       guard: 'p_setup' },
  { slug: 'view-links',           url: '/view-links/',              guard: 'p_view_links' },
  { slug: 'view-glosario',        url: '/view-glosario/',           guard: 'p_view_glosario' },
];

const sha = (buf) => crypto.createHash('sha256').update(buf).digest('hex');

async function shot(page, dir, name) {
  const png = path.join(dir, `${name}.png`);
  await page.screenshot({ path: png, fullPage: false });
  const html = await page.content();
  await fs.writeFile(path.join(dir, `${name}.html`), html);
  return { png: path.basename(png), bytes: Buffer.byteLength(html), sha256: sha(html) };
}

async function main() {
  const dir = path.join(OUT, mode === 'auth' ? 'auth' : 'public');
  await fs.mkdir(dir, { recursive: true });

  const browser = await chromium.launch({ headless: true });
  const ctx = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
  const page = await ctx.newPage();
  const record = { base: BASE, mode, startedAt: new Date().toISOString(), pages: [], errors: [] };

  if (mode === 'public') {
    for (const [name, url] of [['login', '/login/'], ['registration', '/registration/'], ['root', '/']]) {
      try {
        const resp = await page.goto(BASE + url, { waitUntil: 'networkidle', timeout: 60000 });
        await page.waitForTimeout(1500);
        const info = await shot(page, dir, name);
        record.pages.push({ name, url, status: resp?.status(), finalUrl: page.url(), ...info });
        console.log(`ok   ${name} ${resp?.status()} ${info.bytes}b`);
      } catch (e) {
        record.errors.push({ name, url, error: e.message.split('\n')[0] });
        console.log(`FAIL ${name}: ${e.message.split('\n')[0]}`);
      }
    }
  } else {
    const user = process.env.BP_USER, pass = process.env.BP_PASS;
    if (!user || !pass) { console.error('BP_USER and BP_PASS are required for auth mode'); process.exit(2); }
    try {
      await page.goto(BASE + '/login/', { waitUntil: 'networkidle', timeout: 60000 });
      await page.fill('input[name="email"]', user);
      await page.fill('input[name="password"]', pass);
      await Promise.all([
        page.waitForURL(u => !u.pathname.includes('/login'), { timeout: 60000 }).catch(() => {}),
        page.click('button[name="btn-login"]'),
      ]);
      await page.waitForTimeout(2000);
      record.loginFinalUrl = page.url();
      record.loginOk = !page.url().includes('/login');
      if (!record.loginOk) throw new Error('login did not redirect (check credentials)');

      for (const m of MODULES) {
        try {
          const resp = await page.goto(BASE + m.url, { waitUntil: 'networkidle', timeout: 60000 });
          await page.waitForTimeout(1200);
          const info = await shot(page, dir, m.slug);
          record.pages.push({ ...m, status: resp?.status(), finalUrl: page.url(), ...info });
          console.log(`ok   ${m.slug.padEnd(24)} ${resp?.status()} ${info.bytes}b`);
        } catch (e) {
          record.errors.push({ slug: m.slug, url: m.url, error: e.message.split('\n')[0] });
          console.log(`FAIL ${m.slug}: ${e.message.split('\n')[0]}`);
        }
      }
    } catch (e) {
      record.errors.push({ phase: 'login', error: e.message.split('\n')[0] });
      console.error('login failed:', e.message.split('\n')[0]);
    }
  }

  record.finishedAt = new Date().toISOString();
  await fs.writeFile(path.join(dir, 'manifest.json'), JSON.stringify(record, null, 2));
  await browser.close();
  console.log(`\nmanifest: ${path.join(dir, 'manifest.json')} (${record.pages.length} pages, ${record.errors.length} errors)`);
}

await main();
