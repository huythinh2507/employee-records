# Employee Records

A C# Blazor WebAssembly site for storing employee information taken from PDF or Excel files, and finding it again with search. It is a static site, so it runs on GitHub Pages. The data lives in a Supabase Postgres database.

## What it does

- **Import**: upload `.pdf`, `.xlsx`, `.xls` or `.csv` files. Each table is turned into employee records: name, CCCD, position, and every other column (amounts, pay period, payment method and so on) kept as details. You can check and correct the rows before saving.
- **Scanned PDFs** are supported. Pages are rendered with pdf.js, the table grid is found from the ruled lines, and each cell is read with Tesseract OCR (Vietnamese). PDFs that already contain text skip OCR.
- **Search** by name, CCCD, position, document title or any detail value. Accents are optional: `nguyen thi` finds `Nguyễn Thị`. Click a name to see every record for that person.
- **Duplicates** are skipped: importing the same file twice does not add rows twice.
- **Export** all records as JSON.

Files are read in the browser and never uploaded anywhere. Only the extracted records are sent to Supabase.

### What a table needs

A header row with a name column (`Họ và tên`, `Họ tên`, `Tên nhân viên`, `Name`) and either an ID column (`Số CCCD`, `CMND`) or a position column (`Chức vụ`, `Chức danh`, `Vị trí`). Lines above the table that start with `DANH SÁCH` become the document title. `STT` and `Ký nhận` columns are ignored, and the `Tổng cộng` row ends the table.

## Access warning

The database policies in [supabase/migrations/0001_employee_records.sql](supabase/migrations/0001_employee_records.sql) let **anyone who has the site's URL read, add and delete records**, with no login. The records include CCCD numbers. To restrict access, add Supabase Auth and change the policies from `anon` to `authenticated`.

## Project layout

```
src/EmployeeRecords.Core     parsing (PDF grid, Excel, table to records), search folding, service, repository contract
src/EmployeeRecords.Web      Blazor WebAssembly app, Supabase repository, pdf.js / Tesseract interop
tests/EmployeeRecords.Core.Tests
supabase/migrations          database schema and row-level security policies
.github/workflows/deploy.yml test, publish and deploy to GitHub Pages
```

## Setup

1. **Database**: run `supabase/migrations/0001_employee_records.sql` in the Supabase SQL editor.
2. **Repository variables** (Settings > Secrets and variables > Actions > Variables):
   - `SUPABASE_URL`: `https://<project-ref>.supabase.co`
   - `SUPABASE_PUBLISHABLE_KEY`: the project's publishable (anon) key. It is public by design. Never use the secret or service-role key or the database password here.
3. **GitHub Pages**: Settings > Pages > Source: **GitHub Actions**. Every push to `main` runs the tests and deploys.

## Local development

Requires the .NET 10 SDK.

Create `src/EmployeeRecords.Web/wwwroot/appsettings.Development.json` (git-ignored):

```json
{
  "Supabase": {
    "Url": "https://<project-ref>.supabase.co",
    "PublishableKey": "<publishable key>"
  }
}
```

Then:

```
dotnet test
dotnet run --project src/EmployeeRecords.Web
```
