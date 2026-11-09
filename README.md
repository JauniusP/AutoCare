# AutoCare

Automobilių techninės priežiūros ir remonto istorijos valdymo sistema. Projektas sukurtas naudojant ASP.NET Core Web API, Entity Framework Core ir PostgreSQL. Naudotojų autentifikacijai naudojamas ASP.NET Core Identity, o API užklausų autorizacijai – JWT Bearer žetonai.

## Technologijos

- .NET 10 / ASP.NET Core
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL (`Npgsql`)
- ASP.NET Core Identity
- JWT Bearer autentifikacija (HMAC SHA-256 / HS256)
- Swagger / OpenAPI

## Funkcionalumas

- Automobilių CRUD, filtravimas ir puslapiavimas.
- Automobilių techninės priežiūros ir remonto istorija.
- Atliktų paslaugų valdymas.
- Naudotojų registracija, prisijungimas ir atsijungimas.
- JWT Access Token ir Refresh Token išdavimas.
- Refresh Token rotacija ir atšaukimas.
- Autorizacija pagal naudotojo vaidmenį ir automobilio savininką.

## Naudotojų vaidmenys

| Vaidmuo | Teisės |
|---|---|
| `Admin` | Gali peržiūrėti ir valdyti visų naudotojų automobilius, techninės priežiūros įrašus ir paslaugas. |
| `Mechanic` | Gali peržiūrėti visus automobilius ir tvarkyti jų techninės priežiūros įrašus bei paslaugas. Negali kurti, redaguoti ar trinti automobilių per automobilių API. |
| `User` | Gali kurti, peržiūrėti, redaguoti ir trinti tik savo automobilius bei jų techninės priežiūros įrašus ir paslaugas. |

Automobilio savininkas nustatomas serverio pusėje pagal prisijungusio naudotojo ID (`UserId` iš JWT). Klientas negali pats pasirinkti savininko perduodamas `UserId` užklausoje.

## Autentifikacija ir žetonai

### JWT Access Token

Prisijungus arba užsiregistravus išduodamas JWT Access Token. Žetonas pasirašomas HS256 algoritmu. Jo galiojimo trukmė nustatoma `JwtSettings:AccessTokenMinutes` (numatytoji projekto reikšmė – 15 minučių).

Žetone pateikiami naudotojo identifikavimo ir autorizacijos teiginiai (claims):

- `sub` – naudotojo ID;
- `email` – el. pašto adresas;
- `name` – naudotojo vardas / el. paštas;
- `jti` – unikalaus žetono identifikatorius;
- `iat` – žetono išdavimo laikas;
- `role` – naudotojo vaidmuo (-enys);
- `security_stamp` – naudotojo saugumo žymos reikšmė, naudojama anuliuoti anksčiau išduotus Access Token.

Kiekvienos autentifikuotos užklausos metu JWT parašas, išdavėjas, gavėjas ir galiojimo laikas tikrinami JWT Bearer middleware. Papildomai palyginamas žetono `security_stamp` su dabartine Identity naudotojo saugumo žyma duomenų bazėje. Atsijungus saugumo žyma pakeičiama, todėl anksčiau išduoti to naudotojo Access Token nebepriimami.

### Refresh Token

Refresh Token yra kriptografiškai atsitiktinė reikšmė. Klientui grąžinamas pradinis tokenas, tačiau duomenų bazėje saugoma tik jo SHA-256 maiša (`TokenHash`). Numatytoji galiojimo trukmė – 7 dienos (`JwtSettings:RefreshTokenDays`).

Sėkmingo atnaujinimo metu senasis Refresh Token pažymimas kaip atšauktas, o klientui išduodamas naujas Refresh Token ir naujas Access Token. Pakartotinai panaudojus jau atšauktą Refresh Token, atšaukiami to naudotojo aktyvūs Refresh Token ir pakeičiama jo saugumo žyma.

Atsijungimo metu atšaukiami visi to naudotojo aktyvūs Refresh Token ir pakeičiama Identity `SecurityStamp` reikšmė. Dėl to nebegalioja ir anksčiau išduoti Access Token.

### Tokeno perdavimas

API klientas Access Token perduoda HTTP antraštėje:

```http
Authorization: Bearer <access-token>
```

Refresh Token perduodamas tik registracijos, prisijungimo, atnaujinimo ir atsijungimo užklausų JSON turinyje. Refresh Token nereikia siųsti kaip URL parametro.

## API endpointai

### Autentifikacija – `/api/auth`

