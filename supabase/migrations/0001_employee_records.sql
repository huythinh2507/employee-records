create extension if not exists pg_trgm with schema extensions;

create table if not exists public.employee_records (
    id uuid primary key default gen_random_uuid(),
    full_name text not null check (char_length(full_name) between 1 and 200),
    citizen_id text not null default '' check (char_length(citizen_id) <= 32),
    position text not null default '' check (char_length(position) <= 200),
    document_title text not null default '' check (char_length(document_title) <= 500),
    source_file text not null default '' check (char_length(source_file) <= 260),
    details jsonb not null default '[]'::jsonb
        check (jsonb_typeof(details) = 'array' and pg_column_size(details) < 16384),
    search_text text not null default '' check (char_length(search_text) <= 8000),
    dedupe_key text not null unique check (char_length(dedupe_key) = 64),
    imported_at timestamptz not null default now()
);

create index if not exists employee_records_name_idx on public.employee_records (full_name, id);
create index if not exists employee_records_imported_idx on public.employee_records (imported_at desc, id);
create index if not exists employee_records_search_idx
    on public.employee_records using gin (search_text extensions.gin_trgm_ops);

alter table public.employee_records enable row level security;

revoke all on public.employee_records from anon, authenticated;
grant select, insert, delete on public.employee_records to anon, authenticated;

-- Public by owner's decision: anyone with the site link can read, add and delete records.
drop policy if exists "employee_records public read" on public.employee_records;
create policy "employee_records public read" on public.employee_records
    for select to anon, authenticated using (true);

drop policy if exists "employee_records public insert" on public.employee_records;
create policy "employee_records public insert" on public.employee_records
    for insert to anon, authenticated with check (true);

drop policy if exists "employee_records public delete" on public.employee_records;
create policy "employee_records public delete" on public.employee_records
    for delete to anon, authenticated using (true);
