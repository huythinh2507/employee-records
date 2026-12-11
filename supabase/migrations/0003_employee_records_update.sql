grant update on public.employee_records to anon, authenticated;

-- Public by owner's decision: anyone with the site link can edit records.
drop policy if exists "employee_records public update" on public.employee_records;
create policy "employee_records public update" on public.employee_records
    for update to anon, authenticated using (true) with check (true);