| Metodas | Endpointas | Paskirtis | Prieiga |
|---|---|---|---|
| `POST` | `/api/auth/register` | Registruoja naudotoją ir išduoda tokenus | Viešas |
| `POST` | `/api/auth/login` | Patikrina prisijungimo duomenis ir išduoda tokenus | Viešas |
| `POST` | `/api/auth/refresh` | Atnaujina Access Token ir rotuoja Refresh Token | Viešas, būtinas galiojantis Refresh Token |
| `POST` | `/api/auth/logout` | Atšaukia visas naudotojo sesijas (Refresh ir Access Token) | Viešas, būtinas dar aktyvus Refresh Token |
| `GET` | `/api/auth/me` | Grąžina prisijungusio naudotojo informaciją ir vaidmenis | Reikalingas Access Token |

### Automobiliai – `/api/cars`

| Metodas | Endpointas | Paskirtis |
|---|---|---|
| `GET` | `/api/cars` | Automobilių sąrašas, filtravimas ir puslapiavimas |
| `GET` | `/api/cars/{id}` | Vieno automobilio duomenys |
| `GET` | `/api/cars/{id}/history` | Automobilio techninės priežiūros istorija |
| `POST` | `/api/cars` | Sukuria automobilį |
| `PUT` | `/api/cars/{id}` | Atnaujina automobilį |
| `DELETE` | `/api/cars/{id}` | Ištrina automobilį |

### Techninė priežiūra – `/api/cars/{carId}/maintenance-records` ir `/api/maintenance-records`

| Metodas | Endpointas | Paskirtis |
|---|---|---|
| `GET` | `/api/cars/{carId}/maintenance-records` | Konkretaus automobilio priežiūros įrašai, filtravimas ir puslapiavimas |
| `POST` | `/api/cars/{carId}/maintenance-records` | Sukuria priežiūros įrašą automobiliui |
| `GET` | `/api/maintenance-records/{id}` | Vieno priežiūros įrašo duomenys |
| `PUT` | `/api/maintenance-records/{id}` | Atnaujina priežiūros įrašą |
| `DELETE` | `/api/maintenance-records/{id}` | Ištrina priežiūros įrašą |
| `GET` | `/api/cars/{carId}/maintenance-records/{recordId}/services` | Grąžina konkretaus priežiūros įrašo paslaugas |

### Paslaugos – `/api/services`

| Metodas | Endpointas | Paskirtis |
|---|---|---|
| `GET` | `/api/services` | Paslaugų sąrašas, filtravimas ir puslapiavimas |
| `GET` | `/api/services/{id}` | Vienos paslaugos duomenys |
| `POST` | `/api/services` | Sukuria paslaugą priežiūros įrašui |
| `PUT` | `/api/services/{id}` | Atnaujina paslaugą |
| `DELETE` | `/api/services/{id}` | Ištrina paslaugą |

Visiems automobilių, techninės priežiūros ir paslaugų endpointams būtinas galiojantis Access Token. Prieiga prie susijusių įrašų papildomai tikrinama pagal automobilio savininką.

## Konfigūracija ir paleidimas

### Reikalavimai

- .NET 10 SDK
- PostgreSQL
- EF Core CLI (`dotnet-ef`)

### 1. Atkurti paketus

```bash
dotnet restore
```

### 2. Sukonfigūruoti duomenų bazę

Sukurk PostgreSQL duomenų bazę, pvz., `AutoCareDb`, ir nustatyk ryšio eilutę per User Secrets:

```powershell
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=AutoCareDb;Username=YOUR_DB_USER;Password=YOUR_DB_PASSWORD"
```

Pakeisk `YOUR_DB_USER` ir `YOUR_DB_PASSWORD` savo PostgreSQL duomenimis.

### 3. Sukonfigūruoti JWT pasirašymo raktą

Sugeneruok atsitiktinį 64 baitų raktą PowerShell terminale:

```powershell
$bytes = New-Object byte[] 64
[System.Security.Cryptography.RandomNumberGenerator]::Fill($bytes)
$jwtSecret = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "JwtSettings:Secret" $jwtSecret
```

Nustatyk pradinio administratoriaus prisijungimo duomenis:

```powershell
dotnet user-secrets set "AdminSeed:Email" "admin@example.local"
dotnet user-secrets set "AdminSeed:Password" "CHANGE_TO_A_STRONG_UNIQUE_PASSWORD"
```

Naudok savo stiprų unikalų slaptažodį. Šių reikšmių ir JWT pasirašymo rakto negalima įrašyti į Git saugyklą.

### 4. Patikrinti `appsettings.json`

