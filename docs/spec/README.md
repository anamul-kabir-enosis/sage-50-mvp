# Product specification

This folder holds the frozen product specification of the Workshop Accounting MVP.

| File | Content |
| --- | --- |
| `workshop-accounting-mvp-specification.md` | Workshop Accounting MVP specification, version 2.1 (frozen) |

## Frozen file

- The specification is frozen at version 2.1. Do not edit it. A change to the product scope needs a new version, agreed with the instructor, in its own ticket.
- SHA-256: `3b90b452a7b7085146534efec502ba6b119515edec1d54a761e4f3747bfee2d9` (28,378 bytes).
- `.gitattributes` marks the file `-text`, so Git never converts its line endings on add or checkout. The committed blob and every checkout keep the hash above, whatever `core.autocrlf` is set to.

Check a checkout:

```powershell
(Get-FileHash docs/spec/workshop-accounting-mvp-specification.md -Algorithm SHA256).Hash.ToLower()
```

## What is not here

Only the specification is copied into the repository. No third-party training material, and nothing derived from it, is committed in this folder or anywhere else in the repository.
