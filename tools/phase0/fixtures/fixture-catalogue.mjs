// Pure, offline fixture-catalogue consumer for B0-25 / B0-27.
//
// This module answers three questions without touching the network or a database:
//   1. Are the B0-24 / B0-26 catalogues structurally usable?
//   2. What exactly will a capture run open, and which fixtures must be skipped?
//   3. Are the B0-25 / B0-27 gates (B0-07, B0-11, UAT tenant) satisfied?
//
// It never writes to docs/fixtures/*.json. The catalogue JSON is the contract;
// capture output belongs under artifacts/ (git-ignored).
import fs from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));

export const ROOT = path.resolve(HERE, '../../..');
export const CATALOGUE_PATHS = Object.freeze({
  valuation: path.join(ROOT, 'docs/fixtures/valuation-fixtures.json'),
  matrix: path.join(ROOT, 'docs/fixtures/matrix-fixtures.json'),
});
export const REQUIRED_GATES = Object.freeze(['B0-07', 'B0-11']);
export const EXPECTED_FIXTURES = 20;
export const CAPTURE_ROOT = 'artifacts/phase0/fixtures/captures';

const TOP_LEVEL_KEYS = [
  'catalogue',
  'version',
  'provisional',
  'generated_at',
  'provenance',
  'reverify_after',
  'capture_contract',
  'assumptions_to_reverify',
  'coverage',
  'fixtures',
  'coverage_gaps',
];

const isObject = (value) => value !== null && typeof value === 'object' && !Array.isArray(value);
const isId = (value) => typeof value === 'string' && /^(V|M)-[A-Z]+-\d{2}$/.test(value);
const isPath = (value) => typeof value === 'string' && value.startsWith('/') && !value.startsWith('//');

function pushError(result, fixtureId, message) {
  result.errors.push(fixtureId ? `${fixtureId}: ${message}` : message);
}

function pushWarning(result, fixtureId, message) {
  result.warnings.push(fixtureId ? `${fixtureId}: ${message}` : message);
}

/**
 * The legacy cross-matrix fixtures encode multiple pages in one string, e.g.
 * "/matriz-nomina/?ca=1 + /matriz-jerarquizacion/ + ...".
 */
export function splitCapturePages(value) {
  if (value == null || value === '') return [];
  if (Array.isArray(value)) return value.flatMap(splitCapturePages);
  if (typeof value !== 'string') return [];
  return value
    .split(/\s+\+\s+/)
    .map((page) => page.trim())
    .filter(Boolean);
}

export async function loadCatalogue(name, { root = ROOT } = {}) {
  if (!Object.hasOwn(CATALOGUE_PATHS, name)) {
    throw new Error(`unknown catalogue "${name}" (expected valuation or matrix)`);
  }
  const file = path.join(root, 'docs/fixtures', `${name}-fixtures.json`);
  const raw = await fs.readFile(file, 'utf8');
  return { file, document: JSON.parse(raw) };
}

export async function loadFixtures({ root = ROOT } = {}) {
  const [valuation, matrix] = await Promise.all([
    loadCatalogue('valuation', { root }),
    loadCatalogue('matrix', { root }),
  ]);
  return { valuation, matrix };
}

/**
 * Validate one catalogue. Returns { ok, errors, warnings, counts, fixtureIds }.
 * Structural failures are errors; provisional status and tenant quirks are warnings.
 */
