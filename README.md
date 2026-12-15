# Portfolio API

ASP.NET Core 10 Web API voor projecten en blogposts. De API gebruikt Entity Framework Core met SQL Server LocalDB, ASP.NET Core Identity en authenticatiecookies. De xUnit-tests controleren de routes via HTTP.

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

### Aandachtspunten vóór deployment (cookies en CSRF)

- Lokaal zijn frontend en API dankzij de proxy dezelfde origin. Na deployment op verschillende domeinen zijn CORS (`WithOrigins(...)` + `AllowCredentials()`) en cookie-instellingen nodig (`SameSite=None` en `Secure` verplicht via HTTPS).
- Met cookie-authenticatie is CSRF een risico: een andere site kan de browser een verzoek laten sturen waarbij de cookie meegaat. Houd `SameSite` zo strikt mogelijk (bij voorkeur frontend en API op hetzelfde domein) of voeg antiforgery-tokens toe.
- Zet `secure: false` in de Vite-proxy alleen lokaal in; in productie hoort een geldig certificaat.

## Registreren, inloggen en lokaal rollen toekennen

- `POST /api/auth/register` maakt een account aan met de rol `Gast`.
- `POST /api/auth/login` controleert het wachtwoord en geeft bij succes een authenticatiecookie terug.
- `POST /api/auth/logout` verwijdert de authenticatiecookie.
- `GET /api/auth/me` geeft `email` en `roles` van de ingelogde gebruiker terug, of `401` zonder sessie.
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
