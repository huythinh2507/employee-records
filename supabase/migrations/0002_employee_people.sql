create extension if not exists unaccent with schema extensions;

alter table public.employee_records
    add column if not exists employee_code text not null default '' check (char_length(employee_code) <= 32);

drop view if exists public.employee_people;
drop view if exists public.employee_record_people;

-- A person is keyed by MNV, else CCCD, else accent-free name.
create view public.employee_record_people
with (security_invoker = true) as
select
    r.id,
    r.full_name,
    r.citizen_id,
    r.employee_code,
    r.position,
    r.document_title,
    r.source_file,
    r.details,
    r.imported_at,
    r.search_text,
    n.name_key,
    case
        when r.employee_code <> '' then 'mnv:' || r.employee_code
        when r.citizen_id <> '' then 'cccd:' || r.citizen_id
        else 'name:' || n.name_key
    end as person_key
from public.employee_records r
cross join lateral (
    select lower(trim(regexp_replace(extensions.unaccent(r.full_name), '\s+', ' ', 'g'))) as name_key
) n;

create view public.employee_people
with (security_invoker = true) as
select
    person_key,
    max(employee_code) as employee_code,
    coalesce((array_agg(citizen_id order by imported_at desc, id desc) filter (where citizen_id <> ''))[1], '') as citizen_id,
    (array_agg(full_name order by imported_at desc, id desc))[1] as full_name,
    coalesce((array_agg(position order by imported_at desc, id desc) filter (where position <> ''))[1], '') as position,
    count(distinct name_key)::int as name_count,
    array_agg(distinct full_name order by full_name) as names,
    string_agg(search_text, ' ') as search_text
from public.employee_record_people
group by person_key;

revoke all on public.employee_record_people, public.employee_people from anon, authenticated;
grant select on public.employee_record_people, public.employee_people to anon, authenticated;

notify pgrst, 'reload schema';
