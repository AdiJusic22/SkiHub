# SkiHub – početna baza

Ovo je početna backend struktura, ne kompletna aplikacija. Model obuhvata korisnike i njihove uloge, šifrarnike, katalog, radnje, fizičke jedinice i dnevni kapacitet. Dostupni su registracija, JWT prijava, odjava i pregled vlastitog profila. Uloge su definisane, ali administratorski račun i upravljanje ulogama još nisu napravljeni. Kupovine, najmovi, karte, plaćanja, reset lozinke, RabbitMQ i zaseban worker tek slijede.

## Pokretanje

Potrebni su Docker Desktop s Linux kontejnerima, .NET SDK 8 ili noviji i EF Core CLI 8. Kopirajte `.env.example` u `.env`; postavite istu jaku lozinku u `MSSQL_SA_PASSWORD` i `DATABASE_CONNECTION`, te nezavisan slučajno generisan `JWT_KEY` od najmanje 32 bajta. `.env` ne objavljujte.

Pokrenite `docker compose up --build -d`. API endpoint za provjeru rada je http://localhost:5000/health. Migracije se ne izvršavaju automatski: za lokalnu primjenu postavite `DATABASE_CONNECTION` s `Server=localhost,1433` umjesto `database,1433`, pa pokrenite `dotnet ef database update --project src/SkiHub.Api`. Baza se zove `220167`.

Migracije dodaju početne kategorije opreme. Preostali testni podaci i provjera cijelog sistema tek slijede.

Katalog trenutno podržava prijavljene korisnike: `GET /api/catalog/products` (pretraga po nazivu, kategoriji i brendu uz paginaciju), `GET /api/catalog/products/{id}` i `GET /api/catalog/categories`. `POST /api/catalog/products` ograničen je na administratora. Administratorski račun, upravljanje brendovima, uređivanje proizvoda, slike, varijante i filteri po cijeni i veličini još nisu implementirani.
