# Portfolio API

ASP.NET Core 10 Web API voor projecten en blogposts. De API gebruikt Entity Framework Core met SQL Server LocalDB, ASP.NET Core Identity en authenticatiecookies. De xUnit-tests controleren de routes via HTTP.

Je kunt het project op twee manieren lokaal starten:

- **Met Docker Compose** (frontend, API en database in containers): zie [Starten met Docker Compose](#starten-met-docker-compose).
- **Zonder containers** (LocalDB, `dotnet run` en `npm run dev`): zie [Database instellen en migraties toepassen](#database-instellen-en-migraties-toepassen) en verder.

Publiceren naar Azure gaat via GitHub Actions: zie [Publiceren naar Azure](#publiceren-naar-azure) en [docs/AZURE_STAPPEN.md](docs/AZURE_STAPPEN.md).

## Starten met Docker Compose

Vereist: Docker Desktop (Linux-containers) en de .NET 10 SDK (voor `dotnet ef`).

| Service | Wat draait er? | Bereikbaar op |
| --- | --- | --- |
| `web` | Nginx met de React-productiebuild; stuurt `/api` door naar de API | <http://localhost:8080> |
| `api` | ASP.NET Core-API (Kestrel op poort 8080) | alleen binnen het Compose-netwerk: `http://api:8080` |
| `db` | SQL Server 2022 (`mcr.microsoft.com/mssql/server:2022-latest`) met benoemd volume `portfolio-data` | binnen Compose `db:1433`, vanaf de laptop `127.0.0.1:14330` |

### 1. Configuratie invullen

Kopieer `.env.example` naar `.env` en kies een eigen lokaal wachtwoord. `.env` staat in `.gitignore` en `.dockerignore` en wordt nooit gecommit.

```powershell
Copy-Item .env.example .env
```

SQL Server eist minimaal 8 tekens met hoofdletter, kleine letter, cijfer en symbool. Gebruik geen puntkomma of aanhalingstekens.

### 2. Database starten en migraties toepassen

```powershell
docker compose up -d --wait db
```

Zet de connectionstring voor de laptop in een omgevingsvariabele (alleen voor deze terminal) en pas de migraties toe. Gebruik `127.0.0.1` en niet `localhost`: `localhost` kan naar IPv6 (`::1`) wijzen, terwijl de container alleen op `127.0.0.1` luistert.

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=127.0.0.1,14330;Database=PortfolioDb;User Id=sa;Password=JOUW_WACHTWOORD;TrustServerCertificate=True"
dotnet tool restore
dotnet ef database update --project PortfolioApi/PortfolioApi.csproj
```

### 3. De hele applicatie starten

```powershell
docker compose up -d --build
docker compose ps
```

Open <http://localhost:8080>. De eerste keer is de lijst leeg.

### 4. Testrollen toekennen

Registreer via de website een account (rol `Gast`). Pas bovenaan `PortfolioApi/scripts/AssignRole.sql` het e-mailadres en de rol (`Editor` of `Admin`) aan en voer het script uit in de databasecontainer:

```powershell
docker compose cp PortfolioApi/scripts/AssignRole.sql db:/tmp/AssignRole.sql
docker compose exec db /opt/mssql-tools18/bin/sqlcmd -C -I -S localhost -U sa -P "JOUW_WACHTWOORD" -d PortfolioDb -i /tmp/AssignRole.sql
```

Log daarna opnieuw in. (`-I` zet `QUOTED_IDENTIFIER` aan; dat eist SQL Server voor de Identity-tabellen.)

### 5. Gegevensbehoud controleren

Maak als Editor een project aan en vervang daarna alle containers:

```powershell
docker compose up -d --force-recreate
```

Het project bestaat nog: de databasebestanden staan in het benoemde volume `portfolio-data`, niet in de container. Je moet wel opnieuw inloggen, omdat de nieuwe API-container nieuwe sleutels voor de sessiecookie heeft.

`docker compose down` verwijdert containers en netwerk maar bewaart het volume. **`docker compose down -v` verwijdert ook het volume en dus alle lokale data.**

## Publiceren naar Azure

De workflow `.github/workflows/ci-cd.yml` heeft drie jobs:

1. **verify**: voert de bestaande xUnit-tests (`dotnet test PortfolioWebsite.slnx`) en de React-build (`npm ci` + `npm run build`) uit. Bij iedere push en pull request naar `main`, en bij een handmatige start.
2. **publish**: bouwt de images `portfolio-api` en `portfolio-web`, met de commit-SHA als tag, en zet ze in Azure Container Registry. Draait alleen als `verify` slaagt, de run vanaf `main` komt en de repositoryvariabele `ENABLE_AZURE_DEPLOYMENT` op `true` staat. Een mislukte test of build blokkeert dus het publiceren.
3. **deploy**: zet de nieuwe images in de twee Azure Container Apps.

De eenmalige inrichting van Azure (resources, secrets, migraties en testrollen) staat in [docs/AZURE_STAPPEN.md](docs/AZURE_STAPPEN.md). Het testproject wordt niet gedeployed.

### Opnieuw publiceren

Commit en push een wijziging naar `main` (of start de workflow handmatig via **Actions > Portfolio CI en CD > Run workflow**). De workflow test, bouwt en publiceert de nieuwe versie. De Azure-database blijft staan, dus bestaande projecten, blogposts en accounts blijven bewaard. Na een publicatie moet je mogelijk opnieuw inloggen.

## Uitvoer builds en tests

### dotnet test output
  PortfolioApi.Tests test net10.0 succeeded (5,6s)

Test summary: total: 21, failed: 0, succeeded: 21, skipped: 0, duration: 5,5s
Build succeeded in 9,4s

### npm run build output
> frontend@0.0.0 build
> vite build

vite v8.4.3 building client environment for production...
✓ 113 modules transformed.
computing gzip size...
dist/index.html                   0.46 kB │ gzip:  0.29 kB
dist/assets/index-DePcVPLF.css    3.65 kB │ gzip:  1.28 kB
dist/assets/index-DgxzgeMu.js   272.91 kB │ gzip: 85.50 kB

✓ built in 382ms

## Vereisten

- .NET 10 SDK
- SQL Server LocalDB
- `dotnet-ef` versie 10

Installeer de EF Core CLI-tool indien nodig:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.*
```

Is de tool al geinstalleerd, werk hem dan bij:

```powershell
dotnet tool update --global dotnet-ef --version 10.0.*
```

## Database instellen en migraties toepassen

Controleer of de LocalDB-instantie bestaat en start hem indien nodig:

```powershell
sqllocaldb info MSSQLLocalDB
sqllocaldb start MSSQLLocalDB
```

Voeg de lokale connection string toe met User Secrets. Dit bewaart de instelling buiten de repository. De instelling hieronder gebruikt Windows-authenticatie en bevat geen wachtwoord:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=PortfolioIdentityDb;Trusted_Connection=True;MultipleActiveResultSets=true" --project .\PortfolioApi\PortfolioApi.csproj
```

Voer de migraties uit vanuit de repositorymap:

```powershell
dotnet ef database update --project .\PortfolioApi\PortfolioApi.csproj --startup-project .\PortfolioApi\PortfolioApi.csproj -- --environment Development
```

Dit maakt de Identity-tabellen en de tabellen voor projecten en blogposts aan. De API maakt de database niet automatisch aan met `EnsureCreated()`.

## API starten

Start de API met het HTTPS-profiel:

```powershell
dotnet run --project .\PortfolioApi\PortfolioApi.csproj --launch-profile https
```

Swagger is beschikbaar op <https://localhost:7019>. Het HTTP-profiel gebruikt <http://localhost:5039>.

## React-frontend starten

De frontend staat in de map `frontend` (React + Vite + React Router). Vereist: Node.js 22.12 of nieuwer.

Start eerst de API (zie hierboven), open daarna een tweede terminal:

```powershell
cd frontend
npm install
npm run dev
```

Open <http://localhost:5173>.

**Krijg je een 502 en in de Vite-terminal `http proxy error ... ECONNREFUSED`?** Dan draait de API niet op `https://localhost:7019`. Controleer in de API-terminal of er `Now listening on: https://localhost:7019` staat. Crasht de API bij het opstarten met een LocalDB-fout (`Local Database Runtime error`), start LocalDB dan eerst handmatig met `sqllocaldb start MSSQLLocalDB` en start de API opnieuw.

### Hoe frontend, API en database lokaal samenwerken

```
React-component  →  src/api/projects.js  →  src/api/client.js (fetch /api/...)
     →  Vite-proxy (localhost:5173/api)  →  ASP.NET API (https://localhost:7019/api)
     →  Controller → Service → EF Core  →  SQL Server LocalDB
```

- `vite.config.js` stuurt alles onder `/api` door naar `https://localhost:7019`. Voor de browser draaien React en de API daardoor op dezelfde origin; CORS is lokaal niet nodig.
- `client.js` gebruikt `credentials: "include"`, zodat de browser de Identity-cookie meestuurt.
- Na een paginaverversing roept `AuthContext.jsx` `GET /api/auth/me` aan om de gebruiker en rollen op te halen. Alleen bij `Editor` of `Admin` toont React de beheerknoppen.
- De API controleert zelf bij iedere schrijfactie de rol met `[Authorize(Roles = "Editor,Admin")]`. Zonder sessie volgt `401`, als Gast `403`; React toont daar een uitleg bij.
- Er staan geen wachtwoorden, sleutels of tokens in de frontendcode of in localStorage. De sessie zit alleen in de HttpOnly-cookie van Identity.

### Cookies en CSRF

- Frontend en API hebben voor de browser één origin: lokaal via de Vite-proxy of Nginx, in Azure via de Nginx-container die `/api` doorstuurt. CORS is daardoor niet nodig.
- De sessiecookie `Portfolio.Session` is `HttpOnly` en `SameSite=Lax`. Buiten Development is hij ook `Secure`, dus alleen via HTTPS.
- **CSRF:** de API controleert bij iedere POST, PUT en DELETE een antiforgery-token (`AutoValidateAntiforgeryToken`). `client.js` haalt vóór iedere schrijfactie een token op via `GET /api/security/csrf` en stuurt het mee in de header `X-CSRF-TOKEN`. Zonder geldig token antwoordt de API met `400`. Het token vervangt de login- en rolcontrole niet: zonder sessie blijft het `401`, als Gast `403`.
- Zet `secure: false` in de Vite-proxy alleen lokaal in; in productie controleert Nginx het certificaat van de API wel.

## Registreren, inloggen en lokaal rollen toekennen

- `POST /api/auth/register` maakt een account aan met de rol `Gast`.
- `POST /api/auth/login` controleert het wachtwoord en geeft bij succes een authenticatiecookie terug.
- `POST /api/auth/logout` verwijdert de authenticatiecookie.
- `GET /api/auth/me` geeft `email` en `roles` van de ingelogde gebruiker terug, of `401` zonder sessie.
- `GET /api/security/csrf` geeft een CSRF-token terug dat bij iedere schrijfactie (ook register, login en logout) in de header `X-CSRF-TOKEN` mee moet.
- Nieuwe wachtwoorden moeten minimaal acht tekens bevatten en voldoen ook aan Identity's standaardregels voor hoofdletters, kleine letters, cijfers en speciale tekens.

Editor en Admin worden alleen lokaal toegekend:

1. Registreer eerst de betreffende gebruiker via de registratie-route.
2. Verbind in SSMS met `(localdb)\MSSQLLocalDB` via Windows-authenticatie en selecteer de database `PortfolioIdentityDb`.
3. Open `PortfolioApi/scripts/AssignRole.sql`. Pas bovenaan `@Email` aan naar het geregistreerde account en `@RoleName` naar `Editor` of `Admin`; voer het script uit. Herhaal dit voor iedere roltoekenning.
4. Laat de gebruiker daarna opnieuw inloggen. Een bestaande cookie bevat nog de rollen van het moment waarop die cookie is uitgegeven.

Het script maakt geen accounts of wachtwoorden aan. Plaats wachtwoorden of andere sleutels niet in de repository.

## Tests uitvoeren

Voer vanuit de repositorymap uit:

```powershell
dotnet test .\PortfolioWebsite.slnx
```

De tests gebruiken `WebApplicationFactory`/`TestServer` en een tijdelijke SQLite-database in het geheugen. Ze wijzigen de lokale SQL Server-database niet.

### Route- en testoverzicht

| Route | Toegang | Verwacht resultaat | Relevante tests |
|---|---|---|---|
| `POST /api/auth/register` | Iedereen | `201`; nieuwe gebruiker krijgt `Gast` | `AuthEndpointTests.Register_CreatesGastUserAndReturnsCreated` |
| `POST /api/auth/login` | Iedereen | `200` en cookie bij geldige gegevens; `401` bij onjuist wachtwoord | `AuthEndpointTests.Login_WithValidCredentialsReturnsCookie`; `AuthEndpointTests.Login_WithWrongPasswordReturnsUnauthorized` |
| `GET /api/projects` | Publiek | `200` | `ProjectCrudTests.GetAll_ReturnsCreatedProject`; `AuthorizationTests.GetRoutes_ArePublic` |
| `GET /api/projects/{id}` | Publiek | `200` bij bestaand ID; `404` bij ontbrekend ID | `ProjectCrudTests.GetById_ReturnsProject`; `ProjectCrudTests.Delete_RemovesProject`; `AuthorizationTests.GetRoutes_ArePublic` |
| `POST /api/projects` | Editor of Admin | `201`; anoniem `401`; Gast `403` | `ProjectCrudTests.Create_PersistsProject`; `AuthorizationTests.WriteRoutes_WithoutLoginReturnUnauthorized`; `AuthorizationTests.WriteRoutes_AsGastReturnForbidden`; `AuthorizationTests.WriteRoutes_AsAdminAreAllowed` |
| `PUT /api/projects/{id}` | Editor of Admin | `204`; anoniem `401`; Gast `403`; ontbrekend ID `404` | `ProjectCrudTests.Update_ChangesStoredProject`; `ProjectCrudTests.Update_MissingProjectReturnsNotFound`; autorisatietests hierboven |
| `DELETE /api/projects/{id}` | Editor of Admin | `204`; anoniem `401`; Gast `403`; ontbrekend ID `404` | `ProjectCrudTests.Delete_RemovesProject`; `ProjectCrudTests.Delete_MissingProjectReturnsNotFound`; autorisatietests hierboven |
| `GET /api/blogposts` | Publiek | `200` | `BlogpostCrudTests.GetAll_ReturnsCreatedBlogpost`; `AuthorizationTests.GetRoutes_ArePublic` |
| `GET /api/blogposts/{id}` | Publiek | `200` bij bestaand ID; `404` bij ontbrekend ID | `BlogpostCrudTests.GetById_ReturnsBlogpost`; `BlogpostCrudTests.Delete_RemovesBlogpost`; `AuthorizationTests.GetRoutes_ArePublic` |
| `POST /api/blogposts` | Editor of Admin | `201`; anoniem `401`; Gast `403` | `BlogpostCrudTests.Create_PersistsBlogpost`; autorisatietests hierboven |
| `PUT /api/blogposts/{id}` | Editor of Admin | `204`; anoniem `401`; Gast `403`; ontbrekend ID `404` | `BlogpostCrudTests.Update_ChangesStoredBlogpost`; `BlogpostCrudTests.Update_MissingBlogpostReturnsNotFound`; autorisatietests hierboven |
| `DELETE /api/blogposts/{id}` | Editor of Admin | `204`; anoniem `401`; Gast `403`; ontbrekend ID `404` | `BlogpostCrudTests.Delete_RemovesBlogpost`; `BlogpostCrudTests.Delete_MissingBlogpostReturnsNotFound`; autorisatietests hierboven |

`AuthorizationTests.WriteRoutes_AsAdminAreAllowed` controleert dat Admin alle schrijfmethoden voor beide resources mag uitvoeren. De CRUD-tests gebruiken Editor voor de normale create-, update- en delete-stromen. Bij POST, PUT en DELETE controleren de tests ook wat er met de gegevens gebeurt.
