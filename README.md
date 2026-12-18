# SkiHub – početna baza

Ovo je početna struktura, ne kompletna aplikacija. Dostupni su registracija, JWT prijava, odjava, pregled vlastitog profila i početni Windows desktop ekran za administratorsku prijavu. Kupovine, najmovi, karte, plaćanja, upravljanje ulogama, reset lozinke, RabbitMQ i zaseban worker tek slijede.

## Pokretanje

Potrebni su Docker Desktop s Linux kontejnerima, .NET SDK 8 ili noviji i EF Core CLI 8. Kopirajte `.env.example` u `.env`; postavite istu jaku lozinku u `MSSQL_SA_PASSWORD` i `DATABASE_CONNECTION`, te nezavisan slučajno generisan `JWT_KEY` od najmanje 32 bajta. `.env` ne objavljujte.

Pokrenite `docker compose up --build -d`. API endpoint za provjeru rada je http://localhost:5000/health. Migracije se ne izvršavaju automatski: za lokalnu primjenu postavite `DATABASE_CONNECTION` s `Server=localhost,1433` umjesto `database,1433`, pa pokrenite `dotnet ef database update --project src/SkiHub.Api`. Baza se zove `220167`.

Migracije dodaju početne kategorije opreme. Preostali testni podaci i provjera cijelog sistema tek slijede.

Katalog podržava pretragu proizvoda i šifrarnika uz paginaciju. Administrator može dodavati i uređivati proizvode, njihove varijante i prodajne zalihe, te upravljati kategorijama, brendovima i veličinama. Šifrarnik koji je u upotrebi ne može se obrisati. Prije unosa varijante potrebno je dodati veličinu; SKU mora biti jedinstven. Slike, filteri po cijeni i veličini te upravljanje fizičkim jedinicama za najam još nisu implementirani.

## Desktop prijava

U PowerShellu, u korijenskom folderu, pokrenite bazu: `docker compose up -d database`. Za lokalni API učitajte vrijednosti iz `.env` i zamijenite server iz `database,1433` u `localhost,1433`:

```powershell
Get-Content .env | ForEach-Object { $entry = $_ -split '=',2; if ($entry.Length -eq 2) { [Environment]::SetEnvironmentVariable($entry[0], $entry[1], 'Process') } }
$env:DATABASE_CONNECTION = $env:DATABASE_CONNECTION.Replace('Server=database,1433','Server=localhost,1433')
dotnet run --project src/SkiHub.Api --no-launch-profile --urls http://127.0.0.1:5000
```

U drugom terminalu pokrenite desktop aplikaciju: `cd desktop`, zatim `flutter run -d windows --dart-define=API_BASE_URL=http://127.0.0.1:5000`. Baza mora imati primijenjene migracije. Za izradu lokalnog testnog administratora pokrenite iz korijena s istim okruženjem i `SEED_ADMIN_EMAIL` i `SEED_ADMIN_PASSWORD` (najmanje osam znakova): `dotnet run --project src/SkiHub.Api --no-launch-profile -- --seed-admin`. Postojeći račun se ne mijenja.
