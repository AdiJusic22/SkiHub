# SkiHub

SkiHub je aplikacija za prodaju i iznajmljivanje ski-opreme te rezervaciju ski-karata. Trenutno su implementirani JWT registracija i prijava, administrativni katalog proizvoda, fotografije i varijante sa zalihom, osnovni tok narudžbe te asinhrone obavijesti preko RabbitMQ workera. Rentanje, ski-karte, PayPal i mobilni klijent su naredni moduli.

## Pokretanje

Potrebni su Docker Desktop s Linux kontejnerima, .NET SDK 8 ili noviji i EF Core CLI 8. Kopirajte `.env.example` u `.env`; postavite istu jaku lozinku u `MSSQL_SA_PASSWORD` i `DATABASE_CONNECTION`, nezavisan slučajno generisan `JWT_KEY` od najmanje 32 bajta i jedinstvenu RabbitMQ lozinku. `.env` ne objavljujte.

Pokrenite `docker compose up --build -d`. Compose pokreće SQL Server, RabbitMQ, REST API i zaseban worker te čeka da baza i RabbitMQ budu spremni. API endpoint za provjeru rada je http://localhost:5000/health. Migracije se ne izvršavaju automatski. Za njihovu lokalnu primjenu učitajte vrijednosti iz `.env`, zamijenite `Server=database,1433` sa `Server=localhost,1433` i `Encrypt=True` sa `Encrypt=False`, pa pokrenite `dotnet ef database update --project src/SkiHub.Api`. Baza se zove `220167`.

Ako Docker image ne treba ponovo graditi, stack se može pokrenuti naredbom `docker compose up -d` i zaustaviti sa `docker compose down`; `docker compose down -v` briše lokalne podatke i ne koristiti ga za uobičajeno gašenje.

Desktop dashboard sadrži katalog i administraciju narudžbi. Narudžbe imaju dostavu ili lično preuzimanje, server provjerava i umanjuje zalihu u transakciji, a administrator upravlja statusima. Promjene se šalju na trajni RabbitMQ red; worker ih obrađuje i upisuje obavijest za kupca. Kupčeve obavijesti dostupne su kroz `GET /api/notifications` uz paginaciju, a čitanje kroz `PUT /api/notifications/{id}/read`. Mobilni interfejs, PayPal, fizičke jedinice i vremenska raspoloživost najma, ski-karte i PDF izvještaji još nisu implementirani.

## Desktop prijava

U PowerShellu, u korijenskom folderu, pokrenite infrastrukturu: `docker compose up -d database rabbitmq`. Za lokalni API učitajte vrijednosti iz `.env`, zamijenite server iz `database,1433` u `localhost,1433` i host RabbitMQ-a u `localhost`:

```powershell
Get-Content .env | ForEach-Object { $entry = $_ -split '=',2; if ($entry.Length -eq 2) { [Environment]::SetEnvironmentVariable($entry[0], $entry[1], 'Process') } }
$env:DATABASE_CONNECTION = $env:DATABASE_CONNECTION.Replace('Server=database,1433','Server=localhost,1433')
$env:DATABASE_CONNECTION = $env:DATABASE_CONNECTION.Replace('Encrypt=True','Encrypt=False')
$env:RABBITMQ_HOST = 'localhost'
dotnet run --project src/SkiHub.Api --no-launch-profile --urls http://127.0.0.1:5000
```

U drugom terminalu pokrenite desktop aplikaciju: `cd desktop`, zatim `flutter run -d windows --dart-define=API_BASE_URL=http://127.0.0.1:5000`. Baza mora imati primijenjene migracije. Za izradu lokalnog testnog administratora pokrenite iz korijena s istim okruženjem i `SEED_ADMIN_EMAIL` i `SEED_ADMIN_PASSWORD` (najmanje osam znakova): `dotnet run --project src/SkiHub.Api --no-launch-profile -- --seed-admin`. Postojeći račun se ne mijenja.

Izgradnja Flutter Windows aplikacije koristi dodatak za izbor datoteke i na Windowsu zahtijeva podršku za simboličke veze (npr. uključen Developer Mode). Nakon preuzimanja paketa pokrenite `flutter pub get`.
