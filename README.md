# LevelUp

Gamificeret planlægningsplatform - svendeprøveprojekt.

## Struktur

```
backend/             ASP.NET Core Web API (.NET 10) - LevelUp.slnx
frontend/            React + TypeScript (Vite)
docker-compose.yml   SQL Server 2022 og Mailpit (test-mailserver) til udvikling
```

## Kom i gang

Krav: .NET 10 SDK, Node.js 22+ og Docker Desktop.

### Database og mail (Docker)

1. Kopiér `.env.example` til `.env` og vælg en stærk adgangskode til `MSSQL_SA_PASSWORD`.
2. Start SQL Server og Mailpit:

   ```bash
   docker compose up -d
   ```

   SQL Server kører på `localhost,14330` (port 14330, så den ikke konflikter med en lokal SQL Server på 1433).
   Data gemmes i Docker-volumen `levelup-sqldata` og overlever genstart.

   Mailpit fanger alle e-mails API'et sender (bekræftelses- og loginkoder). Læs dem på **http://localhost:8025**.
   Under udvikling havner SMS'er også i Mailpit, mærket med tagget **SMS** (klik på tagget, eller søg `tag:SMS`).

3. Gem hemmelighederne i user-secrets. De ligger uden for repoet:

   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,14330;Database=LevelUp;User Id=sa;Password=<adgangskode-fra-.env>;TrustServerCertificate=True" --project backend/LevelUp.Api
   ```

   ```bash
   dotnet user-secrets set "Jwt:SigningKey" "<tilfældig tekst på mindst 32 tegn>" --project backend/LevelUp.Api
   ```

   Valgfrit - opretter en bekræftet demo-bruger (`demo@levelup.local`) og demo-vennen Mia (`mia@levelup.local`,
   med en ugeplan for de næste uger) med denne adgangskode:

   ```bash
   dotnet user-secrets set "DemoUser:Password" "<adgangskode>" --project backend/LevelUp.Api
   ```

Når API'et starter i Development, kører det automatisk nye migrations og opretter demo-data.

### Backend

```bash
dotnet run --project backend/LevelUp.Api --launch-profile http
```

API'et kører på http://localhost:5105. Tjek: http://localhost:5105/api/health

Swagger UI ligger på **http://localhost:5105/swagger**, hvor alle endpoints kan ses og afprøves.
Det rå OpenAPI-dokument ligger på http://localhost:5105/openapi/v1.json. Begge findes kun i Development.

### Frontend

```bash
cd frontend
npm install
npm run dev
```

Frontenden kører på http://localhost:5173 og kalder API'et via `VITE_API_URL` i `frontend/.env.development`.

Login i frontenden (`frontend/src/auth`):

- `AuthProvider` gemmer access token og bruger i `localStorage`, så man forbliver logget ind ved genindlæsning,
  og logger automatisk ud, når tokenet udløber.
- axios sender tokenet med på alle kald (`api/client.ts`). Svarer API'et `401` på et kald med token, logges brugeren ud.
- `RequireAuth` sender brugere uden login til `/login` og tilbage til den side, de prøvede at åbne, efter login.
- Sider: `/register` → `/confirm` (kode) → `/login` (adgangskode, derefter engangskode).
  Adresserne er på engelsk (`/week-plan`, `/goals`, `/character`, `/friends`, `/profile`), titlerne på siderne er på dansk.

Ikoner kommer fra [game-icons.net](https://game-icons.net) (CC BY 3.0). SVG-filerne lægges i
`frontend/src/assets/icons`, og hvilket ikon der bruges hvor, står i `frontend/src/utils/icons.ts`.
Alle ikoner kommer fra filerne - der bruges ingen emojis. Mangler en fil, vises en tom plads, og
browserens konsol skriver under udvikling, hvilke filer der mangler.

## Login og sikkerhed

Login sker i to trin med ASP.NET Core Identity og JWT:

1. **Registrering** - `POST /api/auth/register` opretter kontoen og sender en 6-cifret kode via e-mail eller SMS.
   Kontoen bekræftes med `POST /api/auth/confirm`. Man kan ikke logge ind før kontoen er bekræftet.
2. **Login trin 1** - `POST /api/auth/login` tjekker e-mail og adgangskode og sender en engangskode
   via brugerens valgte 2FA-metode. Svaret indeholder et kortlivet `twoFactorToken` (10 min).
3. **Login trin 2** - `POST /api/auth/login/2fa` med `twoFactorToken` og koden returnerer et `accessToken` (JWT, 60 min).
4. Alle andre endpoints kræver headeren `Authorization: Bearer <accessToken>`. I Swagger bruges knappen **Authorize**.

Beskyttelse:

- Adgangskoder hashes af Identity (PBKDF2). Krav: mindst 8 tegn med stort og lille bogstav og et tal.
- Efter 5 forkerte forsøg (adgangskode eller kode) låses kontoen i 5 minutter.
- `/api/auth/*` er begrænset til 10 kald pr. minut pr. IP-adresse (60 i Development).
- Hver service filtrerer på bruger-id'et fra tokenet, så brugere kun kan se og ændre egne data.
- Der er ingen rigtig SMS-udbyder. Under udvikling sendes SMS'er til Mailpit som mails med tagget SMS
  (`MailpitSmsSender`, slås til med `Sms:SendToMailpit`). Ellers skrives de i API'ets log (`LoggingSmsSender`).

## API-endpoints

Alle endpoints kan afprøves i Swagger UI eller med [LevelUp.Api.http](backend/LevelUp.Api/LevelUp.Api.http).

| Metode | Endpoint | Beskrivelse |
| --- | --- | --- |
| POST | `/api/auth/register` | Opret konto - sender bekræftelseskode |
| POST | `/api/auth/confirm` | Bekræft konto med kode |
| POST | `/api/auth/confirm/resend` | Send ny bekræftelseskode |
| POST | `/api/auth/login` | Login trin 1 - sender engangskode |
| POST | `/api/auth/login/2fa` | Login trin 2 - returnerer JWT |
| POST | `/api/auth/login/2fa/resend` | Send ny engangskode |
| GET | `/api/tasks?from=&to=` | Brugerens opgaver, evt. for én uge |
| GET | `/api/tasks/{id}` | Én opgave |
| POST | `/api/tasks` | Opret opgave - med `repeat` og `repeatUntil` oprettes en gentagende serie |
| PUT | `/api/tasks/{id}` | Rediger opgave |
| DELETE | `/api/tasks/{id}?following=` | Slet opgave - med `following=true` også senere opgaver i serien |
| POST | `/api/tasks/{id}/complete` | Gennemfør opgave - giver XP og points |
| GET | `/api/achievements` | Alle achievements med fremskridt (låser nye op, hvis de er nået) |
| GET | `/api/challenges` | Udfordringer og brugerens status |
| POST | `/api/challenges/{id}/start` | Start udfordring - lægger opgaverne i kalenderen |
| DELETE | `/api/challenges/{id}` | Opgiv udfordring - fjerner ikke-gennemførte opgaver |
| GET | `/api/shop/items` | Genstande i shoppen |
| POST | `/api/shop/items/{id}/purchase` | Køb genstand |
| GET | `/api/inventory` | Brugerens inventar |
| POST | `/api/inventory/{id}/equip` | Udstyr genstand |
| POST | `/api/inventory/{id}/unequip` | Tag genstand af |
| GET / PUT | `/api/profile` | Profil, level, XP og points / skift visningsnavn |
| GET | `/api/profile/transactions` | Historik over points |
| GET / PUT | `/api/profile/settings` | Påmindelser (kanal og minutter før), tidszone og 2FA-metode |
| POST | `/api/profile/phone` | Send SMS-kode til nyt telefonnummer |
| POST | `/api/profile/phone/confirm` | Bekræft og gem telefonnummer |
| POST | `/api/onboarding` | Gem valg fra onboarding og læg opgaverne i kalenderen |
| POST | `/api/onboarding/skip` | Spring onboarding over |
| GET | `/api/reminders` | De seneste påmindelser, der er sendt |
| POST | `/api/reminders/test` | Send en testpåmindelse med det samme |
| GET | `/api/friends` | Venner, modtagne og sendte venneanmodninger |
| POST | `/api/friends/requests` | Send venneanmodning til en e-mail |
| POST | `/api/friends/requests/{id}/accept` | Accepter en venneanmodning |
| DELETE | `/api/friends/requests/{id}` | Afvis en modtaget eller træk en sendt anmodning tilbage |
| DELETE | `/api/friends/{userId}` | Fjern en ven |
| GET | `/api/friends/tasks?from=&to=&userIds=` | Opgaver for de valgte venner i perioden (højst 42 dage) |

Fejl returneres som ProblemDetails: `400` ved valideringsfejl, `401` ved forkert login eller manglende token,
`403` hvis kontoen er låst eller ikke bekræftet, `404` hvis ressourcen ikke findes, `409` hvis en regel brydes
(f.eks. for få points), og `429` ved for mange kald. Login-fejl har et `code`-felt
(`accountNotConfirmed`, `lockedOut`, `invalidCode`, `twoFactorTokenExpired`), som frontenden kan reagere på.

## Onboarding

Nye brugere sendes til `/welcome`, indtil de har sat deres ugeplan op (`app_user.onboarding_completed_at`).
Guiden har fire trin: vælg områder (motion, læsning, hjem …) → hvornår man har tid → tilpas forslag til
opgaver eller tilføj egne → påmindelser og antal uger. Til sidst opretter `POST /api/onboarding` opgaverne som
gentagende serier på de valgte ugedage, gemmer tidsrummene i `weekly_availability` og påmindelserne i
`user_settings`. Forslagene ligger i `frontend/src/utils/onboarding.ts`. Guiden kan åbnes igen med knappen "Hjælp til ugeplanen" i ugeplanen.

## Påmindelser

Påmindelser sendes automatisk af en baggrundstjeneste (`Services/Reminders/ReminderBackgroundService.cs`),
der kører, så længe API'et kører, og tjekker hvert minut:

- En opgave får en påmindelse, når den ikke er gennemført, og tidspunktet "start − minutter før"
  (fra brugerens indstillinger) er nået, men opgaven ikke er startet endnu.
- Den sendes på e-mail og/eller SMS, alt efter hvad brugeren har slået til. E-mail kræver en bekræftet e-mail,
  SMS et bekræftet telefonnummer.
- Hver afsendelse gemmes i tabellen `reminder`, så den samme påmindelse ikke sendes to gange.
  Flyttes opgaven, sendes en ny.
- Teksten vælges tilfældigt blandt flere humoristiske beskeder (`ReminderMessages.cs`).

Under udvikling ses både e-mails og SMS'er i Mailpit (http://localhost:8025).
Tjenesten styres af sektionen `Reminders` i `appsettings.json` (`Enabled`, `IntervalSeconds`, `FrontendUrl`).
På profilsiden kan man se de seneste påmindelser og sende en testpåmindelse.

## Venner

På siden **Venner** (`/friends`) sender man en venneanmodning til en anden brugers e-mail. Når den er accepteret,
kan begge se hinandens ugeplaner. Har den anden allerede sendt en anmodning, bliver man venner med det samme.

I ugeplanen er der en liste over venner, hvor man sætter flueben ved dem, hvis opgaver skal vises oven i ens egne.
Hver ven får sin egen farve, og navnet står foran opgaven. Venners opgaver kan ikke flyttes eller åbnes, og gennemførte
opgaver er nedtonede. Valget huskes i browseren.

- Venskaber ligger i tabellen `friendship` (`requester_id`, `addressee_id`, `status` = `Pending`/`Accepted`).
- Venner ser kun titel, tidspunkt og status - ikke beskrivelsen.
- `GET /api/friends/tasks` returnerer kun opgaver fra brugere, der faktisk er venner. Andre id'er ignoreres.
- `POST /api/friends/requests` har samme kaldsbegrænsning som login, så man ikke kan gætte e-mails.

## Database og migrations

Tabellerne er defineret med Entity Framework Core i `backend/LevelUp.Api/Data/AppDbContext.cs` og
navngives i snake_case som i ERD'en (`app_user`, `total_xp` osv.). Migrations ligger i `Data/Migrations`.

`dotnet-ef` er installeret som lokalt værktøj. Hent det første gang med:

```bash
dotnet tool restore
```

Ny migration efter ændringer i modellerne:

```bash
dotnet ef migrations add <Navn> --project backend/LevelUp.Api --output-dir Data/Migrations
```

Anvend migrations manuelt (sker også automatisk ved opstart i Development):

```bash
dotnet ef database update --project backend/LevelUp.Api
```

Nulstil databasen helt (sletter alle data):

```bash
docker compose down -v
```
