# Forma Barbershop

System rezerwacji wizyt w salonie barberskim napisany w ASP.NET Core MVC. Klient wybiera usługę i wolny termin w kalendarzu. Administrator zarządza ofertą, grafikiem i zgłoszeniami.

## Uruchomienie lokalne

Wymagany jest .NET SDK 10.0.405 lub nowszy z linii 10 oraz ASP.NET Core Runtime od 10.0.16. W katalogu głównym repozytorium wykonaj poniższe polecenia.

```sh
cd Barbershop
dotnet restore
dotnet run -c Release
```

Otwórz [stronę salonu](http://localhost:5186). Przy pierwszym starcie aplikacja tworzy bazę SQLite, uruchamia migracje i dodaje trzy usługi oraz role. Domyślny profil Development dodaje również przykładowe terminy, jeśli tabela terminów jest pusta.

## Jak sprawdzić obie role

1. Aby utworzyć administratora, zatrzymaj aplikację. W katalogu `Barbershop` ustaw sekrety projektu według [instrukcji konfiguracji konta](Barbershop/README.md#konto-administratora). Użyj nowego adresu i własnego hasła. Uruchom aplikację ponownie.
2. W zwykłym oknie przeglądarki zarejestruj konto klienta z innym adresem. Wybierz usługę, datę i godzinę, wpisz dane i wyślij rezerwację.
3. W oknie prywatnym zaloguj się jako administrator i otwórz [panel administracyjny](http://localhost:5186/admin). Zatwierdź zgłoszenie i sprawdź liczniki.
4. Odśwież „Moje rezerwacje” w oknie klienta. Zmień godzinę wizyty, żeby ponownie wysłać ją do zatwierdzenia. Anuluj wizytę i sprawdź, czy termin wrócił do kalendarza.
5. W panelu administratora dodaj usługę i utwórz grafik w trybie „Cały dzień”.

## Technologie

ASP.NET Core MVC, Razor, Identity z rolami Admin i User, Entity Framework Core, SQLite, HTML, CSS i JavaScript. [Opis projektu i reguły rezerwacji](Barbershop/README.md) zawierają szczegóły konfiguracji.
