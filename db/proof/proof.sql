-- Proof row of the dual data-path self-test (standalone wsa_proof database). Repeatable.
create table if not exists public.proof_row (
    id      integer       primary key,
    label   text          not null,
    amount  numeric(12,2) not null,
    created date          not null
);

insert into public.proof_row (id, label, amount, created)
values (1, 'ALDER', 12.50, date '2026-01-01')
on conflict (id) do update
    set label = excluded.label, amount = excluded.amount, created = excluded.created;

delete from public.proof_row where id <> 1;
