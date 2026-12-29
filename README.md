# SkiHub

SkiHub je aplikacija za prodaju i iznajmljivanje ski-opreme te rezervaciju ski-karata. Implementirani su JWT registracija i prijava, administrativni katalog proizvoda, fotografije i varijante sa zalihom, osnovni tok narudžbe s RabbitMQ obavijestima te administracija opreme i rezervacija najma. SkiHub desktop sada podržava i administraciju vrsta ski-karata, trajanja i cijena po skijalištu.

## Pokretanje

Potrebni su Docker Desktop s Linux kontejnerima, .NET SDK 8 ili noviji i EF Core CLI 8. Kopirajte `.env.example` u `.env`; postavite istu jaku lozinku u `MSSQL_SA_PASSWORD` i `DATABASE_CONNECTION`, nezavisan slučajno generisan `JWT_KEY` od najmanje 32 bajta i jedinstvenu RabbitMQ lozinku. `.env` ne objavljujte.

Pokrenite `docker compose up --build -d`. Compose pokreće SQL Server, RabbitMQ, REST API i zaseban worker te čeka da baza i RabbitMQ budu spremni. API endpoint za provjeru rada je http://localhost:5000/health. Migracije se ne izvršavaju automatski. Za njihovu lokalnu primjenu učitajte vrijednosti iz `.env`, zamijenite `Server=database,1433` sa `Server=localhost,1433` i `Encrypt=True` sa `Encrypt=False`, pa pokrenite `dotnet ef database update --project src/SkiHub.Api`. Baza se zove `220167`.

Ako Docker image ne treba ponovo graditi, stack se može pokrenuti naredbom `docker compose up -d` i zaustaviti sa `docker compose down`; `docker compose down -v` briše lokalne podatke i ne koristiti ga za uobičajeno gašenje.

Desktop dashboard sadrzi katalog, narudzbe, najam opreme, vrste ski-karata i administraciju rezervacija ski-karata. Narudzbe podrzavaju dostavu ili licno preuzimanje; server provjerava i umanjuje zalihu u transakciji, a RabbitMQ worker upisuje obavijest za kupca. Rezervacije ski-karata zauzimaju dnevni kapacitet od 250 po skijalistu, provjeravaju raspolozivost kroz cijelo trajanje karte i oslobadjaju kapacitet pri otkazivanju. Svaka karta pri rezervaciji dobija zaseban QR token; baza cuva samo njegov SHA-256 sazetak. API endpoint `POST /api/ski-passes/validate` provjerava vazenje karte po datumu i biljezi najvise jednu validaciju po karti dnevno, uz ulogu TicketOperator. Desktop ekran za operatera i QR graficki prikaz, PayPal, mobilni klijent i PDF izvjestaji su naredni moduli.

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
