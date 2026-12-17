# WSA-07 review fixes SUP501, SUP502: verify summary

Evidence logs: docs/evidence/WSA-07/cc56/review-fixes/ (paths scrubbed of user, machine and repo root)

RED (expected, new tests only, fail by RED: assertion, build 0 errors)
00a unit-managed Testing.FaultPointsTests Debug: 30 run, 3 failed (the three new log tests), 27 passed
00b integration-db CatalogRefusal Debug: 9 run, 3 failed (guard, removal hint, documented removal SQL), 6 passed

GREEN
01 unit-managed Testing.FaultPointsTests Debug      exit=0 executed=30 passed=30 failed=0 warnings=0 (was 26; +4 new tests)
02 unit-managed Interop.FaultPointsTests Debug      exit=0 executed=2  passed=2  failed=0 warnings=0
03 unit-native FaultPointHookTests Debug            exit=0 executed=4  passed=4  failed=0 warnings=0
04 integration-db CatalogRefusal Debug              exit=0 executed=9  passed=9  failed=0 warnings=0 (was 5; +4 new tests, temporary catalog)
05 build Debug -Clean                               exit=0 warnings=0 errors=0
06 build Release -Clean                             exit=0 warnings=0 errors=0
07 unit-managed ReleaseBinaryScanTests Release      exit=0 executed=3  passed=3  failed=0 warnings=0 (no term change needed; new strings are inside WSA_TEST_HOOKS)

Notes
- No mouse- or keyboard-driven test run; no UI lock used.
- Native side not changed: its header-only parser does not know the managed-only modes, so a line there would report valid managed entries as ignored.
- Guard name rule: wsa_test_ prefix. Harness TempCatalog and WSA-08 tests (tests/Fixtures/PgTestDatabase) both create catalogs as wsa_test_*, no conflict.
