# Architecture decisions

This folder holds the architecture decision records (ADRs) of the Workshop Accounting MVP. An ADR records one decision that a later ticket must not reverse silently: a technology choice, a contract between layers, or a deviation from the plan that the instructor accepted.

## Naming

- One file per decision: `ADR-NNNN-<slug>.md`, for example `ADR-0001-solution-layout.md`.
- `NNNN` is the next free four-digit number. `<slug>` is a short lower-case name with hyphens.
- Copy [`0000-template.md`](0000-template.md) and fill in every section. The template itself is not a decision.

## Rules

- The ticket that makes the decision writes the ADR inside its own owned paths and names itself in the *Ticket* section.
- An ADR never contradicts `.agent/constitution.md`. A decision that needs a constitution change goes to the instructor first.
- A decision is never edited after it is accepted. A new ADR supersedes it, and the old one changes only its *Status* line to `Superseded by ADR-NNNN`.
