import test from 'node:test';
import assert from 'node:assert/strict';
import {
  loadFixtures,
  validateAll,
  validateCatalogue,
  buildPlan,
  splitCapturePages,
} from './fixture-catalogue.mjs';

import {
  redact,
  rememberSecret,
  redactStructured,
  rememberTextSecrets,
  installRequestGuard,
} from './capture-fixtures.mjs';


test('both catalogues load and validate', async () => {
  const fixtures = await loadFixtures();
  const result = validateAll(fixtures);
  assert.equal(result.ok, true, result.errors.join('\n'));
  assert.equal(result.counts.fixtures, 40);
  assert.equal(result.counts.valuation.fixtures, 20);
  assert.equal(result.counts.matrix.fixtures, 20);
  assert.equal(result.counts.skipped, 2);
  assert.equal(result.counts.pages, 42);
  assert.equal(result.counts.jsonEndpoints, 80);
});

test('cross-matrix page strings split into individual pages', async () => {
  const fixtures = await loadFixtures();
  const cross = fixtures.matrix.document.fixtures.find((fixture) => fixture.fixture_id === 'M-CROSS-01');
  assert.deepEqual(splitCapturePages(cross.capture.page), [
    '/matriz-nomina/?ca=1',
    '/matriz-jerarquizacion/',
    '/matriz-resultados/?ca=1&as=1',
  ]);
});

test('default plan is blocked and skips orphan fixtures', async () => {
  const fixtures = await loadFixtures();
  const plan = buildPlan(fixtures, { label: 'test' });
  assert.equal(plan.gates.live_capture_allowed, false);
  assert.match(plan.blocking_reasons.join(' '), /B0-07/);
  assert.match(plan.blocking_reasons.join(' '), /B0-11/);
  assert.match(plan.blocking_reasons.join(' '), /UAT tenant/);
  assert.equal(plan.jobs.length, 40);
  assert.equal(plan.jobs.filter((job) => job.skip_reason).length, 2);
  for (const id of ['V-ADM-11', 'V-TAL-05']) {
    const job = plan.jobs.find((entry) => entry.fixture_id === id);
    assert.equal(job.page_urls.length, 0);
    assert.match(job.skip_reason, /no capture page/);
  }
});

test('the two page-null fixtures map to the known orphan cargo records', async () => {
  const fixtures = await loadFixtures();
  const pageNull = fixtures.valuation.document.fixtures.filter((fixture) => fixture.capture.page === null);
  assert.deepEqual(pageNull.map((fixture) => fixture.fixture_id).sort(), ['V-ADM-11', 'V-TAL-05']);
  const byId = Object.fromEntries(pageNull.map((fixture) => [fixture.fixture_id, fixture]));
  assert.deepEqual(byId['V-ADM-11'].source_rows, [{ table: 'valoracioncargosadmon', pk: 238 }]);
  assert.equal(byId['V-ADM-11'].observed.cargo_id, 280);
  assert.deepEqual(byId['V-TAL-05'].source_rows, [{ table: 'valoracioncargostaller', pk: 28 }]);
  assert.equal(byId['V-TAL-05'].observed.cargo_id, 182);
});

test('confirmed gates unlock the plan but not a capture run', async () => {
  const fixtures = await loadFixtures();
  const plan = buildPlan(fixtures, {
    label: 'test',
    gates: ['B0-07', 'B0-11'],
    uatTenant: 57,
    tenant: 57,
  });
  assert.equal(plan.gates.live_capture_allowed, true);
  assert.equal(plan.jobs.length, 10);
  assert.ok(plan.jobs.every((job) => job.tenant_id === 57));
  assert.ok(plan.jobs.every((job) => job.skip_reason === null));
});

test('duplicate fixture ids are rejected', async () => {
  const fixtures = await loadFixtures();
  const document = JSON.parse(JSON.stringify(fixtures.matrix.document));
  document.fixtures[1].fixture_id = document.fixtures[0].fixture_id;
  const result = validateCatalogue('matrix', document);
  assert.equal(result.ok, false);
  assert.ok(result.errors.some((error) => error.includes('duplicate fixture_id')));
});

test('a capture page must be a relative path', async () => {
  const fixtures = await loadFixtures();
  const document = JSON.parse(JSON.stringify(fixtures.valuation.document));
  document.fixtures[0].capture.page = 'https://example.test/cargos/valoracion-adm?idc=1';
  const result = validateCatalogue('valuation', document);
  assert.equal(result.ok, false);
  assert.ok(result.errors.some((error) => error.includes('must be null or a relative path')));
});

test('secrets are redacted from text and structured fields', () => {
  rememberSecret('sup3r-secret-value-123');
  assert.equal(redact('before sup3r-secret-value-123 after'), 'before <REDACTED> after');
  const structured = redactStructured({
    fields: [
      { name: 'password', value: 'sup3r-secret-value-123' },
      { name: 'csrf_token', value: 'abc' },
      { name: 'puntaje', value: '595' },
    ],
    summary: { puntaje: 'sup3r-secret-value-123' },
  });
  assert.equal(structured.fields[0].value, '<REDACTED>');
  assert.equal(structured.fields[1].value, '<REDACTED>');
  assert.equal(structured.fields[2].value, '595');
  assert.equal(structured.summary.puntaje, '<REDACTED>');

  rememberTextSecrets('<meta name="csrf-token" content="meta-secret-123">');
  assert.equal(redact('token meta-secret-123'), 'token <REDACTED>');
});

test('request guard blocks non-login mutations unless explicitly allowed', async () => {
  const registrations = [];
  const context = {
    route: async (pattern, handler) => registrations.push({ pattern, handler }),
  };
  const guard = await installRequestGuard(context, {
    allowMutations: false,
    currentFixture: () => 'V-ADM-01',
  });
  const handler = registrations[0].handler;
  const calls = [];
  const makeRoute = (method, url) => ({
    request: () => ({ method: () => method, url: () => url }),
    continue: async () => calls.push(['continue', method, url]),
    abort: async (reason) => calls.push(['abort', method, url, reason]),
  });

  await handler(makeRoute('GET', 'https://example.test/cargos/?ca=1'));
  await handler(makeRoute('POST', 'https://example.test/login/'));
  await handler(makeRoute('POST', 'https://example.test/cargos/save.php'));
  assert.deepEqual(calls.map((call) => call[0]), ['continue', 'continue', 'abort']);
  assert.equal(guard.blocked.length, 1);
  assert.equal(guard.blocked[0].fixture_id, 'V-ADM-01');

  guard.login_complete = true;
  await handler(makeRoute('POST', 'https://example.test/login/'));
  assert.equal(guard.blocked.length, 2);

  const allowedRegistrations = [];
  const allowedContext = {
    route: async (pattern, routeHandler) => allowedRegistrations.push({ pattern, handler: routeHandler }),
  };
  const allowedGuard = await installRequestGuard(allowedContext, {
    allowMutations: true,
    currentFixture: () => 'V-ADM-01',
  });
  const allowedCalls = [];
  const allowedRoute = makeRoute('POST', 'https://example.test/cargos/save.php');
  allowedRoute.continue = async () => allowedCalls.push('continue');
  allowedRoute.abort = async () => allowedCalls.push('abort');
  await allowedRegistrations[0].handler(allowedRoute);
  assert.deepEqual(allowedCalls, ['continue']);
  assert.equal(allowedGuard.allowed_mutations.length, 1);
  assert.equal(allowedGuard.blocked.length, 0);
});
