# Eenmalige Azure-inrichting

Deze handleiding is gebaseerd op `docs/AZURE_STAPPEN.md` uit het MovieLab-voorbeeld (les 11 en 12) en aangepast voor dit project: **SQL Server** in plaats van PostgreSQL, en de EF Core-migraties worden **eenmalig handmatig** toegepast.

Je maakt de resources één keer aan in je Azure for Students-abonnement. Daarna publiceert GitHub Actions iedere nieuwe versie. Controleer bij iedere stap de kostenraming en houd je tegoed in de gaten.

## 1 Resources

Maak één resource group voor deze opdracht, bijvoorbeeld `rg-portfolio`, in een regio die je abonnement toestaat. Azure for Students beperkt de regio's via de policy *Allowed resource deployment regions* (te vinden onder **Policy > Assignments**). In dit project is alles aangemaakt in **Austria East**. Maak daarin:

| Resource | Instellingen |
| --- | --- |
| Azure Container Registry | Basic, admin user uit |
| Container Apps environment | Consumption, één gezamenlijke omgeving, Monitoring: *Don't save logs* |
| API Container App (bijv. `portfolio-api`) | interne ingress (HTTP), min 0 en max 1 replica |
| Web Container App (bijv. `portfolio-web`) | externe (publieke) ingress, min 0 en max 1 replica |
| Azure SQL Database | nieuwe logische server met **SQL authentication** (eigen beheerdersnaam en wachtwoord), database `PortfolioDb`, tier **Basic** (5 DTU, 2 GB) |

Gebruik bij het aanmaken van de twee Container Apps de voorgestelde quickstart-image. De workflow vervangt die image later door jouw images en zet de target port op 8080. Kies single revision mode en maximaal één replica per app.

**Waarom Basic en niet de gratis database?** De gratis aanbieding (*Apply offer*, serverless) wordt niet in elke regio ondersteund; in Austria East mislukte die met *ProvisioningDisabled*. Basic kost ongeveer $5 per maand van het studententegoed, heeft een vaste prijs en pauzeert niet, dus er is geen trage eerste aanvraag. Zet bij de database **Workload environment** op *Development*, anders stelt de portal een dure Hyperscale-configuratie voor.

**Logs:** de logbestemming *Azure Monitor* wordt niet ondersteund voor dit type environment en Log Analytics kost geld per GB. Met *Don't save logs* kun je de uitvoer van een container nog steeds live bekijken via **Monitoring > Log stream** van de app.

## 2 Database bereikbaar maken en de API configureren

Ga naar de SQL-server > **Networking**:

- Laat *Public network access* aan, met beperkte firewallregels.
- Voeg je **eigen IP-adres** toe (*Add your client IPv4 address*). Dat is nodig voor de migraties en de roltoekenning hieronder.
- Voeg voor de API het **uitgaande IP-adres** van de Container Apps environment toe. Je vindt het bij de environment onder *Overview* of *Networking*. Lukt dat niet, dan kun je als alternatief *Allow Azure services and resources to access this server* aanzetten. Dat staat alle Azure-diensten toe, dus niet alleen jouw app.
- In dit project is de environment van het type **Express**. Dat type heeft geen vast uitgaand IP-adres, daarom staat *Allow Azure services and resources to access this server* aan. De database blijft beschermd met SQL-authenticatie en een versleutelde verbinding (`Encrypt=True`).
- Maak **geen** regel die alle internetadressen toestaat (`0.0.0.0` tot `255.255.255.255`).

Kopieer bij de database onder **Connection strings** de ADO.NET-string. Hij heeft deze vorm:

```text
Server=tcp:SERVERNAAM.database.windows.net,1433;Initial Catalog=PortfolioDb;User ID=GEBRUIKER;Password=WACHTWOORD;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;
```

Vervang `{your_password}` door het beheerderswachtwoord (zonder accolades). Gebruik je de gratis serverless database, zet `Connection Timeout` dan op 60, zodat de verbinding kan wachten tot een gepauzeerde database weer actief is. Bij Basic is de standaardwaarde 30 genoeg.

Maak in de **API Container App** onder *Settings > Secrets* een secret `portfolio-db` met deze connectionstring. Stel daarna onder *Containers > Environment variables* in:

| Naam | Waarde |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__DefaultConnection` | *Reference a secret* → `portfolio-db` |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` |

