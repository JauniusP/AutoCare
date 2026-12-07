# AutoCare

**AutoCare** – automobilių techninės priežiūros ir remonto istorijos valdymo sistema. Ji skirta registruoti transporto priemones, sekti jų techninės priežiūros istoriją, valdyti atliktas paslaugas ir stebėti patirtas išlaidas.

Projektas sukurtas naudojant ASP.NET Core MVC, ASP.NET Core Web API, Entity Framework Core ir PostgreSQL. Vartotojų autentifikacijai naudojamas ASP.NET Core Identity ir JWT Bearer žetonai. Vartotojo sąsaja kuriama naudojant Razor Views, JavaScript, CSS ir Bootstrap.

## Turinys

- [Technologijos](#technologijos)
- [Pagrindinės funkcijos](#pagrindinės-funkcijos)
- [Naudotojų vaidmenys](#naudotojų-vaidmenys)
- [Projekto struktūra](#projekto-struktūra)
- [Vartotojo sąsaja](#vartotojo-sąsaja)
  - [Wireframe eskizai ir realizuoti langai](#wireframe-eskizai-ir-realizuoti-langai)
- [Duomenų bazės modelis](#duomenų-bazės-modelis)
- [Autentifikacija ir autorizacija](#autentifikacija-ir-autorizacija)
- [REST API](#rest-api)
- [Konfigūracija ir paleidimas](#konfigūracija-ir-paleidimas)
- [Publikavimas](#publikavimas)
- [Testavimas](#testavimas)
- [HTTP būsenų kodai](#http-būsenų-kodai)
- [Saugumo aspektai](#saugumo-aspektai)
- [Tolimesni darbai](#tolimesni-darbai)
- [Projekto išvados](#projekto-išvados)

## Technologijos

### Backend
- .NET 10
- ASP.NET Core MVC
- ASP.NET Core Web API
- C#
- Entity Framework Core
- PostgreSQL
- Npgsql
- ASP.NET Core Identity
- JWT Bearer autentifikacija (HS256)
- Swagger / OpenAPI

### Frontend
- Razor Views
- HTML5
- CSS3
- JavaScript
- Bootstrap 5
- Google Fonts
- SVG vektorinė grafika
- Fetch API

## Pagrindinės funkcijos

### Naudotojų autentifikacija
- Naudotojų registracija.
- Prisijungimas ir atsijungimas.
- JWT Access Token ir Refresh Token išdavimas.
- Automatinis Access Token atnaujinimas naudojant Refresh Token.
- Refresh Token rotacija.
- Autorizacija pagal naudotojo vaidmenį.

### Automobilių valdymas
- Automobilių sąrašo peržiūra.
- Naujo automobilio registravimas.
- Automobilio informacijos redagavimas.
- Automobilio ištrynimas.
- Paieška pagal gamintoją, modelį ir valstybinį numerį.
- Automobilio detalaus informacijos puslapio peržiūra.

### Techninės priežiūros istorija
- Priežiūros ir remonto įrašų peržiūra.
- Naujų įrašų kūrimas.
- Įrašų redagavimas ir ištrynimas.
- Įrašų filtravimas pagal automobilį.
- Atliktų darbų, datos ir automobilio ridos saugojimas.

### Paslaugų valdymas
- Atliktų paslaugų sąrašas.
- Paslaugų kūrimas, redagavimas ir ištrynimas.
- Paslaugų susiejimas su techninės priežiūros įrašais.
- Paslaugų kainų saugojimas ir atvaizdavimas.
- Paieška ir filtravimas pagal priežiūros įrašą.

### Dashboard
- Automobilių skaičiaus atvaizdavimas.
- Techninės priežiūros įrašų skaičiaus atvaizdavimas.
- Paslaugų skaičiaus atvaizdavimas.
- Bendrų priežiūros išlaidų apskaičiavimas.
- Naudotojo automobilių sąrašo rodymas.
- Naujausių priežiūros įrašų atvaizdavimas.

## Naudotojų vaidmenys

| Vaidmuo | Teisės |
|---|---|
| `Admin` | Gali peržiūrėti ir valdyti visų naudotojų automobilius, techninės priežiūros įrašus ir paslaugas. |
| `Mechanic` | Gali peržiūrėti visus automobilius ir valdyti techninės priežiūros įrašus bei paslaugas. Negali kurti, redaguoti ar trinti automobilių per automobilių API. |
| `User` | Gali kurti, peržiūrėti, redaguoti ir trinti savo automobilius bei valdyti tik su savo automobiliais susijusius priežiūros įrašus ir paslaugas. |

Naujai užregistruotiems naudotojams automatiškai priskiriamas `User` vaidmuo.

Automobilio savininkas nustatomas serverio pusėje pagal prisijungusio naudotojo ID (`UserId` iš JWT). Klientas negali pats pasirinkti automobilio savininko perduodamas `UserId` užklausoje.

## Projekto struktūra

Pagrindinė projekto aplankų struktūra:

```text
AutoCare/
│
├── Controllers/
│   ├── AuthController.cs
│   ├── CarsController.cs
│   ├── MaintenanceRecordsController.cs
│   ├── ServicesController.cs
│   ├── HomeController.cs
│   ├── AuthPageController.cs
│   ├── CarsPageController.cs
│   ├── MaintenancePageController.cs
│   └── ServicesPageController.cs
│
├── Data/
│   ├── AutoCareDbContext.cs
│   └── DbInitializer.cs
│
├── DTOs/
│   ├── LoginRequestDto.cs
│   ├── RegisterRequestDto.cs
│   ├── RefreshTokenRequestDto.cs
│   ├── AuthTokenResponseDto.cs
│   ├── CarWriteDto.cs
│   ├── CarResponseDto.cs
│   ├── MaintenanceRecordCreateDto.cs
│   ├── MaintenanceRecordUpdateDto.cs
│   ├── MaintenanceRecordResponseDto.cs
│   ├── ServiceWriteDto.cs
│   └── ServiceResponseDto.cs
│
├── Models/
│   ├── ApplicationUser.cs
│   ├── Car.cs
│   ├── MaintenanceRecord.cs
│   ├── Service.cs
│   └── RefreshToken.cs
│
├── Services/
│   └── TokenService.cs
│
├── Views/
│   ├── Home/
│   │   └── Index.cshtml
│   ├── AuthPage/
│   │   ├── Login.cshtml
│   │   └── Register.cshtml
│   ├── CarsPage/
│   │   ├── Index.cshtml
│   │   └── Details.cshtml
│   ├── MaintenancePage/
│   │   └── Index.cshtml
│   ├── ServicesPage/
│   │   └── Index.cshtml
│   └── Shared/
│       └── _Layout.cshtml
│
├── wwwroot/
│   ├── css/
│   │   ├── site.css
│   │   ├── layout.css
│   │   └── pages/
│   │       ├── login.css
│   │       ├── register.css
│   │       ├── dashboard.css
│   │       ├── cars.css
│   │       ├── car-details.css
│   │       ├── maintenance.css
│   │       └── services.css
│   │
│   ├── js/
│   │   ├── site.js
│   │   ├── auth-ui.js
│   │   ├── login.js
│   │   ├── register.js
│   │   ├── dashboard.js
│   │   ├── cars.js
│   │   ├── car-details.js
│   │   ├── maintenance.js
│   │   └── services.js
│   │
│   └── lib/
│
├── Migrations/
│
├── docs/
│   ├── deployment-diagram.png
│   ├── deployment-diagram.svg
│   ├── autocare-deployment.puml
│   ├── deployment-diagram.dot
│   ├── screenshots/              # Tikros veikiančios sistemos ekrano nuotraukos
│   └── wireframes/               # Sąsajos išdėstymo eskizai
│
├── Dockerfile
├── .dockerignore
├── api-spec.yaml
├── appsettings.json  (vietinė konfigūracija; failas nekeliamas į Git)
├── Program.cs
└── README.md
```

*Pastaba: pateikta pagrindinių projekto failų struktūra. Faktinė struktūra gali turėti papildomų failų ir aplankų.*

## Vartotojo sąsaja

Frontend realizuotas naudojant ASP.NET Core MVC ir Razor Views. JavaScript `Fetch API` siunčia užklausas į REST API, o duomenys į vartotojo sąsają atvaizduojami JSON atsakymais.

### Pagrindiniai puslapiai

| Puslapis | URL | Paskirtis |
|---|---|---|
| Pagrindinis puslapis / Dashboard | `/` | Statistika, automobiliai ir naujausia priežiūros istorija |
| Prisijungimas | `/login` | Naudotojo autentifikacija |
| Registracija | `/register` | Naujos paskyros sukūrimas |
| Automobiliai | `/cars` | Automobilių sąrašas ir CRUD |
| Automobilio informacija | `/cars/{id}` | Automobilio duomenys ir priežiūros istorija |
| Priežiūros istorija | `/maintenance` | Techninės priežiūros įrašų CRUD |
| Paslaugos | `/services` | Atliktų paslaugų CRUD |

### Wireframe eskizai ir realizuoti langai

Toliau pateikti pagrindinių AutoCare langų supaprastinti wireframe eskizai ir juos atitinkantys veikiančios sistemos vaizdai. Wireframe eskizai parodo pagrindinių sąsajos elementų išdėstymą, o ekrano nuotraukose pateikiama jų realizacija.

#### Prisijungimo langas

<table>
  <tr><th>Wireframe eskizas</th><th>Realizuota sąsaja</th></tr>
  <tr>
    <td><img src="docs/wireframes/01-login-wireframe.png" alt="Prisijungimo lango wireframe" width="100%"></td>
    <td><img src="docs/screenshots/01-login.webp" alt="AutoCare prisijungimo langas" width="100%"></td>
  </tr>
</table>

#### Registracijos langas

<table>
  <tr><th>Wireframe eskizas</th><th>Realizuota sąsaja</th></tr>
  <tr>
    <td><img src="docs/wireframes/02-register-wireframe.png" alt="Registracijos lango wireframe" width="100%"></td>
    <td><img src="docs/screenshots/02-register.webp" alt="AutoCare registracijos langas" width="100%"></td>
  </tr>
</table>

#### Pagrindinis valdymo skydelis (Dashboard)

<table>
  <tr><th>Wireframe eskizas</th><th>Realizuota sąsaja</th></tr>
  <tr>
    <td><img src="docs/wireframes/03-dashboard-wireframe.png" alt="Dashboard wireframe" width="100%"></td>
    <td><img src="docs/screenshots/03-dashboard.webp" alt="AutoCare pagrindinis valdymo skydelis" width="100%"></td>
  </tr>
</table>

#### Automobilių sąrašo langas

<table>
  <tr><th>Wireframe eskizas</th><th>Realizuota sąsaja</th></tr>
  <tr>
    <td><img src="docs/wireframes/04-cars-wireframe.png" alt="Automobilių sąrašo wireframe" width="100%"></td>
    <td><img src="docs/screenshots/04-cars.webp" alt="AutoCare automobilių sąrašas" width="100%"></td>
  </tr>
</table>

#### Techninės priežiūros istorijos langas

<table>
  <tr><th>Wireframe eskizas</th><th>Realizuota sąsaja</th></tr>
  <tr>
    <td><img src="docs/wireframes/05-maintenance-wireframe.png" alt="Techninės priežiūros istorijos wireframe" width="100%"></td>
    <td><img src="docs/screenshots/05-maintenance.webp" alt="AutoCare techninės priežiūros istorija" width="100%"></td>
  </tr>
</table>

#### Paslaugų langas

<table>
  <tr><th>Wireframe eskizas</th><th>Realizuota sąsaja</th></tr>
  <tr>
    <td><img src="docs/wireframes/06-services-wireframe.png" alt="Paslaugų lango wireframe" width="100%"></td>
    <td><img src="docs/screenshots/06-services.webp" alt="AutoCare paslaugų langas" width="100%"></td>
  </tr>
</table>

### Dizainas ir prisitaikymas prie ekranų

- Vieninga tamsiai mėlynos ir oranžinės spalvų paletė.
- Atskiri CSS failai bendram išdėstymui ir kiekvienam puslapiui.
- Individualus Google Fonts šriftų naudojimas.
- SVG vektorinės ikonos.
- Responsive navigacija su hamburger meniu.
- Prisitaikantis išdėstymas naudojant CSS Grid ir Flexbox.
- CSS perėjimai ir animacijos.
- Modaliniai langai duomenų kūrimui, redagavimui ir ištrynimo patvirtinimui.
- Formų validacija ir pranešimai apie sėkmingus bei nesėkmingus veiksmus.

### CSS organizavimas

Bendrieji stiliai saugomi `site.css` ir `layout.css`, o kiekvieno puslapio individualūs stiliai – atskirame `wwwroot/css/pages/` faile.

### JavaScript organizavimas

Kiekvieno puslapio funkcionalumas atskirtas į individualius JavaScript failus. Bendras autentifikacijos būsenos ir navigacijos valdymas realizuotas `auth-ui.js`.

## Duomenų bazės modelis

Duomenys saugomi PostgreSQL duomenų bazėje. Duomenų bazės prieigai naudojamas Entity Framework Core.

Pagrindiniai sistemos objektai:

| Objektas | Paskirtis |
|---|---|
| `ApplicationUser` | Naudotojo informacija ir ASP.NET Core Identity autentifikacija |
| `Car` | Automobilio duomenys ir savininko identifikatorius |
| `MaintenanceRecord` | Automobilio techninės priežiūros ir remonto įrašai |
| `Service` | Priežiūros įraše užregistruota atlikta paslauga ir jos kaina |
| `RefreshToken` | Naudotojo Refresh Token maiša ir jos galiojimo bei atšaukimo informacija |

### Pagrindiniai ryšiai

- Vienas naudotojas gali turėti daug automobilių.
- Vienas automobilis gali turėti daug techninės priežiūros įrašų.
- Vienas techninės priežiūros įrašas gali turėti daug atliktų paslaugų.
- Vienas naudotojas gali turėti daug Refresh Token įrašų.

## Autentifikacija ir autorizacija

Naudotojų autentifikacijai naudojamas ASP.NET Core Identity. API užklausų autorizacija realizuota su JWT Bearer autentifikacija.

### JWT Access Token

Prisijungus arba užsiregistravus išduodamas JWT Access Token.

- Pasirašymo algoritmas: HS256.
- Numatytasis galiojimo laikas: 15 minučių.
- Išdavėjas (`Issuer`): `AutoCare`.
- Gavėjas (`Audience`): `AutoCareClient`.

JWT pateikiami naudotojo identifikavimo ir autorizacijos teiginiai (`claims`), įskaitant naudotojo ID, el. paštą ir vaidmenis.

### Refresh Token

- Refresh Token generuojamas kriptografiškai atsitiktiniu būdu.
- Duomenų bazėje saugoma tik SHA-256 maiša (`TokenHash`).
- Numatytasis galiojimo laikas – 7 dienos.
- Sėkmingo atnaujinimo metu senasis tokenas atšaukiamas ir išduodamas naujas.
- Pakartotinai panaudojus jau atšauktą tokeną, atšaukiami to naudotojo aktyvūs Refresh Token.

### Atsijungimas

Atsijungimo metu:

1. Pagal Access Token nustatomas naudotojas.
2. Atšaukiami jo aktyvūs Refresh Token.
3. Atnaujinama ASP.NET Core Identity `SecurityStamp` reikšmė.
4. Kliento pusėje išvalomi išsaugoti tokenai.

Norint užtikrinti, kad anksčiau išduotas Access Token būtų nedelsiant atmestas, JWT Bearer validavimo metu turi būti tikrinama jo `security_stamp` reikšmė pagal dabartinę naudotojo saugumo žymą.

### Tokenų saugojimas frontend pusėje

Šiuo metu Access Token ir Refresh Token saugomi naršyklės `sessionStorage`. API užklausose Access Token perduodamas per HTTP antraštę:

```http
Authorization: Bearer <access-token>
```

Refresh Token perduodamas tik `/api/auth/refresh` užklausos JSON turinyje.

## REST API

API endpointai grąžina JSON duomenis. Išsami API specifikacija pateikta atskirame [OpenAPI faile](api-spec.yaml). Kūrimo aplinkoje API galima peržiūrėti ir testuoti per Swagger UI (`/swagger`).

`api-spec.yaml` aprašo visus 22 API metodus. Kiekvienam metodui nurodyti galimi atsako kodai ir panaudojimo pavyzdžiai: užklausos parametrai arba JSON turinys bei atsakymo struktūra. `204 No Content` atveju atsakymo turinys sąmoningai nepateikiamas, nes toks atsako kodas grąžina tuščią turinį.

### Autentifikacija – `/api/auth`

| Metodas | Endpointas | Paskirtis | Prieiga | Atsako kodai |
|---|---|---|---|---|
| `POST` | `/api/auth/register` | Registruoja naudotoją ir išduoda tokenus | Viešas | `201`, `400`, `409`, `500` |
| `POST` | `/api/auth/login` | Patikrina prisijungimo duomenis ir išduoda tokenus | Viešas | `200`, `400`, `401` |
| `POST` | `/api/auth/refresh` | Atnaujina tokenus ir rotuoja Refresh Token | Viešas, būtinas galiojantis Refresh Token | `200`, `400`, `401` |
| `POST` | `/api/auth/logout` | Atšaukia naudotojo aktyvias sesijas | Reikalingas Access Token | `204`, `401` |
| `GET` | `/api/auth/me` | Grąžina prisijungusio naudotojo informaciją ir vaidmenis | Reikalingas Access Token | `200`, `401` |

### Automobiliai – `/api/cars`

| Metodas | Endpointas | Paskirtis | Atsako kodai |
|---|---|---|---|
| `GET` | `/api/cars` | Automobilių sąrašas, filtravimas ir puslapiavimas | `200`, `400`, `401` |
| `GET` | `/api/cars/{id}` | Vieno automobilio duomenys | `200`, `404`, `401` |
| `GET` | `/api/cars/{id}/history` | Automobilio techninės priežiūros istorija | `200`, `404`, `401` |
| `POST` | `/api/cars` | Sukuria automobilį | `201`, `400`, `401`, `403` |
| `PUT` | `/api/cars/{id}` | Atnaujina automobilio duomenis | `204`, `400`, `404`, `401`, `403` |
| `DELETE` | `/api/cars/{id}` | Ištrina automobilį | `204`, `404`, `401`, `403` |

### Techninė priežiūra

Endpointai: `/api/cars/{carId}/maintenance-records` ir `/api/maintenance-records`.

| Metodas | Endpointas | Paskirtis | Atsako kodai |
|---|---|---|---|
| `GET` | `/api/cars/{carId}/maintenance-records` | Konkretaus automobilio priežiūros įrašai, filtravimas ir puslapiavimas | `200`, `400`, `404`, `401` |
| `POST` | `/api/cars/{carId}/maintenance-records` | Sukuria priežiūros įrašą automobiliui | `201`, `400`, `404`, `401` |
| `GET` | `/api/maintenance-records/{id}` | Vieno priežiūros įrašo duomenys | `200`, `404`, `401` |
| `PUT` | `/api/maintenance-records/{id}` | Atnaujina priežiūros įrašą | `204`, `400`, `404`, `401` |
| `DELETE` | `/api/maintenance-records/{id}` | Ištrina priežiūros įrašą | `204`, `404`, `401` |
| `GET` | `/api/cars/{carId}/maintenance-records/{recordId}/services` | Grąžina konkretaus priežiūros įrašo paslaugas | `200`, `404`, `401` |

### Paslaugos – `/api/services`

| Metodas | Endpointas | Paskirtis | Atsako kodai |
|---|---|---|---|
| `GET` | `/api/services` | Paslaugų sąrašas, filtravimas ir puslapiavimas | `200`, `400`, `401` |
| `GET` | `/api/services/{id}` | Vienos paslaugos duomenys | `200`, `404`, `401` |
| `POST` | `/api/services` | Sukuria paslaugą priežiūros įrašui | `201`, `400`, `404`, `401` |
| `PUT` | `/api/services/{id}` | Atnaujina paslaugą | `204`, `400`, `404`, `401` |
| `DELETE` | `/api/services/{id}` | Ištrina paslaugą | `204`, `404`, `401` |

Visiems automobilių, techninės priežiūros ir paslaugų API endpointams būtinas galiojantis Access Token. Prieiga prie susijusių duomenų papildomai tikrinama pagal naudotojo vaidmenį ir automobilio savininką.

## Konfigūracija ir paleidimas

### Reikalavimai

- .NET 10 SDK
- PostgreSQL
- EF Core CLI (`dotnet-ef`)
- Visual Studio arba kita .NET kūrimo aplinka

### 1. Projekto paketų atkūrimas

```bash
dotnet restore
```

### 2. Duomenų bazės konfigūracija

Sukurk PostgreSQL duomenų bazę, pavyzdžiui, `AutoCareDb`.

Nustatyk ryšio eilutę naudodamas User Secrets:

```powershell
dotnet user-secrets init

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=AutoCareDb;Username=YOUR_DB_USER;Password=YOUR_DB_PASSWORD"
```

Pakeisk `YOUR_DB_USER` ir `YOUR_DB_PASSWORD` savo PostgreSQL prisijungimo duomenimis.

### 3. JWT pasirašymo rakto konfigūracija

Sugeneruok atsitiktinį 64 baitų pasirašymo raktą PowerShell terminale:

```powershell
$bytes = New-Object byte[] 64
[System.Security.Cryptography.RandomNumberGenerator]::Fill($bytes)
$jwtSecret = [Convert]::ToBase64String($bytes)

dotnet user-secrets set "JwtSettings:Secret" $jwtSecret
```

### 4. Administratoriaus paskyros konfigūracija

Pradiniam administratoriui nustatyti naudok User Secrets:

```powershell
dotnet user-secrets set "AdminSeed:Email" "admin@example.local"

dotnet user-secrets set "AdminSeed:Password" "CHANGE_TO_A_STRONG_UNIQUE_PASSWORD"
```

Naudok stiprų ir unikalų slaptažodį.

### 5. `appsettings.json` konfigūracija

Ne slapti JWT nustatymai:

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

Jeigu šie nustatymai jau yra `appsettings.json`, nekopijuok antro identiško objekto – papildyk esamą konfigūraciją.

### 6. Duomenų bazės migracijos

```bash
dotnet ef database update
```

Ši komanda pritaiko projekte esančias Entity Framework Core migracijas.

Paleidimo metu duomenų bazės inicializatorius sukuria reikalingus vaidmenis ir pradinį administratorių, jeigu jų dar nėra.

### 7. Projekto paleidimas

```bash
dotnet build
dotnet run
```

Projektas bus paleistas adresu, nurodytu paleidimo konfigūracijoje.

Swagger UI kūrimo aplinkoje:

`https://localhost:7030/swagger`

Vartotojo sąsaja:

`https://localhost:7030/`

## Publikavimas

Projektas publikuotas **Render** platformoje. ASP.NET Core MVC vartotojo sąsaja ir ASP.NET Core Web API yra vienoje ASP.NET Core programoje, todėl abi dalys talpinamos tame pačiame Render Web Service.

### Diegimo architektūra

![AutoCare sistemos diegimo UML diagrama](docs/deployment-diagram.png)

_Pav. 1. AutoCare sistemos diegimo (UML Deployment) diagrama._

- **Naudotojo įrenginys** – interneto naršyklėje atidaroma AutoCare sistema. Naršyklė HTTPS protokolu pasiekia MVC puslapius ir REST API.
- **Render Web Service** – atskirame Docker konteineryje veikianti viena ASP.NET Core 10 programa (`AutoCare.dll`). Joje kartu realizuoti MVC + Razor Views ir REST API valdikliai, taip pat autentifikacija ir autorizacija naudojant ASP.NET Core Identity bei JWT.
- **Render PostgreSQL** – atskira valdoma PostgreSQL duomenų bazė. ASP.NET Core programa ją pasiekia per Entity Framework Core ir Npgsql. Duomenų bazėje saugomi naudotojai, vaidmenys, automobiliai, techninės priežiūros įrašai, paslaugos ir Refresh Token duomenys.
- **GitHub repozitorija** – saugomas programos išeities kodas, `Dockerfile` ir `api-spec.yaml`. Render naudoja repozitoriją programos atvaizdui sukurti ir diegti.

Redaguojamas diagramos šaltinis pateiktas failuose `docs/autocare-deployment.puml` (PlantUML) ir `docs/deployment-diagram.dot` (Graphviz).

### Produkcinės aplinkos konfigūracija

Prisijungimo prie duomenų bazės eilutė, JWT pasirašymo raktas ir pradinio administratoriaus prisijungimo duomenys nustatomi Render Web Service aplinkos kintamuosiuose. Slapti duomenys nėra saugomi Git saugykloje. Programa paleidimo metu pritaiko trūkstamas Entity Framework Core migracijas (`Database.MigrateAsync()`) ir vykdo duomenų inicializatorių.

**Viešas svetainės adresas:** [https://autocare-4zy5.onrender.com](https://autocare-4zy5.onrender.com).

**Svarbu:** MVC vartotojo sąsaja ir REST API nėra atskiri diegimo vienetai – abi dalys pasiekiamos per tą patį viešą Render adresą.

## Testavimas

API endpointus galima testuoti per Swagger arba Postman.

Rekomenduojama testavimo seka:

1. Užregistruoti naują naudotoją per `POST /api/auth/register`.
2. Prisijungti per `POST /api/auth/login`.
3. Išsaugoti gautus Access Token ir Refresh Token.
4. Išbandyti `GET /api/auth/me`.
5. Sukurti, peržiūrėti, redaguoti ir ištrinti automobilį.
6. Sukurti, peržiūrėti, redaguoti ir ištrinti techninės priežiūros įrašą.
7. Sukurti, peržiūrėti, redaguoti ir ištrinti paslaugą.
8. Išbandyti Refresh Token atnaujinimą ir rotaciją.
9. Išbandyti atsijungimą ir bandymą naudoti senus tokenus.
10. Patikrinti, ar vienas naudotojas negali pasiekti kito naudotojo automobilių ir susijusių įrašų.

Taip pat reikia išbandyti pagrindines frontend funkcijas:

- Prisijungimo ir registracijos formas.
- Automobilių paiešką ir CRUD.
- Priežiūros istorijos filtravimą ir CRUD.
- Paslaugų paiešką ir CRUD.
- Automobilio detalios informacijos puslapį.
- Dashboard statistikos rodiklius.
- Atsijungimo funkciją.
- Mobiliojo ir kompiuterio ekrano išdėstymą.

## HTTP būsenų kodai

| Kodas | Reikšmė / pavyzdys |
|---|---|
| `200 OK` | Sėkmingas duomenų gavimas, prisijungimas arba tokeno atnaujinimas |
| `201 Created` | Sėkminga registracija arba naujo resurso sukūrimas |
| `204 No Content` | Sėkmingas atnaujinimas, ištrynimas arba atsijungimas |
| `400 Bad Request` | Netinkami užklausos duomenys |
| `401 Unauthorized` | Trūksta galiojančio Access Token arba Refresh Token netinkamas / nebegaliojantis |
| `403 Forbidden` | Autentifikuotas naudotojas neturi teisės atlikti veiksmo |
| `404 Not Found` | Resursas nerastas arba naudotojui neprieinamas |
| `409 Conflict` | Registruojamas jau egzistuojantis el. pašto adresas |

## Saugumo aspektai

- Slaptažodžius valdo ASP.NET Core Identity.
- Duomenų bazėje saugomas slaptažodžio hash, o ne pradinis slaptažodis.
- JWT pasirašymo raktas ir administratoriaus slaptažodis saugomi User Secrets kūrimo aplinkoje.
- Produkcinėje aplinkoje paslaptims turi būti naudojama saugi konfigūracijos arba paslapčių saugykla.
- Refresh Token duomenų bazėje saugomas tik SHA-256 maišos pavidalu.
- Automobilio savininkas nustatomas serverio pusėje.
- Prieiga prie resursų papildomai tikrinama pagal naudotojo vaidmenį ir nuosavybę.
- API užklausos naudoja HTTPS ir `Authorization: Bearer` antraštę.
- Kliento pusėje tokenai šiuo metu saugomi `sessionStorage`. Produkcinėje aplinkoje rekomenduojama įvertinti saugesnį tokenų saugojimo sprendimą, pavyzdžiui, HttpOnly, Secure ir SameSite slapukus.

## Projekto išvados

Įgyvendinus AutoCare projektą sukurta automobilių techninės priežiūros ir remonto istorijos valdymo sistema, leidžianti vienoje vietoje registruoti transporto priemones, kaupti jų priežiūros įrašus, fiksuoti atliktas paslaugas ir stebėti išlaidas.

Projektą sudaro ASP.NET Core MVC vartotojo sąsaja ir REST API, veikiantys vienoje ASP.NET Core programoje. Duomenys saugomi PostgreSQL duomenų bazėje, o prieigai prie funkcijų naudojami ASP.NET Core Identity, JWT Access Token ir Refresh Token mechanizmai. Naudotojų vaidmenys ir duomenų nuosavybės tikrinimas leidžia atskirti administratoriaus, mechaniko ir paprasto naudotojo teises.

Sukurta vartotojo sąsaja leidžia atlikti pagrindines automobilių, techninės priežiūros įrašų ir paslaugų valdymo operacijas. Sąsajos langų wireframe eskizai ir atitinkamos realizacijos ekrano nuotraukos pateiktos šiame README, o API metodai, jų atsako kodai ir užklausų bei atsakymų pavyzdžiai aprašyti atskirame `api-spec.yaml` faile.

Sistema publikuota Render platformoje: MVC vartotojo sąsaja ir REST API pasiekiami per tą pačią internetinę programą, o PostgreSQL naudojama kaip atskira duomenų bazės paslauga. Atlikti pagrindinių funkcijų ir vaidmenimis grindžiamos prieigos patikrinimai leidžia įvertinti, kad numatyti pagrindiniai scenarijai veikia.

Projekto metu įgyvendinti pagrindiniai funkciniai reikalavimai, tačiau sistemą galima toliau tobulinti: pridėti el. pašto patvirtinimą, slaptažodžio atkūrimą, dviejų faktorių autentifikaciją, išplėsti automatizuotus testus ir įvertinti saugesnį tokenų saugojimą naršyklėje.

