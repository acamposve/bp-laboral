# Legacy source (local reference only)

The legacy PHP application lives locally at `Legacy/app/`. It is intentionally **not committed** to
this repository:

- it contains hardcoded production database credentials and encryption constants;
- it includes uploads and tenant data that may be personal;
- its embedded `.git` is damaged and must not become a submodule/gitlink.

The legacy source is still the evidence base for the Phase 0 reports. Keep it outside Git and
refer to the hash manifests in [`docs/phase0/M0-01-drift-report.md`](../docs/phase0/M0-01-drift-report.md).
The upstream history is available at `https://github.com/ceronale/sidecomsf.git` if needed.