Laat bij beide ingresses **Allow insecure connections uit** staan. Azure beëindigt HTTPS vóór de container. Met `ASPNETCORE_FORWARDEDHEADERS_ENABLED` ziet ASP.NET Core toch dat het oorspronkelijke verzoek HTTPS was. Dat is nodig voor de `Secure`-cookies en de CSRF-tokens. Deze instelling is alleen veilig omdat de API een **interne** ingress heeft en dus niet rechtstreeks vanaf internet bereikbaar is.

## 3 Images kunnen ophalen

De MovieLab-handleiding laat beide apps images ophalen met een **system assigned managed identity** en de rol **AcrPull**. In dit project kan dat niet: de portal maakte `cae-portfolio` aan als **Express**-environment, en daar wordt een managed identity op een Container App niet ondersteund (`ExpressSystemAssignedIdentityNotSupported`). Erger nog: een app waarop de identity al aanstaat, is daarna niet meer te wijzigen, ook niet om de identity uit te zetten. Beide apps moesten daarom verwijderd en zonder identity opnieuw aangemaakt worden. Zet bij een Express-environment dus **geen** identity aan op de apps.

Ook het **admin-account** van de registry werkt niet in Express (`BuildFailed: Authentication failed when pulling container image`, ook via de portal getest). Wat wel werkt, is een **repository-scoped ACR-token** met alleen leesrechten. Een Express-environment is in dit Azure for Students-abonnement niet te vermijden: ook via de CLI (`az containerapp env create`, met en zonder `--enable-workload-profiles false`) maakte Azure steeds een Express-environment.

1. Maak eenmalig in **Cloud Shell** (knop `>_` in de portal) het token aan. Het wachtwoord hoef je niet te bewaren:

   ```bash
   az acr token create -n ca-pull -r portfolioruben \
     --repository portfolio-api content/read --repository portfolio-web content/read \
     --query name -o tsv
   ```

   Let op: de CLI toont het gegenereerde wachtwoord als waarschuwing op het scherm. Dat is niet erg, want de workflow maakt bij iedere deploy een nieuw wachtwoord en het oude vervalt daarmee.
2. Laat de **Admin user** van de registry uit.
3. De workflow maakt bij iedere deploy een nieuw wachtwoord voor het token met `az acr token credential generate` (de GitHub-identity mag dat via Contributor op de resource group), maskeert het in de log met `::add-mask::` en geeft het door met `az containerapp registry set --username ca-pull --password …`. Azure bewaart het als secret in de app.

Het token mag alleen deze twee images **lezen**. Het wachtwoord staat nergens in GitHub of in de repository en wordt bij elke deploy vervangen.

## 4 GitHub mag publiceren (OIDC)

De workflow meldt zich bij Azure aan met OpenID Connect. Er staat dus geen Azure-wachtwoord in GitHub.

1. Maak in je GitHub-repository onder **Settings > Environments** het environment **`azure`**. Beperk de deploymentbranch tot `main`.
2. Maak een identiteit voor GitHub. De MovieLab-handleiding gebruikt een **app registration** in Microsoft Entra ID, maar studenten van De Haagse Hogeschool mogen die niet aanmaken ("You don't have access"). Dit project gebruikt daarom een **user-assigned managed identity** `id-github-portfolio` in `rg-portfolio`. Die werkt op dezelfde manier met OIDC en wordt mee verwijderd met de resource group.
3. Voeg bij die identity onder *Settings > Federated credentials* een credential toe. Kies het scenario *GitHub Actions deploying Azure resources*, vul gebruikersnaam en repository in (let op: de repository heet op GitHub `RubenAbr/RubenAbr.github.io`), kies entity type **Environment** en vul `azure` in. Er staan twee credentials: één met het nieuwe subject-formaat met vaste ID's (`repo:RubenAbr@189989001/RubenAbr.github.io@1371212110:environment:azure`) en één met het klassieke formaat (`repo:RubenAbr/RubenAbr.github.io:environment:azure`). Zo werkt het ongeacht welk formaat GitHub uitgeeft. Zie ook de [officiële OIDC-handleiding](https://docs.github.com/en/actions/how-tos/secure-your-work/security-harden-deployments/oidc-in-azure).
4. Geef de identity via *Access control (IAM)* twee rollen: **Contributor** op de resource group en **AcrPush** op de registry.
5. Vul in het GitHub-environment `azure` de volgende **variables** in:

