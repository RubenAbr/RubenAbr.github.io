# Portfolio API

ASP.NET Core 10 Web API voor projecten en blogposts. De API gebruikt Entity Framework Core met SQL Server LocalDB, ASP.NET Core Identity en authenticatiecookies. De xUnit-tests controleren de routes via HTTP.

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

## Registreren, inloggen en lokaal rollen toekennen

- `POST /api/auth/register` maakt een account aan met de rol `Gast`.
- `POST /api/auth/login` controleert het wachtwoord en geeft bij succes een authenticatiecookie terug.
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