export function validateCatalogue(name, document, { expectedCount = EXPECTED_FIXTURES } = {}) {
  const result = { catalogue: name, ok: false, errors: [], warnings: [], counts: {}, fixtureIds: [] };

  if (!isObject(document)) {
    pushError(result, null, `${name}: catalogue root must be an object`);
    return result;
  }

  for (const key of TOP_LEVEL_KEYS) {
    if (!(key in document)) pushError(result, null, `${name}: missing top-level key "${key}"`);
  }

  if (document.catalogue !== name) {
    pushError(result, null, `${name}: catalogue field is "${document.catalogue}", expected "${name}"`);
  }
  if (!Array.isArray(document.fixtures)) {
    pushError(result, null, `${name}: fixtures must be an array`);
    return result;
  }
  if (document.fixtures.length !== expectedCount) {
    pushError(result, null, `${name}: expected ${expectedCount} fixtures, found ${document.fixtures.length}`);
  }

  const reverify = Array.isArray(document.reverify_after) ? document.reverify_after : [];
  for (const gate of REQUIRED_GATES) {
    if (!reverify.includes(gate)) pushError(result, null, `${name}: reverify_after does not include ${gate}`);
  }
  if (!Array.isArray(document.capture_contract) || document.capture_contract.length === 0) {
    pushError(result, null, `${name}: capture_contract must be a non-empty array`);
  }
  if (!isObject(document.coverage)) pushError(result, null, `${name}: coverage must be an object`);
  if (!Array.isArray(document.coverage_gaps)) pushError(result, null, `${name}: coverage_gaps must be an array`);
  if (!isObject(document.provenance)) {
    pushError(result, null, `${name}: provenance must be an object`);
  } else {
    if (typeof document.provenance.source_file !== 'string') {
      pushError(result, null, `${name}: provenance.source_file must be a string`);
    }
    if (typeof document.provenance.sha256 !== 'string') {
      pushError(result, null, `${name}: provenance.sha256 must be a string`);
    }
  }
  if (document.provisional === true) {
    pushWarning(result, null, `${name}: catalogue is provisional; re-run after B0-07/B0-11`);
  }

  const seen = new Set();
  const byMatrix = {};
  const byTenant = {};
  let pageCount = 0;
  let endpointCount = 0;
  let skipped = 0;

  document.fixtures.forEach((fixture, index) => {
    const id = fixture?.fixture_id;
    const where = isId(id) ? id : `fixtures[${index}]`;
    if (!isId(id)) {
      pushError(result, null, `${name}: fixture at index ${index} has invalid fixture_id ${JSON.stringify(id)}`);
    } else if (seen.has(id)) {
      pushError(result, id, 'duplicate fixture_id inside catalogue');
    } else {
      seen.add(id);
      result.fixtureIds.push(id);
    }

    if (!isObject(fixture)) {
      pushError(result, where, 'fixture must be an object');
      return;
    }
    if (fixture.kind !== name) pushError(result, where, `kind is "${fixture.kind}", expected "${name}"`);
    if (typeof fixture.provisional !== 'boolean') pushError(result, where, 'provisional must be boolean');
    if (!Array.isArray(fixture.reverify_after)) {
      pushError(result, where, 'reverify_after must be an array');
    } else {
      for (const gate of REQUIRED_GATES) {
        if (!fixture.reverify_after.includes(gate)) {
          pushError(result, where, `reverify_after does not include ${gate}`);
        }
      }
    }
    if (!Array.isArray(fixture.source_rows) || fixture.source_rows.length === 0) {
      pushError(result, where, 'source_rows must be a non-empty array');
    } else {
      fixture.source_rows.forEach((row, rowIndex) => {
        if (!isObject(row) || typeof row.table !== 'string' || row.table === '') {
          pushError(result, where, `source_rows[${rowIndex}] must contain a table name`);
        }
        if (!isObject(row) || !['number', 'string'].includes(typeof row.pk)) {
          pushError(result, where, `source_rows[${rowIndex}] must contain a numeric/string pk`);
        }
      });
    }
    if (!(fixture.tenant_id === null || Number.isInteger(fixture.tenant_id))) {
      pushError(result, where, 'tenant_id must be an integer or null');
    }
    if (!Array.isArray(fixture.coverage_tags) || fixture.coverage_tags.length === 0) {
      pushError(result, where, 'coverage_tags must be a non-empty array');
    }
    if (!Array.isArray(fixture.expected_edge_cases) || fixture.expected_edge_cases.length === 0) {
      pushError(result, where, 'expected_edge_cases must be a non-empty array');
    }
    if (!isObject(fixture.observed)) pushError(result, where, 'observed must be an object');

    if (!isObject(fixture.capture)) {
      pushError(result, where, 'capture must be an object');
      return;
    }
    if (!('page' in fixture.capture)) {
      pushError(result, where, 'capture.page is required (string or null)');
    }
    const pages = splitCapturePages(fixture.capture.page);
    if (fixture.capture.page !== null && !isPath(fixture.capture.page)) {
      pushError(result, where, 'capture.page must be null or a relative path starting with "/"');
    }
    if (fixture.capture.page !== null && pages.length === 0) {
      pushError(result, where, 'capture.page is non-null but contains no page URL');
    }
    if (pages.length === 0) {
      skipped += 1;
      pushWarning(result, where, 'no capture page (orphan/unknown category); capture will skip this fixture');
    }
    pageCount += pages.length;

    if (!Array.isArray(fixture.capture.json)) {
      pushError(result, where, 'capture.json must be an array');
    } else {
      fixture.capture.json.forEach((endpoint, endpointIndex) => {
        if (!isPath(endpoint)) {
          pushError(result, where, `capture.json[${endpointIndex}] must start with "/"`);
        }
      });
      endpointCount += fixture.capture.json.length;
      if (name === 'matrix' && fixture.capture.json.length === 0) {
        pushWarning(result, where, 'matrix fixture has no JSON endpoint');
      }
    }

    if (fixture.tenant_id === 0) pushWarning(result, where, 'tenant 0 is not a real company');
    if (fixture.tenant_id === 83) pushWarning(result, where, 'tenant 83 is the shared catalog');
    if (fixture.tenant_id === null) pushWarning(result, where, 'tenant_id is null (orphan/unknown)');
    if (name === 'matrix' && typeof fixture.matrix === 'string') {
      byMatrix[fixture.matrix] = (byMatrix[fixture.matrix] ?? 0) + 1;
    }
    const tenantKey = String(fixture.tenant_id);
    byTenant[tenantKey] = (byTenant[tenantKey] ?? 0) + 1;
  });

  result.ok = result.errors.length === 0;
  result.counts = {
    fixtures: document.fixtures.length,
    pages: pageCount,
    jsonEndpoints: endpointCount,
    skipped,
    byMatrix,
    byTenant,
  };
  return result;
}