| Variable | Waarde |
| --- | --- |
| `AZURE_CLIENT_ID` | Client ID van de managed identity (of van de app registration) |
| `AZURE_TENANT_ID` | Directory (tenant) ID |
| `AZURE_SUBSCRIPTION_ID` | ID van je abonnement |
| `RESOURCE_GROUP` | naam van de resource group |
| `ACR_NAME` | naam van de registry, zonder `.azurecr.io` |
| `ACR_LOGIN_SERVER` | loginserver, bijvoorbeeld `jouwregistry.azurecr.io` |
| `API_APP` | naam van de API Container App |
| `WEB_APP` | naam van de web Container App |

IDs en resourcenamen zijn configuratie, geen geheimen. Het databasewachtwoord staat alleen in het Container App-secret, niet in GitHub of in de repository.

## 5 Migraties toepassen (eenmalig, handmatig)

Voer dit uit vanaf je laptop, vanuit de repositorymap. Je IP-adres moet in de firewall staan (stap 2). Het wachtwoord wordt gevraagd met `Read-Host -AsSecureString`, zodat het niet op het scherm, niet in je PowerShell-geschiedenis en niet in een bestand in de repository terechtkomt:

```powershell
$geheim = Read-Host "Wachtwoord SQL-beheerder" -AsSecureString
$wachtwoord = [System.Net.NetworkCredential]::new("", $geheim).Password
$env:ConnectionStrings__DefaultConnection = "Server=tcp:portfolio-sql-ruben.database.windows.net,1433;Initial Catalog=PortfolioDb;User ID=portfolioadmin;Password=$wachtwoord;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"
dotnet tool restore
dotnet ef database update --project PortfolioApi/PortfolioApi.csproj
Remove-Item Env:ConnectionStrings__DefaultConnection
Remove-Variable geheim, wachtwoord
```

Dit maakt de Identity-tabellen en de tabellen `Projects` en `Blogposts` aan. Er worden geen lokale gegevens meegenomen: de Azure-database begint leeg. De API maakt bij het opstarten zelf de rollen `Gast`, `Editor` en `Admin` aan.

## 6 Eerste publicatie

Controleer eerst dat de job `verify` slaagt. Maak daarna in GitHub onder **Settings > Secrets and variables > Actions > Variables** de **repositoryvariabele** `ENABLE_AZURE_DEPLOYMENT` met de waarde `true`.

Push naar `main`, of kies **Actions > Portfolio CI en CD > Run workflow** op `main`. Na een geslaagde run staat de publieke URL in de samenvatting van de run, onder *Website: https://...*.

## 7 Een Editor- of Admin-account

1. Registreer via de live website een account. Het krijgt de rol `Gast`.
2. Open in de Azure-portal de database > **Query editor** en log in met de SQL-beheerder. Je IP-adres moet in de firewall staan.
3. Plak de inhoud van `PortfolioApi/scripts/AssignRole.sql`, pas bovenaan `@Email` en `@RoleName` (`Editor` of `Admin`) aan en voer het uit.
4. Log op de website opnieuw in.

Er bestaan geen accounts met een standaardwachtwoord. Publieke registratie geeft nooit Editor of Admin.

## 8 Controle en een volgende versie

Controleer op de publieke HTTPS-URL:

- de lijsten en details van projecten en blogposts, en een detailpagina die je rechtstreeks opent en ververst;
- registratie (rol Gast), login, logout en `GET /api/auth/me`;
- CRUD als Editor en als Admin, plus een geweigerde schrijfactie (`401` zonder login, `403` als Gast).

Wijzig voor de tweede versie een zichtbare tekst, bijvoorbeeld de footer in `frontend/src/components/Footer.jsx`. Commit en push naar `main`. Controleer daarna de nieuwe tekst en een project of blogpost dat al vóór de update online stond.

Houd de omgeving beschikbaar tot het feedbackgesprek en controleer je verbruik. Ruim de resource group daarna op.

## Bronnen

- MovieLab les 11 en 12: `README.md` en `docs/AZURE_STAPPEN.md`
- <https://learn.microsoft.com/en-us/azure/container-apps/github-actions>
- <https://docs.github.com/en/actions/how-tos/secure-your-work/security-harden-deployments/oidc-in-azure>
- <https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying>
- <https://learn.microsoft.com/en-us/azure/azure-sql/database/free-offer>
- <https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer>
