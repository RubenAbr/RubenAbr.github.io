# Eenmalige Azure-inrichting

Deze handleiding is gebaseerd op `docs/AZURE_STAPPEN.md` uit het MovieLab-voorbeeld (les 11 en 12) en aangepast voor dit project: **SQL Server** in plaats van PostgreSQL, en de EF Core-migraties worden **eenmalig handmatig** toegepast.

Je maakt de resources één keer aan in je Azure for Students-abonnement. Daarna publiceert GitHub Actions iedere nieuwe versie. Controleer bij iedere stap de kostenraming en houd je tegoed in de gaten.

## 1 Resources

Maak één resource group voor deze opdracht, bijvoorbeeld `rg-portfolio`, in een regio die je abonnement toestaat. Azure for Students beperkt de regio's via de policy *Allowed resource deployment regions* (te vinden onder **Policy > Assignments**). In dit project is alles aangemaakt in **Austria East**. Maak daarin:

| Resource | Instellingen |
| --- | --- |
| Azure Container Registry | Basic, admin user uit |
| Container Apps environment (bijv. `cae-portfolio`) | Consumption, één gezamenlijke omgeving, Monitoring: *Don't save logs* (in dit abonnement wordt dit een **Express**-environment, zie stap 3) |
| API Container App `portfolio-api` | aanmaken in **stap 3** via Cloud Shell; externe HTTPS-ingress, min 0 en max 1 replica |
| Web Container App `portfolio-web` | aanmaken in **stap 3** via Cloud Shell; externe HTTPS-ingress, min 0 en max 1 replica |
| Azure SQL Database | nieuwe logische server met **SQL authentication** (eigen beheerdersnaam en wachtwoord), database `PortfolioDb`, tier **Basic** (5 DTU, 2 GB) |

Maak de twee Container Apps **niet** in de portal aan. In een Express-environment moet de registry-inlog meegegeven worden op het moment dat je de app aanmaakt (zie stap 3).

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

Sla deze connectionstring nergens op. Je typt hem in stap 3 één keer in Cloud Shell; daar wordt hij de secret `portfolio-db` van de API-app. De API krijgt deze omgevingsvariabelen:

| Naam | Waarde |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__DefaultConnection` | verwijzing naar de secret `portfolio-db` (`secretref:portfolio-db`) |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` |

Beide ingresses accepteren **alleen HTTPS** (*Allow insecure connections* uit). Azure beëindigt HTTPS vóór de container. Met `ASPNETCORE_FORWARDEDHEADERS_ENABLED` ziet ASP.NET Core toch dat het oorspronkelijke verzoek HTTPS was. Dat is nodig voor de `Secure`-cookies en de CSRF-tokens.

## 3 Container Apps aanmaken (Cloud Shell)

### Waarom dit anders is dan in MovieLab

Een Express-environment is in dit Azure for Students-abonnement niet te vermijden: de portal en de CLI (`az containerapp env create`, met en zonder `--enable-workload-profiles false`) maakten steeds een Express-environment. Express heeft beperkingen die de MovieLab-aanpak onmogelijk maken. Ze zijn allemaal getest:

| MovieLab-aanpak | Wat er in Express gebeurt |
| --- | --- |
| Images ophalen met een **managed identity** + `AcrPull` | Niet ondersteund (`ExpressSystemAssignedIdentityNotSupported`). Een app waarop de identity al aanstaat, is daarna niet meer te wijzigen. |
| Registry-inlog later instellen (portal of `az containerapp registry set`) | Het ophalen van images breekt (`Authentication failed when pulling container image`), met het admin-account én met een token, ook met een wachtwoord dat elders wel werkt. |
| API met een **interne** ingress | De interne naam (`portfolio-api.internal.…`) wijst naar hetzelfde publieke IP-adres, het HTTPS-certificaat klopt niet voor die naam, en de korte appnaam (`http://portfolio-api`) bestaat niet. De frontend kan de API zo niet bereiken. |

Wat wel werkt:

- een **ACR-token** met alleen leesrechten op de twee images, meegegeven **bij het aanmaken** van de app;
- daarna alleen nog `az containerapp update --image …` (dat doet de workflow);
- een **externe HTTPS-ingress** voor de API.

### Stappen

Voer dit uit nadat de workflow minstens één keer images heeft gepubliceerd (job *publish*). Gebruik als `TAG` de commit-SHA van die run; je ziet de tags bij de registry onder *Services > Repositories*. Open **Cloud Shell** (knop `>_` in de portal, kies Bash):

```bash
ACR=portfolioruben.azurecr.io
TAG=<commit-sha van een gepubliceerde versie>

# Token dat alleen portfolio-api en portfolio-web mag lezen.
# 2>/dev/null voorkomt dat de CLI het wachtwoord als waarschuwing op het scherm zet.
TOKEN_PW=$(az acr token create -n ca-pull -r portfolioruben \
  --repository portfolio-api content/read --repository portfolio-web content/read \
  --query "credentials.passwords[0].value" -o tsv 2>/dev/null)

# Typ de connectionstring uit stap 2; hij wordt niet getoond.
read -s -p "Connectionstring van de database: " DB; echo

az containerapp create -n portfolio-api -g rg-portfolio --environment cae-portfolio \
  --image $ACR/portfolio-api:$TAG \
  --registry-server $ACR --registry-username ca-pull --registry-password "$TOKEN_PW" \
  --secrets "portfolio-db=$DB" \
  --env-vars ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__DefaultConnection=secretref:portfolio-db \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
  --ingress external --target-port 8080 --transport auto \
  --min-replicas 0 --max-replicas 1 -o none

API_HOST=$(az containerapp show -n portfolio-api -g rg-portfolio \
  --query properties.configuration.ingress.fqdn -o tsv)

az containerapp create -n portfolio-web -g rg-portfolio --environment cae-portfolio \
  --image $ACR/portfolio-web:$TAG \
  --registry-server $ACR --registry-username ca-pull --registry-password "$TOKEN_PW" \
  --env-vars "API_ORIGIN=https://$API_HOST" \
  --ingress external --target-port 8080 --transport auto \
  --min-replicas 0 --max-replicas 1 -o none

unset DB TOKEN_PW
```

Laat de **Admin user** van de registry uit. Het token-wachtwoord en de connectionstring staan daarna alleen als secret in de apps, niet in GitHub of in de repository.

**Belangrijk:** wijzig de registry-instellingen van de apps hierna niet meer. Moet het token-wachtwoord vervangen worden, verwijder dan beide apps en voer deze stap opnieuw uit. De database blijft daarbij gewoon bestaan.

### Gevolg van de externe API-ingress

De API is nu ook rechtstreeks via internet aan te roepen, niet alleen via de frontend. Dat is aanvaardbaar, om drie redenen:

- Alle routes hebben dezelfde beveiliging als via de frontend: de Identity-cookie, rollen en het CSRF-token.
- Alleen HTTPS wordt geaccepteerd.
- De API gebruikt het IP-adres van de client nergens voor, dus een vervalste `X-Forwarded-For`-header heeft geen effect.

Nginx in de frontend praat met de API via HTTPS en controleert daarbij het certificaat.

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