export function validateAll({ valuation, matrix }) {
  const results = [
    validateCatalogue('valuation', valuation.document),
    validateCatalogue('matrix', matrix.document),
  ];
  const errors = results.flatMap((r) => r.errors);
  const warnings = results.flatMap((r) => r.warnings);
  const allIds = results.flatMap((r) => r.fixtureIds);
  const duplicates = allIds.filter((id, index) => allIds.indexOf(id) !== index);
  for (const id of [...new Set(duplicates)]) errors.push(`${id}: duplicate fixture_id across catalogues`);
  return {
    ok: errors.length === 0,
    errors,
    warnings,
    results,
    counts: {
      valuation: results[0].counts,
      matrix: results[1].counts,
      fixtures: results.reduce((sum, r) => sum + r.counts.fixtures, 0),
      pages: results.reduce((sum, r) => sum + r.counts.pages, 0),
      jsonEndpoints: results.reduce((sum, r) => sum + r.counts.jsonEndpoints, 0),
      skipped: results.reduce((sum, r) => sum + r.counts.skipped, 0),
    },
  };
}

function normaliseLabel(label) {
  if (label == null || label === '') return 'TBD';
  if (!/^[A-Za-z0-9._-]+$/.test(label)) {
    throw new Error(`invalid label "${label}" (use letters, digits, dot, underscore or hyphen)`);
  }
  return label;
}

/**
 * Build a deterministic capture plan. No network, no filesystem writes.
 *
 * options:
 *   label       output directory label (default "TBD")
 *   tenant      only plan fixtures for this tenant id (integer)
 *   catalogue   "valuation" | "matrix" (default both)
 *   gates       gates the operator has confirmed, e.g. ["B0-07","B0-11"]
 *   uatTenant   confirmed UAT tenant id, or null
 */
