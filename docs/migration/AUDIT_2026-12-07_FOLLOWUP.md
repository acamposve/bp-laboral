# Audit 2026-12-07 — Follow-up: Remediation Validation and Decision Consistency

| Field | Value |
|---|---|
| Status | **Executed follow-up audit — no decision signed, no branch merged/pushed, PR #27 untouched, no ETL/migration executed** |
| Date | 2026-12-07 |
| Scope | T0-06 parent/children consistency; D-02 numerical reconciliation; D-06 tenant-83 operational classification; D-07 constitutional consistency; Git integration strategies; corrections and verification |
| Governing documents | [`constitution.md`](../../constitution.md) (A-001, A-002); ADRs [0001](../adr/0001-pin-dotnet-lts.md), [0002](../adr/0002-sdk-11-0-100-pin.md); [`AUDIT_2026-12-07_REMEDIATION.md`](./AUDIT_2026-12-07_REMEDIATION.md); [`MIGRATION_PLAN.md`](./MIGRATION_PLAN.md); [`TASK_BACKLOG.md`](./TASK_BACKLOG.md); decision records D-01, D-03, T2-08 |
| Baseline commit | `5d96bdd` on `chore/audit-2026-12-07-remediation` (parent `fed1c53`, the PR #27 head) |
| Changes made | T0-06 completion wording corrected in the backlog and the remediation report; D-02 dated reconciliation note added to the remediation report; new reproducible `scripts/audit_d02_metrics.py`; this report. **No constitution, decision, source, schema, CI-gate, PR #27, or legacy change.** |
| Evidence discipline | Every finding is tagged **Verified fact**, **Evidence**, **Inference**, **Recommendation**, or **Owner decision required**. |

> **No PII or secrets.** Aggregate counts, schema names, IDs, and `path:line` citations only. No names, emails, salaries, documents, credentials, connection strings, or row values are reproduced. `Legacy/` remains untracked and unmodified.

---

## 1. Executive summary

**Bottom line.** The remediation report is substantially sound, but it contained one wrong parent-task rule and one ambiguous juxtaposition of D-02 metrics. Both are corrected here. The D-02 numbers are fully reproducible and are **not contradictory**: they measure different things on different populations. Tenant 83's 230 operational rows are now classified per table and need an owner decision; they are not catalog data. The 22+8 permission assertion is **not a verified fact and not an approved decision**, only binding prose that needs a formal owner supersession if resource/action authorization is adopted. Two Git integration strategies are viable; merging PR #27 first and then rebasing the remediation work is the lower-risk path.

**Key results**

| Item | Result |
|---|---|
| T0-06 parent | Must remain **Split** until **both** T0-06a and T0-06b are Done. T0-06b already exists but is Ready, not Done. Wording corrected. |
| D-02 grade-copy disagreement | **156/298** admin and **31/72** workshop — **reproduced exactly**; definition: `cargos.grado` vs `valoracion*.grado` on joined rows. |
| D-02 score agreement | **131 match / 192 mismatch** of 323 admin and **45/39** of 84 workshop — **reproduced exactly**; different population and quantity. |
| D-02 all-zero component | Admin 277 all-zero-factor rows: 88 stored score 0, **189 non-zero**; only **3** mismatches involve non-zero factors. Workshop 73: 34 stored 0, **39 non-zero**; 0 non-zero-factor mismatches. |
| Tenant 83 | 237 catalog rows + **230 operational rows**; all 230 are tenant-keyed operational data, not catalogs. 21 of 30 departments, 56 of 56 cargos, 18 of 48 payroll rows, 14 of 17 benefits, 4 of 6 periods, 1 of 5 users are referenced. |
| Tenant 83 users | One super-admin-like user (29/29 flags, verified), four partial/pending users (0, 3, 20, 5 flags). None is a parent of another. Login ignores `verificado`, so pending users can authenticate. |
| 22+8 | **Unverified** legacy claim; **not** an approved decision; formally binding prose that must be amended (A-003) if Option B is chosen. |
| Git | PR #27 (`fed1c53`) is **not** in `main`; remediation `5d96bdd` descends from it. Recommended: merge PR #27, then rebase the remediation commit. |

**No Critical/High technical defect was found in this cycle.** The open risks are governance decisions, not code.

---

## 2. T0-06 reconciliation

### 2.1 Verified facts

- T0-06 has two children: **T0-06a** (EF Core baseline and conventions) is **Done**; **T0-06b** (first business-schema migration) is **Ready**.
- T0-06b **exists as a task**; the previous wording "parent closes when T0-06b exists" was wrong. A task's existence cannot satisfy a parent's acceptance criteria.
- Parent acceptance criteria (`TASK_BACKLOG.md`, T0-06) are: (1) `DbContext` with explicit configurations, no generic repository; (2) baseline migration applies cleanly to an empty PostgreSQL database and rolls back; (3) naming, `numeric` precision, `timestamptz`, collation and identity conventions documented **and tested**; (4) no legacy table recreated before its signed disposition.
- T0-06a delivers (1) and (2) and an empty baseline; it explicitly defers the conventions in (3) to T0-06b ("*proposed, subject to owner approval* … **deferred to T0-06b**"). T0-06b's acceptance criteria include applying the conventions and the first legacy-derived tables, which also exercises (4).

### 2.2 Inference

**Parent Done requires both children Done.** The parent cannot be closed on T0-06b's mere existence, and cannot be closed on T0-06a alone because the parent's convention criterion is explicitly deferred to T0-06b. Therefore the parent stays **Split** until T0-06b is Done; at that point the first business migration exists and all four parent criteria are satisfiable.

### 2.3 Correction applied

- `TASK_BACKLOG.md` Slice 0 remainder row now reads: *"Parent closes only when **T0-06b is Done** (both children Done; the first business migration then exists). T0-06b already exists as a task; its existence does not close the parent."*
- The T0-06 status now states: *"parent Done requires both `T0-06a` and `T0-06b` Done."*
- The same row in `AUDIT_2026-12-07_REMEDIATION.md` §3.2 was corrected.
- **No child was marked Done.** T0-06a remains Done, T0-06b remains Ready, T0-06 remains Split.

**Owner decision required:** confirm the parent closure rule (both children Done) or issue a different acceptance rule explicitly; the default above follows only the existing acceptance criteria.

---

## 3. D-02 numerical reconciliation

### 3.1 Why the numbers looked inconsistent

**Verified fact.** They are different metrics on different populations:

- **156/298 and 31/72** measure **grade-copy disagreement**: for valuation rows whose `id_cargo` joins to `cargos`, compare `cargos.grado` with `valoracioncargosadmon.grado` / `valoracioncargostaller.grado`. Denominator: joined rows only (298 admin / 72 workshop).
- **131/192 and 45/39** measure **score agreement**: for every valuation row (including orphans), compare the stored `puntaje` with the unweighted sum of the 14 administrative or 12 workshop factor columns. Denominator: all valuation rows (323 admin / 84 workshop).

They are neither replacements nor contradictions. The remediation report used only the score metric in §10 and did not restate the grade-copy metric, which created the appearance of conflicting figures.

### 3.2 Definitions and inclusion criteria

| Aspect | Grade-copy metric | Score metric |
|---|---|---|
| Question | Do the two stored grade copies agree? | Does the stored score equal the factor sum? |
| Population | Valuation rows with a matching cargo | All valuation rows |
| Join | `valoracion*.id_cargo = cargos.id` | none |
| Denominator | 298 admin / 72 workshop | 323 admin / 84 workshop |
| Values compared | `cargos.grado` vs `valoracion*.grado`, trimmed strings | `valoracion*.puntaje` vs `Σ factors` |
| Zero/empty | `'0'` vs `'0'` equal; `'0'` vs `''` or a token **counts as disagreement**; no normalization | `0` factors participate in the sum; “all-zero” = every factor is 0 |
| Incomplete detail | Not filtered; a missing grade copy is a disagreement | Not filtered; all-zero rows are included and counted |
| Orphans | Excluded (25/12) | Included in the 323/84 denominator |
| Nulls | Treated as empty string after trim | Factor nulls treated as 0; `puntaje` null treated as no match |
| Reproducible | Yes | Yes |

### 3.3 Reproduction

New read-only helper: [`scripts/audit_d02_metrics.py`](../../scripts/audit_d02_metrics.py). It reuses the dump resolver/parser from `reconcile_legacy_evidence.py`, prints aggregate counts only, and accepts `--dump`. Output on the 2024-04-26 dump (SHA-256 `aaf49d36…c301a`):

```text
cargos=409 admin_valorations=323 workshop_valorations=84

| Metric                          | Admin | Workshop |
| Valuation rows                  |   323 |       84 |
| Rows joined to a cargo          |   298 |       72 |
| Orphan valuations               |    25 |       12 |
| Grade copies equal              |   142 |       41 |
| Grade copies disagree           |   156 |       31 |
| Score match                     |   131 |       45 |
| Score mismatch                  |   192 |       39 |
| All factors zero                |   277 |       73 |
| All-zero, stored score 0        |    88 |       34 |
| All-zero, stored score non-zero |   189 |       39 |
| Non-zero factors, score mismatch|     3 |        0 |
```

### 3.4 Reconciliation table

| Metric | Previous value | Current value | Definition | Reproducible | Conclusion |
|---|---|---|---|---|---|
| Administrative grade copies disagree | 156/298 | 156/298 | `cargos.grado` ≠ `valoracioncargosadmon.grado`, trimmed, joined rows | **Yes** | Confirmed; same metric and population |
| Workshop grade copies disagree | 31/72 | 31/72 | same definition for workshop | **Yes** | Confirmed |
| Administrative score match/mismatch | 131 match / 192 mismatch (first stated in the remediation report) | 131/192 of 323 | stored `puntaje` = Σ14 factors, all valuation rows | **Yes** | Confirmed; **different metric** from grade copies |
| Workshop score match/mismatch | 45/39 (remediation report) | 45/39 of 84 | stored `puntaje` = Σ12 factors | **Yes** | Confirmed; different metric |
| Administrative all-zero factors | 277 (remediation report) | 277/323 | every factor 0 | **Yes** | Confirmed; 189 of them still have non-zero stored score |
| Workshop all-zero factors | 73 (remediation report) | 73/84 | every factor 0 | **Yes** | Confirmed; 39 non-zero stored score |
| Administrative non-zero-factor mismatch | not reported | 3/323 | mismatch not explained by zero factors | **Yes** | New detail; small residual |
| Administrative derivation vs stored grade | not reported | 3 equal / 75 mismatch / 220 no band | stored `valoracion*.grado` vs band lookup using cargo company scale | **Yes**, exploratory | Not a D-02 baseline; shows the legacy lookup is not reproducible as a simple stored-vs-derived rule |

**Conclusion.** No historical number is wrong or replaced. The grade-copy metric shows the two copies disagree for **52.3%** of joined admin rows (156/298) and **43.1%** of workshop rows (31/72). The score metric shows the stored score is **not derivable** from factors in 59.4% of admin and 46.4% of workshop valuation rows, and the dominant cause is the **189/39 rows with all-zero factors but a non-zero stored score** — i.e., client-authoritative saves, not arithmetic rounding.

**Inference.** The near-total explanation of score mismatches by all-zero factor rows (189 of 192 admin, 39 of 39 workshop) supports T2-08's canonical-recalculation rule and the D-02 provenance decision; the remaining 3 admin mismatches are the only cases where non-zero factors disagree with the stored total.

**Owner decision required:** none for the numbers themselves. The existing D-02 decisions (grade persistence, stale policy, history) remain open and are unaffected by this reconciliation.

---

## 4. D-06 operational data classification (tenant 83)

### 4.1 Population

**Verified fact.** Tenant 83 has **467 kept rows**: **237 catalog rows** in `competencias` (70), `tipo_sector_empresa` (98), `productos_servicios` (14), `glosario` (55), plus **230 operational rows** in the eleven tables below. The 230 are tenant-keyed business data, not shared catalogs.

| Table | Rows on 83 | Business purpose | Tenant-specific? | Inbound references (rows) | Legit shared catalog? | Recommended disposition | Access requirement | Ownership implication |
|---|---:|---|---|---|---|---|---|---|
| `usuarios` | 5 | Accounts that can log in; 4 have `idcargo` inside 83 | Yes | 1 user authored 7 admin valuations; 4 users' `idcargo` in 83; 0 parent links | **No** | Platform-admin only; do not recreate 29 legacy flags; quarantine/review the 4 partial users | No customer login; explicit platform role; audit | Owner must classify each account (vendor, demo, customer, orphan) |
| `cargos` | 56 | Job architecture for 83 | Yes | 43 admin + 13 workshop valuations; 43 + 13 descriptions; 46 payroll; 4 users | **No** | Migrate as tenant-83 operational data, read-only by default; or map to the real company tenant if 83 is production | Tenant-83/platform read; no customer visibility | Owner decides whether 83 data is production, demo, or historical |
| `departamentos` | 30 | Department structure | Yes | 42 cargo refs, 32 payroll refs; 21 distinct departments referenced; 9 unreferenced | **No** | Same as cargos; quarantine the 9 unreferenced if ownership is unknown | Tenant-83/platform read | Same |
| `matriz_nomina` | 48 | Payroll/person rows (PII-sensitive) | Yes | 24 `matriz_desempeno` + 1 `evaluacion_desempeno`; 18 distinct rows referenced | **No** | Migrate only with an approved PII/retention decision; otherwise quarantine; never share | Platform/HR restricted; no cross-tenant read | Highest ownership/PII sensitivity; performance records point at these rows |
| `beneficios` | 17 | Benefit catalog per company | Yes | 16 `calculos_beneficios` refs (archived table); 14 distinct | **No** | Archive with the old benefit model unless owner retains it; do not expose as shared | Platform read only if retained | Owner decides benefit history retention |
| `periodos` | 6 | Benefit periods | Yes | 23 `calculos_beneficios` refs (archived); 4 distinct | **No** | Archive with the old benefit model | Platform read only if retained | Same |
| `nivel_organizativo` | 7 | Organizational levels | Yes | 0 live/current refs | **No** | Migrate as 83 config or quarantine with benefits | Platform read | Same |
| `documento` | 10 | Document metadata | Yes | 0 refs in dump | **No** | Migrate metadata + move files outside web root, or archive; owner approval required | Tenant-83/platform file authorization | File ownership and retention decision |
| `links_interes` | 49 | External links | Yes | 0 refs | **No** | Migrate as 83 content or quarantine; 258 similar rows on tenant 0 need separate disposition | Tenant-83/platform read | Low business risk, ownership unclear |
| `matriz_jerarquizacion` | 1 | Salary-hierarchy configuration | Yes | 0 refs | **No** | Migrate as 83 configuration if 83 is retained | Platform read | Same |
| `matriz_resultados` | 1 | Results configuration | Yes | 0 refs | **No** | Same | Platform read | Same |
| **Total** | **230** | | | | | | | |

**Inference.** The reference chain is dense: every one of the 56 cargos is valued (43 admin + 13 workshop) and 46 are used by payroll; 21 departments are used by cargos/payroll. Deleting or quarantining 83 as "just a catalog" would break historical valuation and payroll parity. Treating it as an ordinary customer would expose PII and operational data to a login account.

**Evidence gap.** `matriz_desempeno`/`evaluacion_desempeno` have **no tenant column**, yet 24 + 1 rows reference 83 payroll rows. Cross-tenant ownership of those performance records cannot be proven from the dump; they must be quarantined for owner review (not silently re-tenanted).

### 4.2 The five users

**Verified facts** (IDs are legacy internal identifiers; no names/emails reproduced):

| User ID | Boolean flags = 1 (of 29) | `p_departamentos` non-empty | `verificado` | `idcargo` on 83 | Authored 83 valuations | Reading |
|---|---:|---|---|---|---|---|
| 61 | **29 / 29** | yes | `verificado` | no | 7 admin | Super-admin-like platform account |
| 161 | 0 | no | `pendiente` | yes | 0 | Minimal account; possibly a worker record |
| 162 | 3 | yes | `pendiente` | yes | 0 | Narrow account |
| 183 | 20 | yes | `pendiente` | yes | 0 | Broad account; still partial |
| 202 | 5 | yes | `pendiente` | yes | 0 | Narrow account |

All five have `status = 1`, no `prueba` value, a permission row, and none is `id_parent` of another 83 user. Login checks neither `verificado` nor `prueba`, so the four pending accounts can authenticate today.

**Inference.** User 61 is the de-facto catalog/platform administrator (all flags, verified, authored valuations). The other four look like company staff or historical records with partial grants; three have `idcargo` inside 83, which suggests operational employment context rather than platform administration.

### 4.3 Alternatives

| Alternative | Description | Advantages | Risks |
|---|---|---|---|
| **A. Platform administration** | One platform identity/role for 83 maintenance; operational data read-only; customer login disabled | Clear least privilege; no per-user 29-flag grants; auditable | Requires a new platform-role concept (not legacy); user 61's identity must be handled explicitly |
| **B. Restricted catalog maintenance** | A role limited to the four shared catalogs; no cargos/payroll/benefits access | Small blast radius; matches actual sharing | Cannot administer 83's operational data; may not fit user 61's historical work |
| **C. Historical preservation** | Migrate the 230 rows under tenant 83, read-only, service/platform access only | Preserves valuation/payroll parity and references | Retains PII; needs retention/ownership decision; no customer use |
| **D. Migration to another tenant** | Re-tenant 83 operational data to the real company if 83 was production | Correct company ownership; reports work normally | Requires owner evidence that the data belongs to that company; re-keying references; audit |
| **E. Quarantine** | Keep in `legacy_tenant83_*` (or unassigned quarantine), no app access, export-only | Safest isolation when ownership is unknown | Loses live parity; S3/S5 historical reports cannot use it without a separate path |

**Recommendation (not approval).** Classify 83 as `SharedCatalog` **for the four catalogs only**; preserve the 230 operational rows under tenant 83 as **read-only historical data** (C) or move them to the confirmed real company (D) once the owner establishes ownership. Create **one platform role** (A) for catalog maintenance; do not carry user 61's 29 flags into a customer account; review users 161/162/183/202 for disablement, worker linkage, or quarantine. Do not expose 83 operational rows to customers.

**Owner decision required:** see §9 (D-06.1–D-06.6).

---

## 5. D-07 constitutional consistency

### 5.1 What the constitution says

**Verified fact.** [`constitution.md`](../../constitution.md) §3 states: *"The legacy `permisos` table has 30 flag-like columns, 22 of which are documented as enforced. Preserve all original values until each is deliberately mapped and approved. Department access is an additional scope, not a substitute for tenant authorization."*

### 5.2 Classification of the 22+8 assertion

| Question | Answer | Evidence |
|---|---|---|
| Is it a verified legacy fact? | **No.** No 22-item list exists in the workspace or reachable history. Three internally consistent partitions fit the arithmetic and disagree on membership. | `MIGRATION_PLAN.md` §2.9: "The authoritative 22/8 split is not in the workspace"; Appendix B has no partition |
| Is it an approved architectural decision? | **No.** No decision record approves a 22/8 mapping; D-07 is Open. | `constitution.md` §10 D-07; no D-07 decision file |
| Is it normatively binding? | **Yes, as prose.** The constitution is binding, but the specific count is descriptive; the binding rule is "preserve all 30 values until deliberately mapped." | `constitution.md` header, §3, §10 |
| Is formal supersession needed if the model changes? | **Yes.** A resource/action model that does not preserve a 22/8 partition must amend §3 via an owner-approved amendment and record D-07. | Constitution amendment rule, §11 |

**Inference.** The "22" is a planning shorthand whose list was lost; treating it as authoritative would encode an arbitrary partition. The actual code taxonomy is **21 route guards + 3 save-endpoint guards + 1 scope + 1 menu-only + 4 unused = 30** (details in the remediation report §9). Conversion of the 30 columns must be traceable regardless of which option is chosen.

### 5.3 Option A — preserve 22+8 with full traceability

| Dimension | Assessment |
|---|---|
| Model | Owner names the 22 enforced and 8 other columns; each gets a policy/claim; `p_*` values retained; a compatibility claim per flag. |
| Migration | 1:1 flag-to-policy mapping; low semantic change; ETL preserves all 30 columns; UI/menu parity easy. |
| Security | Default-deny still required, but coarse page-level flags and super-flags (`p_setup`) persist; least privilege remains weak; save-only/menu-only/scope distinctions must be encoded explicitly. |
| Compatibility | Highest: every legacy gate can be reproduced; no re-interpretation of routes. |
| Constitution/decision changes | A D-07 decision that names all 22 and 8; no amendment needed if the count is confirmed. If the count cannot be evidenced, §3 must at least be annotated as unverified. |
| Acceptance tests | All 30 columns map to exactly one policy/claim; each legacy route/save endpoint has a test; default-deny; cross-tenant/department matrix; no unknown flag authorizes. |
| Main risk | Formalizes an unverifiable partition and keeps the super-flag/save-only defects. |

### 5.4 Option B — formally superseding resource/action model

| Dimension | Assessment |
|---|---|
| Model | `Permisos.{Resource}.{Action}` policies; each legacy flag maps to zero/one/several policies; derived `Legacy.Permiso.{flag}` claims only for migration/reporting and never authorize alone; `p_departamentos` becomes a relation. |
| Migration | Requires a signed 30-row mapping catalog; route and endpoint inventory; category/tenant/department scoping; legacy claims during coexistence. |
| Security | Strongest: default-deny, object-level checks, category and tenant scope, no super-flag, no menu-only authorization, no self-escalation. |
| Compatibility | Medium: legacy flag parity must be demonstrated per route; some old grants may intentionally over/under-grant; UI menus must be regenerated from policies. |
| Constitution/decision changes | **Amendment A-003** to §3 replacing the 22/8 assertion with the policy model; D-07 decision record with the catalog; T1-05/T1-07/T1-08 scope updates. |
| Acceptance tests | Policy matrix per route/endpoint; all 30 flags have a catalog row; default-deny; cross-tenant/cross-department; expired trial/inactive user; revocation next request; category mismatch; unknown flag denies; no legacy claim authorizes alone. |
| Main risk | Semantic decisions not evidenced by legacy; owner must sign the mapping, not infer it. |

**Recommendation (not approval).** Adopt **Option B with a compatibility projection**, because the 22/8 partition is unverifiable and the observed gates are page-level, menu-only, or scope-mixed. This requires a formal **A-003** amendment and a D-07 decision catalog; until then, preserve all 30 values and enforce default-deny. Option A remains valid if the owner can produce the authoritative 22 list and accepts the coarser security model.

**Owner decision required:** choose A or B, name the 22/8 members if A, and approve the supersession path if B. **The constitution was not modified.**

---

## 6. Git branch integration analysis

### 6.1 Verified facts

| Item | Value |
|---|---|
| `origin/main` | `386af8d` (merge of PR #26) — contains neither D-03 nor remediation |
| PR #27 | base `main`, head `fed1c53`, 7 files, +324/−29, `MERGEABLE`/`CLEAN`, no review, both checks pass |
| PR #27 in `main`? | **No** (`git merge-base --is-ancestor fed1c53 origin/main` → false) |
| Remediation branch | `chore/audit-2026-12-07-remediation`; `5d96bdd` at the start of this cycle (parent `fed1c53`), plus the follow-up commit described in §7 |
| PR changes in remediation branch | **Yes, complete**: `fed1c53` is an ancestor; the branch is main → `fed1c53` → `5d96bdd` |
| Remediation-only files | `.github/workflows/backend-quality.yml`, `AUDIT_2026-12-07_REMEDIATION.md`, `CI_GATES.md`, `ENVIRONMENT_MATRIX.md`, `MIGRATION_PLAN.md`, `TASK_BACKLOG.md`, `reconcile_legacy_evidence.py`, `test_reconcile_evidence.py` |
| Duplication inside the branch | **None**: two linear commits, disjoint file sets except the docs that D-03 also touched (linear, not duplicated) |
| Conflict risk | Doc files (`MIGRATION_PLAN.md`, `TASK_BACKLOG.md`) are modified by both commits; a rebase preserves the linear order. A **squash-merge** of PR #27 changes ancestry and can produce doc conflicts during rebase. |

### 6.2 Strategy A — review/merge PR #27 first, then rebase/reapply remediation

**Commit sequence**

1. `386af8d` (main).
2. Merge PR #27 (`fed1c53`) → `M1` on `main` (merge commit, fast-forward, or squash `S1`).
3. Rebase the remediation commits (`5d96bdd..HEAD`) onto `M1` → `R1`:
   - merge-commit/fast-forward case: `git rebase M1` replays only the remediation commit;
   - squash case: `git rebase --onto M1 fed1c53` (otherwise the D-03 patch is replayed as a duplicate).
4. Open a remediation PR for `R1`; merge → `M2`.

**GitHub behavior.** PR #27 merges normally and closes. The remediation PR shows only the 8 remediation files (after a clean rebase) and its checks run on top of D-03.

**Duplicate risk.** Low if the rebase uses the right `--onto` in the squash case. A plain rebase after squash would try to reapply `fed1c53` and duplicate/conflict.

**CI.** PR #27 CI, then remediation PR CI (docs/scripts only, but both workflows still run). No gate is weakened.

**Rollback.** Revert the remediation merge (`R1`/`M2`) and D-03 remains; revert PR #27 independently if needed. Two separate rollback units.

### 6.3 Strategy B — integrate the combined branch after approving the full diff

**Commit sequence**

1. `386af8d` (main).
2. Review `chore/audit-2026-12-07-remediation` (`fed1c53` + `5d96bdd`) as one combined diff.
3. Merge the branch → `M2`; close PR #27 as superseded (do not merge it).

**GitHub behavior.** The combined PR contains D-03 + remediation. PR #27 remains open unless manually closed; its exact commit is now reachable through the merge, but GitHub will not mark it merged automatically.

**Duplicate risk.** High: if PR #27 is merged after the combined branch, `fed1c53` is applied twice (content-equivalent or conflicting); if it is closed without merging, the review trail is split. The combined review must cover source code and governance changes together.

**CI.** One CI run on the combined diff; reviewers must treat the D-03 source review and the documentation corrections as one change.

**Rollback.** Reverting the combined merge removes D-03 and remediation together; finer rollback requires a revert of one commit.

### 6.4 Recommendation

**Strategy A.** It preserves PR #27's independent source review and CI evidence, keeps the remediation change set small and document-only, and gives separate rollback units. Strategy B is acceptable only if the owner explicitly wants one combined review and accepts closing PR #27 unmerged.

**Owner decision required:** choose A or B and authorize the merge/rebase. **No push, merge, rebase, cherry-pick, or branch change was performed.**

---

## 7. Corrections made and verification

### 7.1 Corrections

| File | Change | Basis |
|---|---|---|
| [`TASK_BACKLOG.md`](./TASK_BACKLOG.md) | T0-06 remainder row and parent status now require **T0-06b Done** for parent closure; existence of the task no longer closes the parent | Parent acceptance criteria; T0-06a defers conventions to T0-06b |
| [`AUDIT_2026-12-07_REMEDIATION.md`](./AUDIT_2026-12-07_REMEDIATION.md) | Same T0-06 row corrected; dated D-02 reconciliation note added to §10 with both metric definitions and reproduced values | Follow-up findings; `scripts/audit_d02_metrics.py` |
| [`scripts/audit_d02_metrics.py`](../../scripts/audit_d02_metrics.py) | New read-only, reproducible D-02 metric calculator; aggregate counts only; reuses the evidence parser/resolver | Makes 156/298, 31/72, 131/192, 45/39 auditable |
| [`AUDIT_2026-12-07_FOLLOWUP.md`](./AUDIT_2026-12-07_FOLLOWUP.md) | This report | Deliverable |

**Not changed:** `constitution.md`, ADRs, any decision record, `src/`, `tests/`, migrations, package versions, CI gate policy, `global.json`, `Legacy/`, PR #27, `MIGRATION_PLAN.md` numerical rows, or any historical audit number.

### 7.2 Verification executed in this cycle

| Check | Result |
|---|---|
| `python3 scripts/audit_d02_metrics.py` | PASS — reproduces 156/298, 31/72, 131/192, 45/39, 277/73, 189/39 |
| `~/.dotnet/dotnet build BPlaboral.slnx -warnaserror` | PASS — 0 warnings, 0 errors |
| PostgreSQL 18.6 + `BPLABORAL_REQUIRE_POSTGRES=1 ~/.dotnet/dotnet test BPlaboral.slnx --filter "Category!=Accessibility" --no-build` | PASS — 130 passed, 0 failed, 0 skipped |
| `~/.dotnet/dotnet format BPlaboral.slnx --verify-no-changes --no-restore` | PASS |
| `python3 scripts/test_scanners.py` | PASS — 6 tests |
| `python3 scripts/test_reconcile_evidence.py` | PASS — 7 tests |
| `python3 scripts/scan_secrets.py` / `scan_pii.py` | PASS — 164 paths each |
| `python3 scripts/check_table_dispositions.py` | PASS — 74 tables; 41 keep / 33 dead-archive |
| `python3 scripts/reconcile_legacy_evidence.py --check` | PASS — 74 tables, 19,078 rows, all `UNRESOLVED` |
| `python3 -m py_compile scripts/audit_d02_metrics.py` | PASS |
| `git diff --check` | PASS |
| `git ls-files Legacy` | 0 tracked |
| `git status` | working tree clean except the two intentionally untracked governance files (see §7.3) |

**Not executed:** axe/Playwright, Aspire AppHost runtime, Release build, production deployment/migration/backup, ETL, fresh production dump. Their status is unchanged and none is claimed as verified.

### 7.3 Final Git state

- Branch: `chore/audit-2026-12-07-remediation` (not pushed).
- Baseline commit: `5d96bdd`; this follow-up commits the files listed in §7.1 on the same branch; no merge/rebase/push was performed.
- Untracked and intentionally not committed: `.github/copilot-instructions.md`, `.github/prompts/`.
- PR #27: open, unmerged, unmodified (`fed1c53`).

---

## 8. Remaining uncertainties

| # | Uncertainty | Type | Impact |
|---|---|---|---|
| U-1 | Does the owner accept "both children Done" as the T0-06 parent rule? | Inference needing confirmation | T0-06 closure; does not block S1 |
| U-2 | The "derivation vs stored grade" exploratory metric (3/75/220 admin; 1/14/57 workshop) uses the cargo company scale; its exact legacy lookup may differ | Inference | Not used for D-02 acceptance |
| U-3 | 83 operational data may be production, demo, or historical; the 5 users' roles are inferred from flags, not from owner records | Evidence gap | D-06 classification, PII/retention, login |
| U-4 | 24 `matriz_desempeno` + 1 `evaluacion_desempeno` rows reference 83 payroll but have no tenant column; ownership cannot be proven | Evidence gap | Quarantine required; no silent re-tenancy |
| U-5 | Tenant 1 (3 payroll rows, no company/users) and 11 orphan permission rows remain unclassified | Evidence gap | D-06 per-table disposition |
| U-6 | The 22/8 partition cannot be recovered from the workspace; the three candidate partitions are inferences | Evidence gap | D-07 Option A/B |
| U-7 | Legacy password formats (44 reversible, 38 bcrypt, 9 other) and trial behaviour are static observations | Evidence gap | T1-05 scope, forced reset |
| U-8 | All counts derive from the 2024-04-26 dump; no fresh production snapshot | Provisional evidence | Revalidate before ETL |
| U-9 | D-08 production facts were not re-audited in this cycle | Out of scope | Still not safe to deploy |

---

## 9. Owner decisions required

**A. T0-06 and Slice 0**

1. Confirm the T0-06 parent rule: Done only when **T0-06a + T0-06b** are Done (recommended), or record a different rule.
2. T0-06b data-convention approval (unchanged).
3. T0-15 Slice 0 acceptance (unchanged; T0-04 optional).

**B. D-02**

4. Grade persistence option (B recommended): stored canonical grade + append-only history.
5. Legacy grade-copy disposition; stale policy; re-grade ownership/transaction; history retention; consumer rendering. (No new numerical decision is required.)

**C. D-06**

6. What tenant 83 is, and whether its 230 operational rows are production, demo, or historical.
7. Disposition of each of the 11 tables (migrate as 83/read-only, re-tenant, archive, or quarantine).
8. Disposition of the five users: platform role for 61; review/disable/quarantine 161/162/183/202; no 29-flag carry-over; no customer login.
9. Shared-catalog list (four tables) and read-only rule; exclude 83 operational rows.
10. Tenant 0 disposition and tenant 1 / orphan permissions cleanup.
11. Whether performance rows that reference 83 payroll are quarantined pending ownership.

**D. D-07**

12. Choose **Option A** (preserve 22/8 with traceability) or **Option B** (resource/action supersession).
13. If A: name the 22 enforced and 8 other columns.
14. If B: authorize **amendment A-003** to `constitution.md` §3 and a D-07 decision record with the 30-row catalog.
15. Approve default-deny, department-as-relation, trial/registration policy, account bridge/sunset, and role model.

**E. Git**

16. Choose integration Strategy A (recommended) or B; authorize the merge/PR sequence. No branch was changed in this cycle.

**F. Governance**

17. Decide the fate of the two untracked agent-governance files (keep local, amend, or delete).

---

## 10. Recommended next execution sequence

1. **Owner confirms this follow-up and the T0-06 rule.** No code change is required for T0-06.
2. **Git Strategy A:** merge PR #27 after review; rebase `5d96bdd` (and this follow-up commit) onto the merged `main`; open a small remediation PR; run both CI workflows.
3. **Owner signs D-06 and D-07.** These remain the critical path: D-06 for tenant 83/0/1 and the five users; D-07 for the 22/8 decision and the policy catalog. Record decision files; do not implement routes yet.
4. **Owner signs D-02** (grade persistence/history) in parallel; schedule T2-09/T2-10/T2-11 only after their S1/S2 prerequisites.
5. **Approve T0-06b conventions and record T0-15 acceptance** to close Slice 0 administratively.
6. **Only then start S1** (T1-01/T1-02, T0-10, T1-07/T1-08) with default-deny and the cross-tenant matrix.
7. **D-08 later:** no production deployment until hosting/secrets/RPO-RTO/auth/deploy pipeline decisions are signed.
8. **Optional housekeeping:** add `$HOME/.dotnet` to `PATH`; decide whether to rename the dump or keep the supported alias; decide the governance files.
9. **Re-run the full suite after every merge** (build, PostgreSQL tests, format, scanners, dispositions, reconcile check, D-02 metric script) and keep the legacy app as the fallback.

**Objective check.** This cycle corrected a real parent-task error, removed a numerical ambiguity with reproducible evidence, classified the 230 exceptional rows, established the constitutional status of the 22/8 claim without changing it, and preserved PR #27 and all gates. The remaining work is signature work, not code.

---

*Prepared as an independent follow-up audit. It does not approve or sign D-02, D-06, D-07 or D-08, does not merge/push any branch, does not modify PR #27, and does not execute ETL, migrations, or production operations.*
