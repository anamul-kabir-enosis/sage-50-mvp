# WSA-05 CI drop note (T002)

No hosted CI is used for this ticket (plan decision D10, ADR-0002). `.github/workflows/build.yml` is owned by WSA-05 but is not created; it stays absent. Verification runs locally through `build/build.ps1` against the developer PostgreSQL 18 server.