export function buildPlan({ valuation, matrix }, options = {}) {
  const label = normaliseLabel(options.label);
  const tenant = Number.isInteger(options.tenant) ? options.tenant : null;
  const catalogue = options.catalogue ?? null;
  if (catalogue !== null && !['valuation', 'matrix'].includes(catalogue)) {
    throw new Error(`invalid catalogue "${catalogue}" (expected valuation or matrix)`);
  }
  const gates = Array.isArray(options.gates) ? [...new Set(options.gates)] : [];
  const uatTenant = Number.isInteger(options.uatTenant) ? options.uatTenant : null;

  const missingGates = REQUIRED_GATES.filter((gate) => !gates.includes(gate));
  const liveReasons = [];
  for (const gate of missingGates) liveReasons.push(`${gate} not confirmed`);
  if (uatTenant === null) liveReasons.push('UAT tenant not confirmed');

  const sources = [];
  if (catalogue !== 'matrix') sources.push(['valuation', valuation.document]);
  if (catalogue !== 'valuation') sources.push(['matrix', matrix.document]);

  const jobs = [];
  const warnings = [];
  const filteredOut = { tenant: 0 };
  let notInUat = 0;

  for (const [name, document] of sources) {
    for (const fixture of document.fixtures) {
      if (tenant !== null && fixture.tenant_id !== tenant) {
        filteredOut.tenant += 1;
        continue;
      }
      const pages = splitCapturePages(fixture.capture?.page);
      const endpoints = Array.isArray(fixture.capture?.json) ? fixture.capture.json : [];
      const skipReason = pages.length === 0
        ? 'no capture page (orphan/unknown category)'
        : null;
      if (uatTenant !== null && fixture.tenant_id !== uatTenant) notInUat += 1;
      jobs.push({
        fixture_id: fixture.fixture_id,
        catalogue: name,
        kind: fixture.kind,
        matrix: fixture.matrix ?? null,
        tenant_id: fixture.tenant_id,
        category: fixture.category ?? null,
        source_rows: fixture.source_rows,
        coverage_tags: fixture.coverage_tags,
        expected_edge_cases: fixture.expected_edge_cases,
        observed: fixture.observed,
        page_urls: pages,
        json_endpoints: endpoints,
        skip_reason: skipReason,
        output_dir: `${CAPTURE_ROOT}/${label}/${fixture.fixture_id}`,
      });
    }
  }

  if (uatTenant !== null && notInUat > 0) {
    warnings.push(
      `${notInUat} selected fixture(s) have a fixture tenant different from UAT tenant ${uatTenant}; confirm the shared-catalog/orphan exceptions before capture`,
    );
  }
  if (tenant === 0) warnings.push('tenant 0 is not a real company; capture will not exercise a customer tenant');

  const summary = {
    fixtures: jobs.length,
    skipped: jobs.filter((job) => job.skip_reason).length,
    filtered_out: filteredOut.tenant,
    pages: jobs.reduce((sum, job) => sum + job.page_urls.length, 0),
    jsonEndpoints: jobs.reduce((sum, job) => sum + job.json_endpoints.length, 0),
    byCatalogue: {
      valuation: jobs.filter((job) => job.catalogue === 'valuation').length,
      matrix: jobs.filter((job) => job.catalogue === 'matrix').length,
    },
    byMatrix: {},
    byTenant: {},
  };
  for (const job of jobs) {
    if (job.matrix) summary.byMatrix[job.matrix] = (summary.byMatrix[job.matrix] ?? 0) + 1;
    const key = String(job.tenant_id);
    summary.byTenant[key] = (summary.byTenant[key] ?? 0) + 1;
  }

  return {
    label,
    tenant_filter: tenant,
    catalogue_filter: catalogue,
    gates: {
      required: [...REQUIRED_GATES],
      confirmed: gates,
      missing: missingGates,
      uat_tenant: uatTenant,
      live_capture_allowed: liveReasons.length === 0,
    },
    blocking_reasons: liveReasons,
    filtered_out: filteredOut,
    summary,
    warnings: [...new Set(warnings)],
    jobs,
  };
}

export function formatPlan(plan) {
  const lines = [];
  lines.push('B0-25 / B0-27 fixture capture plan (offline)');
  lines.push(`  label: ${plan.label}`);
  lines.push(`  fixtures: ${plan.summary.fixtures} selected, ${plan.summary.skipped} skipped`);
  if (plan.summary.filtered_out > 0) lines.push(`  filtered out by tenant: ${plan.summary.filtered_out}`);
  lines.push(`  pages: ${plan.summary.pages}; JSON endpoints: ${plan.summary.jsonEndpoints}`);
  lines.push(`  by catalogue: valuation=${plan.summary.byCatalogue.valuation} matrix=${plan.summary.byCatalogue.matrix}`);
  if (Object.keys(plan.summary.byMatrix).length > 0) {
    lines.push(`  by matrix: ${Object.entries(plan.summary.byMatrix).map(([k, v]) => `${k}=${v}`).join(' ')}`);
  }
  lines.push(`  gates: ${REQUIRED_GATES.map((gate) => `${gate}=${plan.gates.confirmed.includes(gate) ? 'confirmed' : 'missing'}`).join(' ')}`);
  lines.push(`  UAT tenant: ${plan.gates.uat_tenant ?? 'unset'}`);
  lines.push(
    plan.gates.live_capture_allowed
      ? '  live capture: allowed by supplied gates (not started by this command)'
      : `  live capture: BLOCKED — ${plan.blocking_reasons.join('; ')}`,
  );
  lines.push('  jobs:');
  for (const job of plan.jobs) {
    const suffix = job.skip_reason
      ? `SKIP (${job.skip_reason})`
      : `${job.page_urls.length} page(s), ${job.json_endpoints.length} JSON`;
    lines.push(`    ${job.fixture_id.padEnd(10)} ${job.catalogue.padEnd(9)} tenant=${String(job.tenant_id).padEnd(4)} ${suffix}`);
  }
  if (plan.warnings.length > 0) {
    lines.push('  warnings:');
    for (const warning of plan.warnings) lines.push(`    - ${warning}`);
  }
  return lines.join('\n');
}
