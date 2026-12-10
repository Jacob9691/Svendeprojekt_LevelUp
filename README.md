# LevelUp

Gamificeret planlægningsplatform - svendeprøveprojekt.

```
backend/             ASP.NET Core Web API (.NET 10) og tests - LevelUp.slnx
frontend/            React + TypeScript (Vite)
docker-compose.yml   SQL Server 2022 og Mailpit (test-mailserver)
```

## Opsætning

Krav: .NET 10 SDK, Node.js 22+ og Docker Desktop.

1. Kopiér `.env.example` til `.env` og vælg en stærk adgangskode til `MSSQL_SA_PASSWORD`.

2. Start SQL Server og Mailpit:

   ```bash
   docker compose up -d
   ```

3. Gem connection string og JWT-nøgle i user-secrets:

   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,14330;Database=LevelUp;User Id=sa;Password=<adgangskode-fra-.env>;TrustServerCertificate=True" --project backend/LevelUp.Api
   ```

   ```bash
   dotnet user-secrets set "Jwt:SigningKey" "<tilfældig tekst på mindst 32 tegn>" --project backend/LevelUp.Api
   ```

   Valgfrit: opret demo-brugeren `demo@levelup.local` og demo-vennen `mia@levelup.local` med denne adgangskode:

   ```bash
   dotnet user-secrets set "DemoUser:Password" "<adgangskode>" --project backend/LevelUp.Api
   ```

4. Start backenden. Databasen oprettes automatisk ved første opstart:

   ```bash
   dotnet run --project backend/LevelUp.Api --launch-profile http
   ```

5. Start frontenden:

   ```bash
   cd frontend
   npm install
   npm run dev
   ```

| Hvad | Adresse |
| --- | --- |
| Frontend | http://localhost:5173 |
| API | http://localhost:5105 |
| Swagger UI | http://localhost:5105/swagger |
| Mailpit (e-mails og SMS'er) | http://localhost:8025 |
| SQL Server | `localhost,14330` |

Kør testene:

```bash
dotnet test backend/LevelUp.slnx
```

## API-endpoints

Alle endpoints kræver headeren `Authorization: Bearer <token>`, undtagen `/api/auth` og `/api/health`.

| Område | Metode | Endpoint | Beskrivelse |
| --- | --- | --- | --- |
| Login | POST | `/api/auth/register` | Opretter en konto og sender en bekræftelseskode via e-mail eller SMS |
| Login | POST | `/api/auth/confirm` | Bekræfter kontoen med koden |
| Login | POST | `/api/auth/confirm/resend` | Sender en ny bekræftelseskode |
| Login | POST | `/api/auth/login` | Trin 1: tjekker e-mail og adgangskode og sender en engangskode |
| Login | POST | `/api/auth/login/2fa` | Trin 2: tjekker engangskoden, returnerer et access token (15 min) og sætter refresh tokenet i en HttpOnly-cookie (14 dage) |
| Login | POST | `/api/auth/login/2fa/resend` | Sender en ny engangskode |
| Login | POST | `/api/auth/refresh` | Giver et nyt access token ud fra refresh-cookien og udskifter cookien med en ny |
| Login | POST | `/api/auth/logout` | Gør refresh tokenet ugyldigt og sletter cookien |
| Opgaver | GET | `/api/tasks?from=&to=` | Henter brugerens opgaver i en periode |
| Opgaver | GET | `/api/tasks/{id}` | Henter én opgave |
| Opgaver | POST | `/api/tasks` | Opretter en opgave, eventuelt som en gentagende serie |
| Opgaver | PUT | `/api/tasks/{id}` | Redigerer en opgave |
| Opgaver | DELETE | `/api/tasks/{id}?following=` | Sletter en opgave og eventuelt de senere opgaver i serien |
| Opgaver | POST | `/api/tasks/{id}/complete` | Markerer opgaven som gennemført og giver XP og points |
| Shop | GET | `/api/shop/items` | Henter alle genstande i shoppen |
| Shop | POST | `/api/shop/items/{id}/purchase` | Køber en genstand, hvis brugeren har nok points |
| Inventar | GET | `/api/inventory` | Henter brugerens købte genstande |
| Inventar | POST | `/api/inventory/{id}/equip` | Udstyrer karakteren med genstanden |
| Inventar | POST | `/api/inventory/{id}/unequip` | Tager genstanden af karakteren |
| Achievements | GET | `/api/achievements` | Henter alle achievements og brugerens fremskridt |
| Udfordringer | GET | `/api/challenges` | Henter alle udfordringer og brugerens status |
| Udfordringer | POST | `/api/challenges/{id}/start` | Starter en udfordring og lægger dens opgaver i kalenderen |
| Udfordringer | DELETE | `/api/challenges/{id}` | Opgiver en udfordring og fjerner dens ikke-gennemførte opgaver |
| Profil | GET | `/api/profile` | Henter brugerens oplysninger, level, XP og points |
| Profil | PUT | `/api/profile` | Opdaterer brugerens oplysninger |
| Profil | GET | `/api/profile/transactions` | Henter historik over optjente og brugte points |
| Profil | GET | `/api/profile/settings` | Henter brugerens indstillinger |
| Profil | PUT | `/api/profile/settings` | Opdaterer påmindelser, tidszone og 2FA-metode |
| Profil | POST | `/api/profile/phone` | Sender en SMS-kode til et nyt telefonnummer |
| Profil | POST | `/api/profile/phone/confirm` | Bekræfter og gemmer det nye telefonnummer |
| Introduktionsguide | POST | `/api/onboarding` | Gemmer brugerens valg og lægger opgaverne i kalenderen som gentagende serier |
| Introduktionsguide | POST | `/api/onboarding/skip` | Springer guiden over |
| Påmindelser | GET | `/api/reminders` | Henter de seneste påmindelser, der er sendt til brugeren |
| Påmindelser | POST | `/api/reminders/test` | Sender en testpåmindelse med det samme |
| Venner | GET | `/api/friends` | Henter venner samt modtagne og sendte venneanmodninger |
| Venner | POST | `/api/friends/requests` | Sender en venneanmodning til en e-mail |
| Venner | POST | `/api/friends/requests/{id}/accept` | Accepterer en venneanmodning |
| Venner | DELETE | `/api/friends/requests/{id}` | Afviser en anmodning eller trækker en sendt tilbage |
| Venner | DELETE | `/api/friends/{friendUserId}` | Fjerner en ven |
| Venner | GET | `/api/friends/tasks?from=&to=&userIds=` | Henter de valgte venners opgaver i en periode (højst 42 dage), kun titel og tidspunkt |
| Øvrige | GET | `/api/health` | Tjekker, at API'et kører |
