# AutoCare – automobilių techninės priežiūros ir remonto istorijos valdymo sistema

## 1. Projekto uždavinys

Sukurti internetinę automobilių techninės priežiūros ir remonto istorijos valdymo sistemą, leidžiančią registruoti automobilius, kaupti informaciją apie atliktus techninės priežiūros ir remonto darbus bei peržiūrėti jų istoriją.

Sistema realizuota kaip REST API, leidžianti gauti, kurti, atnaujinti ir šalinti sistemos duomenis.

## 2. Taikomosios srities objektai

Pagrindiniai sistemos objektai:

- **Automobilis (`Car`)** – saugoma informacija apie automobilio gamintoją, modelį, pagaminimo metus, valstybinį numerį, VIN kodą ir ridą.
- **Techninės priežiūros / remonto įrašas (`MaintenanceRecord`)** – saugoma informacija apie atliktų darbų datą, automobilio ridą ir darbų aprašymą.
- **Atlikta paslauga (`Service`)** – saugoma informacija apie paslaugos pavadinimą, aprašymą ir kainą.

### Objektų ryšiai

`Car (1) → (N) MaintenanceRecord (1) → (N) Service`

Vienas automobilis gali turėti daug techninės priežiūros ar remonto įrašų. Kiekvienas įrašas gali turėti kelias atliktas paslaugas.

## 3. Naudojamos technologijos

- C#
- ASP.NET Core MVC ir REST API
- .NET 10
- Entity Framework Core
- PostgreSQL
- Npgsql – PostgreSQL duomenų bazės tvarkyklė
- Swagger / OpenAPI – API dokumentacija ir testavimas
- Postman – API užklausų ir automatinių testų vykdymas
- Git – projekto versijų kontrolė

## 4. REST API metodai

Visi API metodai pasiekiami per `/api` maršrutus. Duomenys perduodami JSON formatu.

| Nr. | HTTP metodas | Maršrutas | Paskirtis |
|---:|---|---|---|
| 1 | GET | `/api/cars` | Gauti automobilių sąrašą |
| 2 | GET | `/api/cars/{id}` | Gauti automobilį pagal ID |
| 3 | POST | `/api/cars` | Sukurti automobilį |
| 4 | PUT | `/api/cars/{id}` | Atnaujinti automobilio duomenis |
| 5 | DELETE | `/api/cars/{id}` | Ištrinti automobilį |
| 6 | GET | `/api/cars/{carId}/maintenance-records` | Gauti konkretaus automobilio priežiūros įrašus |
| 7 | GET | `/api/maintenance-records/{id}` | Gauti priežiūros įrašą pagal ID |
| 8 | POST | `/api/cars/{carId}/maintenance-records` | Sukurti automobilio priežiūros įrašą |
| 9 | PUT | `/api/maintenance-records/{id}` | Atnaujinti priežiūros įrašą |
| 10 | DELETE | `/api/maintenance-records/{id}` | Ištrinti priežiūros įrašą |
| 11 | GET | `/api/services` | Gauti paslaugų sąrašą |
| 12 | GET | `/api/services/{id}` | Gauti paslaugą pagal ID |
| 13 | POST | `/api/services` | Sukurti paslaugą |
| 14 | PUT | `/api/services/{id}` | Atnaujinti paslaugą |
| 15 | DELETE | `/api/services/{id}` | Ištrinti paslaugą |

## 5. HTTP atsakymų kodai

API naudoja HTTP būsenos kodus, atitinkančius atliekamos operacijos rezultatą:

- `200 OK` – užklausa įvykdyta sėkmingai, grąžinamas atsakymas su duomenimis.
- `201 Created` – sukurtas naujas išteklius.
- `204 No Content` – operacija įvykdyta sėkmingai, atsakymo turinys negrąžinamas.
- `400 Bad Request` – pateikti netinkami arba negaliojantys duomenys.
- `404 Not Found` – prašomas išteklius nerastas.

## 6. Duomenų bazė

Duomenys saugomi PostgreSQL duomenų bazėje. Entity Framework Core naudojamas duomenų bazės operacijoms ir objektų susiejimui su lentelėmis.

Duomenų bazėje saugomos trys pagrindinės esybės:

- `Cars`
- `MaintenanceRecords`
- `Services`

Ryšiai tarp esybių apibrėžti naudojant išorinius raktus. Ištrynus automobilį pašalinami su juo susieti priežiūros įrašai ir jų paslaugos.

Paleidimo metu duomenų bazė užpildoma pradiniais pavyzdiniais duomenimis, jeigu joje dar nėra automobilių.

## 7. Projekto paleidimas

### Reikalavimai

- Įdiegtas .NET 10 SDK.
- Įdiegtas ir veikiantis PostgreSQL serveris.
- Sukurta projekto naudojama PostgreSQL duomenų bazė.

### Paleidimo žingsniai

1. Atsisiųsti arba klonuoti projekto Git saugyklą.
2. `appsettings.json` faile sukonfigūruoti PostgreSQL prisijungimo eilutę, naudojant savo duomenų bazės serverio, duomenų bazės ir naudotojo duomenis.
3. Atidaryti sprendimą `AutoCare.slnx` Visual Studio aplinkoje arba projekto katalogą terminale.
4. Atkurti NuGet paketus:

   ```bash
   dotnet restore
   ```

5. Jei duomenų bazės schema dar nesukurta, pritaikyti Entity Framework Core migracijas:

   ```bash
   dotnet ef database update
   ```

6. Paleisti projektą:

   ```bash
   dotnet run
   ```

7. Atidaryti Swagger UI adresu:

   `https://localhost:7030/swagger`

   Jei programa paleidžiama kitu adresu, naudoti terminale nurodytą HTTPS adresą.

## 8. API testavimas

API galima testuoti naudojant Swagger UI arba Postman.

Projekte paruošta Postman kolekcija, apimanti visus 15 API metodų ir papildomus testus, skirtus patikrinti klaidų apdorojimą bei HTTP atsakymų kodus.

Paskutinio testavimo metu gauti rezultatai:

- 21 sėkmingas testas;
- 0 nesėkmingų testų;
- vykdymo trukmė – apie 4,1 sekundės.

Testavimo metu tikrinami sėkmingi duomenų gavimo, kūrimo, atnaujinimo ir ištrynimo atvejai, taip pat neegzistuojančių išteklių ir netinkamų duomenų apdorojimas.

## 9. API dokumentacija

OpenAPI specifikacija pateikiama per Swagger UI. Joje aprašyti API maršrutai, HTTP metodai, parametrų ir užklausų duomenų struktūros bei galimi atsakymų kodai.

## 10. Projekto struktūra

- `Controllers/` – REST API valdikliai.
- `Models/` – pagrindinės sistemos esybės.
- `Data/` – duomenų bazės kontekstas ir pradinių duomenų inicializavimas.
- `Migrations/` – Entity Framework Core migracijos.
- `Views/` – MVC rodiniai.
- `wwwroot/` – statiniai failai.
- `Program.cs` – paslaugų registravimas, programos konfigūracija ir paleidimas.
- `appsettings.json` – programos konfigūracija.

## 11. Versijų kontrolė

Projekto kodas ir dokumentacija saugomi Git versijų kontrolės sistemoje. Nuotolinės saugyklos adresas: **[įrašyti GitHub, GitLab arba Bitbucket saugyklos nuorodą]**.
