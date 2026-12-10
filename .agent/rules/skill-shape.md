# Skill Shape

Structure and wording for every `.agent/skills/<name>/SKILL.md`. Applies to new and edited skills. Pipeline phase bodies live in `.agent/workflow/phases/<name>.md`; their `SKILL.md` is a thin wrapper.

## Section order

1. **Frontmatter** — `name` (matches folder), `description`. Description starts with the action, then `Use when …` and lists triggers. Add `disable-model-invocation: true` only for skills the user must invoke by name.
2. **Title** — one H1, then one sentence stating the purpose.
3. **When to use** — bullets of triggers. Name companion skills here, not elsewhere.
4. **Inputs** — what the skill needs. State what to ask for when an input is missing. Omit when there are none.
5. **Steps** — numbered. One action per step.
6. **Topic sections** — optional. Sections that the steps point to, such as task shapes, a description template, or tool operations. Place them between Steps and Output format. Name each by its topic.
7. **Output format** — exact template or one example. Omit when the skill edits files and returns no report.
8. **Done when** — checkable criteria. No "ensure" or "appropriate".
9. **Never** — hard prohibitions only. One line each.

Reference material (tables, long examples, variant details) goes in a sibling file and is linked from the step that needs it. Move a topic section to a sibling file when it applies to only one variant of the skill.

`SKILL.md` has 150 lines or fewer, counting the frontmatter.

Align an existing skill to this rule when you next edit it. Do not rewrite skills only to conform.

## Writing rules (from ASD-STE100)

- One instruction per sentence. Imperative, active voice: "Run X", not "X should be run".
- Procedure sentences: 20 words or fewer. Descriptive sentences: 25 words or fewer.
- One term for one meaning. Pick a word (`task`, `batch`, `spec`) and keep it. Do not alternate synonyms.
- Put the condition or warning before the step it affects.
- Name the value, command, or tool. Avoid "ensure", "appropriate", "as needed", "etc.", "properly".
- Use a list or table for 3 or more parallel items.

## Not adopted

The ASD-STE100 approved dictionary and its aviation vocabulary. Use the writing rules only.