Ne slapti JWT parametrai turi būti sukonfigūruoti:

```json
{
  "JwtSettings": {
    "Issuer": "AutoCare",
    "Audience": "AutoCareClient",
    "AccessTokenMinutes": 15,
    "RefreshTokenDays": 7
  }
}
```

Jeigu šie nustatymai jau yra `appsettings.json`, nekopijuok antro tokio paties JSON objekto – papildyk esamą konfigūraciją.

### 5. Sukurti / atnaujinti duomenų bazės schemą

```bash
dotnet ef database update
```

Projektas turi EF Core migracijas. Naujoje duomenų bazėje ši komanda pritaiko visas migracijas. Programos paleidimo metu inicializatorius sukuria vaidmenis ir pradinį administratorių, jeigu jų dar nėra.

### 6. Paleisti projektą

```bash
dotnet build
dotnet run
```

Swagger UI (pagal dabartinę kūrimo aplinkos konfigūraciją):

`https://localhost:7030/swagger`

## Testavimas per Swagger

1. Užregistruoti naudotoją per `POST /api/auth/register`.
2. Prisijungti per `POST /api/auth/login` ir išsisaugoti `accessToken` bei `refreshToken`.
3. Swagger lange pasirinkti **Authorize** ir įvesti Access Token.
4. Išbandyti `GET /api/auth/me`.
5. Išbandyti savo automobilio, techninės priežiūros įrašo ir paslaugos CRUD veiksmus.
6. Panaudoti `POST /api/auth/refresh`: senasis Refresh Token turi būti atšauktas, o grąžintas naujas.
7. Pakartotinai panaudojus seną Refresh Token, užklausa turi būti atmesta (`401`).
8. Išbandyti `POST /api/auth/logout`: po atsijungimo turi būti atšaukti aktyvūs Refresh Token ir nebepriimamas senas Access Token.
9. Pabandyti pasiekti kito naudotojo automobilį, priežiūros įrašą ar paslaugą pakeitus ID – prieiga neturi būti suteikta.

## Naudojami HTTP būsenų kodai

| Kodas | Reikšmė / pavyzdys |
|---|---|
| `200 OK` | Sėkmingas duomenų gavimas, prisijungimas arba tokeno atnaujinimas |
| `201 Created` | Sėkminga registracija arba naujo resurso sukūrimas |
| `204 No Content` | Sėkmingas atnaujinimas, ištrynimas arba atsijungimas |
| `400 Bad Request` | Netinkami užklausos duomenys |
| `401 Unauthorized` | Trūksta galiojančio Access Token arba Refresh Token netinkamas / nebegaliojantis |
| `403 Forbidden` | Naudotojas autentifikuotas, bet jo vaidmuo neleidžia atlikti veiksmo |
| `404 Not Found` | Resursas nerastas arba naudotojui neprieinamas |
| `409 Conflict` | Registruojamas jau egzistuojantis el. paštas (jeigu endpointas grąžina šį kodą) |

## Saugumo pastabos

- Slaptažodžius valdo ASP.NET Core Identity; duomenų bazėje saugomas slaptažodžio hash, o ne pradinis slaptažodis.
- EF Core LINQ užklausos parametrizuojamos; SQL tekstų su tiesiogiai įterpiamomis naudotojo reikšmėmis nenaudojama.
- Vaidmenys tikrinami serverio pusėje, o automobilio savininkas nustatomas pagal autentifikuoto naudotojo ID.
- Refresh Token duomenų bazėje saugomas tik SHA-256 maišos pavidalu.
- JWT pasirašymo raktas ir administratoriaus slaptažodis saugomi User Secrets kūrimo aplinkoje; produkcijoje naudotina saugi paslapčių saugykla / aplinkos kintamieji.
- Access Token perduodamas per HTTPS naudojant `Authorization: Bearer` antraštę.
- Atsijungimo metu pakeičiama naudotojo `SecurityStamp`; API tikrina šią reikšmę JWT validavimo metu, todėl anksčiau išduoti Access Token tampa negaliojantys.

## Ribojimai

- Dviejų faktorių autentifikacija (2FA) šiame variante neįgyvendinta.
- Klientas privalo saugiai laikyti Refresh Token ir siųsti jį tik per HTTPS.
- `SecurityStamp` tikrinimas kiekvienai autentifikuotai užklausai reikalauja papildomo Identity naudotojo patikrinimo duomenų bazėje; tai kompromisas, pasirinktas tam, kad atsijungimas galėtų iš karto anuliuoti JWT.
