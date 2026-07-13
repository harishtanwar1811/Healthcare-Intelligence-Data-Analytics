# IPI Pro — Specimen Check-In

Full Stack Developer technical assignment for Seven Seas Strategies.  
A self-contained vertical slice: Vue 3 front-end + ASP.NET Core 8 API + SQLite via EF Core.

---

## Running locally

### Prerequisites
- .NET 8 SDK
- Node.js 20+

### Backend

```bash
cd backend/SpecimenCheckIn.Api
dotnet run
# API starts on http://localhost:5000
# SQLite database (specimen_checkin.db) is created and seeded on first run
```

Seed data: **Lab 1 "Riverside Lab"** (manifests MF-2026-0042, MF-2026-0040) and  
**Lab 2 "Northgate Derm"** (manifest MF-2026-0039 with one flagged specimen).

### Frontend

```bash
cd frontend
npm install
npm run dev
# App starts on http://localhost:5173
```

Open `http://localhost:5173`. Use the **Lab** dropdown in the header to switch between tenants.  
The Vite dev server proxies `/api/*` to `http://localhost:5000`.

### Tests

```bash
cd backend
dotnet test
```

---

## Stack & DB choice

| Layer | Choice | Reason |
|-------|--------|--------|
| Backend | ASP.NET Core 8 minimal API + controllers | Meets the spec; familiar and production-ready |
| ORM | EF Core 8, code-first | Clean migrations, strong LINQ, global query filters for tenant isolation |
| Database | **SQLite** | Fastest local setup; zero infrastructure. Connection string in `appsettings.json`; swap for Azure SQL by changing one line |
| Frontend | Vue 3 + Composition API + Pinia + Vite | Modern, lightweight; Pinia is idiomatic Vue 3 state management |
| HTTP client | Axios | Interceptor support for injecting `X-Lab-Id` header on every request |

---

## Section 6 — Write-Up

### 1. Azure Topology

```
Browser
  └─> Azure Front Door (TLS termination, WAF)
        └─> Azure Static Web Apps  ← Vue build (CDN)
        └─> App Service (Linux, .NET 8)  ← ASP.NET Core API
              └─> Azure SQL (General Purpose tier)
              └─> Azure Key Vault  ← connection strings, secrets
              └─> Application Insights  ← telemetry
```

**Request path for a Check-In action:**  
Browser → Front Door (TLS + WAF) → App Service → EF Core query with tenant filter → Azure SQL  
→ response back through the same path.

Storage / async work: specimen images or reports would land in **Azure Blob Storage**;  
async notifications (e.g. "discrepancy raised") would use **Azure Service Bus** + Functions.  
The app itself remains stateless — no sticky sessions.

---

### 2. Tenant Isolation

**How the code enforces it:**

EF Core's [Global Query Filter](https://learn.microsoft.com/en-us/ef/core/querying/filters) on `Manifest`:

```csharp
modelBuilder.Entity<Manifest>()
    .HasQueryFilter(m => _tenantContext.LabId == 0 || m.LabId == _tenantContext.LabId);
```

`_tenantContext` is a scoped `ITenantContext` that reads `X-Lab-Id` from the request header
(production: a JWT claim). The filter is applied at the DbContext level — every LINQ query
against `Manifests` gets a `WHERE LabId = @id` clause automatically appended.

`Specimen` and `Discrepancy` records are accessed only through their owning `Manifest` (via
`Include`), so they inherit isolation transitively. A Lab A request that queries manifest IDs
belonging to Lab B always gets a 404 — not a 403, which would confirm the resource exists.

**Keeping it honest as the codebase grows:**

- `LabId == 0` (the bypass used for migrations/seeding) **never** appears at runtime — the
  constructor throws if the header is absent during a real request.
- Add an architecture test (using ArchUnitNET or a Roslyn analyser) that fails CI if
  `.IgnoreQueryFilters()` is called outside of the test project.
- The `TenantIsolationTests` suite (cross-tenant 404 coverage) runs on every PR.

---

### 3. HIPAA-Aware Handling

**In transit**
- HTTPS enforced end-to-end: HSTS header, TLS 1.2+ minimum on App Service and Front Door.
- Patient names and specimen codes never appear in URL path segments or query strings
  (POST body only) — HTTP logs therefore contain no PHI.

**At rest**
- Azure SQL uses **Transparent Data Encryption (TDE)** by default (AES-256).
- Backups are geo-redundant and encrypted with the same key.
- In a production build, consider column-level encryption for `Patient` names using
  Always Encrypted, so the application layer cannot read decrypted values in plaintext from
  application logs.

**In logs**
- Structured logging (Serilog/Application Insights) is configured to exclude request bodies.
- Log entries reference `ManifestId` and `SpecimenId` (non-PHI surrogate keys) — never
  patient names, DOBs, or diagnosis codes.
- Application Insights sampling is tuned to drop routine 200 OK traffic; anomalies (4xx, 5xx)
  are always sampled and alerted.
- Log retention policy set to 90 days; cold logs archived to Blob Storage with access logging.

---

## Stretch goal implemented

None in the core submission (time budget). With more time I would add **Audit log** first:
an immutable `AuditEvent` table (ManifestId, SpecimenId, Action, PerformedBy, Timestamp)
appended on every receive/flag/close. No UPDATE or DELETE on this table. This is the highest
compliance value for a HIPAA-adjacent system.

---

## With more time I would…

- **Auth**: replace the `X-Lab-Id` stub with Azure AD B2C JWT validation; the
  `ITenantContext` interface makes this a one-file swap without touching the isolation logic.
- **Audit log**: immutable event table as described above.
- **Off-manifest bottle**: accept a scan of an unknown specimen code, create the Specimen
  record with `OffManifest` discrepancy in a single transaction.
- **SignalR real-time updates**: push specimen status changes to other technicians viewing the
  same manifest simultaneously.
- **Front-end tests**: Vitest + Vue Testing Library for the SpecimenTable component; Playwright
  for the happy-path end-to-end.
- **CI pipeline**: GitHub Actions workflow — `dotnet test`, `npm run build`, Docker image push
  to Azure Container Registry on merge to `main`.
