# HardwareHub

Bilingual (Arabic / English) electronics components store: ASP.NET Core 10 MVC, EF Core, SQL Server, Identity.

- **Catalog**: 12 part families, 40+ sub-families, 400+ parts, seeded idempotently by SKU (`Data/CatalogSeed.cs`).
- **Component identity**: every part has a reference designator (U12, R3, D7, M2…) and a generated technical drawing
  (`Helpers/ComponentArt.cs`). Resistor colour bands, capacitor codes, LED colours, pin counts and screens come from the part's specs.
  Hover (or tap) a card to "power it on".
- **Orders**: guest or account checkout, cash on delivery, stock deducted atomically.
- **Email notifications** (MailKit): order confirmation to the customer (in the language they ordered in), new-order alert
  to the store owner, and a status email on every admin change (Confirmed, Shipped, Delivered, Cancelled).
- **Admin** (`/Admin`): dashboard, orders with status workflow (cancelling restores stock), price/stock/featured editing.

## Run locally

```powershell
cd HardwareHub
dotnet user-secrets set "Seed:AdminPassword" "<choose one>"
dotnet run --launch-profile http
```

The database is created and migrated on first start. In Development, emails are written as `.eml` files to
`HardwareHub/App_Data/mail` instead of being sent (`Email:PickupDirectory`).

## Deploy to MonsterASP.NET

Quick way (manual upload): run `powershell -ExecutionPolicy Bypass -File .\package.ps1`. It builds the site into
`HardwareHub-upload.zip`; upload that to the site's `wwwroot` in the MonsterASP File Manager and Extract it, then do step 4.

1. In the MonsterASP panel, create a website (.NET 10) and an **MS SQL** database. Note the connection details.
2. Download the website's **Web Deploy publish profile** (`.publishsettings`).
3. Publish: in Visual Studio, *Publish → Import Profile* and pick that file; or from the command line:
   ```powershell
   dotnet publish HardwareHub/HardwareHub.csproj -c Release /p:PublishProfile=<path to .pubxml>
   ```
4. On the server (File Manager), copy `appsettings.Production.json.example` to `appsettings.Production.json` and fill in:
   - `ConnectionStrings:conString`: the MonsterASP SQL Server connection string
   - `Email:SmtpUser` / `SmtpPassword`: a Gmail address and a Gmail **App Password** (Google Account → Security → App passwords)
   - `Email:AdminNotifyAddress`: where new-order alerts go
   - `Seed:AdminPassword`: the first admin's password (created on first start)
   - `AllowedHosts`: your site's hostname, e.g. `hardwarehub.runasp.net`
5. Restart the site. Tables are migrated and the catalog is seeded automatically on first start.

If a settings value is missing or the database can't be reached, the site shows a setup page that says which one.
Once it runs, open `/health`: it shows whether the database is connected, how many parts are loaded and whether email is configured.

If the site does not start, set `stdoutLogEnabled="true"` in `web.config`, reload, and read `logs/stdout*`.
If emails are not arriving, check the log for SMTP errors: some hosts block outbound port 587, in which case use the host's SMTP relay.

## E2E tests (optional)

A Playwright suite is in `e2e/` (not run as part of this delivery). It starts the app against a separate
`HardwareHub_E2E` database: `cd e2e; npm install; npx playwright install chromium; npx playwright test`.
