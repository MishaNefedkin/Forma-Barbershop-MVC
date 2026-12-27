# Forma Barbershop

Aplikacja do rezerwowania usług barbershopu. Projekt wykorzystuje ASP.NET Core MVC, widoki Razor, ASP.NET Core Identity oraz Entity Framework Core z bazą SQLite.

## Uruchomienie

Wymagany jest [.NET SDK 10.0.405 lub nowszy z linii 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) oraz ASP.NET Core Runtime co najmniej 10.0.16. W katalogu `Barbershop` wykonaj:

```sh
dotnet restore
dotnet run
```

Jeśli SDK jest zainstalowany w katalogu użytkownika `~/.dotnet`, użyj `~/.dotnet/dotnet run`. Polecenie `run` w razie potrzeby samo przywraca pakiety.

Otwórz [http://localhost:5186](http://localhost:5186). Przy pierwszym starcie aplikacja uruchomi migracje i wczyta trzy usługi, role `Admin` i `User` oraz, w trybie Development, przykładowe terminy na kolejne dwa tygodnie. Baza lokalna znajduje się w `App_Data/barbershop.db`. Klient zakłada konto w aplikacji i automatycznie otrzymuje rolę `User`.

Możesz użyć `dotnet watch` podczas pracy nad kodem. Zmiany plików bazy w `App_Data` są wyłączone z obserwacji.

## Konto administratora

Przed uruchomieniem zapisz lokalnie dane nowego konta administratora. Wstaw własne silne hasło.

```sh
dotnet user-secrets set "SeedAdmin:Email" "admin@forma.example"
dotnet user-secrets set "SeedAdmin:Password" "WSTAW_WŁASNE_HASŁO"
dotnet run
```

Hasło musi mieć co najmniej 8 znaków i zawierać małą oraz wielką literę łacińską, cyfrę i znak specjalny. Konto powstaje podczas startu aplikacji. Jeśli konfiguracja konta jest błędna, aplikacja uruchomi część dla klientów i zapisze przyczynę w logu. Popraw ustawienia i uruchom aplikację ponownie. Po zalogowaniu otwórz [panel administratora](http://localhost:5186/admin). Raz utworzone konto pozostaje w bazie, więc po jego utworzeniu możesz usunąć ustawienia `SeedAdmin` z lokalnych sekretów.

## Rezerwacje

- Na stronie głównej w sekcji **Rezerwacje** gość może wybrać usługę i dzień w kalendarzu, a następnie sprawdzić wolne godziny. Po zalogowaniu lub założeniu konta formularz zachowuje wybór, jeśli termin jest nadal dostępny.
- Klient wybiera usługę i wolny termin, podaje imię i nazwisko oraz opcjonalnie telefon. W sekcji **Moje rezerwacje** widzi historię i może edytować lub anulować nadchodzące wizyty.
- Administrator dodaje, edytuje i usuwa usługi z katalogu, dodaje i otwiera lub zamyka terminy oraz zatwierdza lub odrzuca oczekujące rezerwacje. Dashboard pokazuje liczby rezerwacji aktywnych, oczekujących, zatwierdzonych i archiwalnych.
- W panelu **Terminy → Dodaj termin** tryb **Cały dzień** tworzy terminy od wybranej godziny początkowej do wskazanej godziny końcowej, w wybranym odstępie. Ostatni termin nie przekracza godziny końcowej; istniejące terminy zachowują swoją dostępność i rezerwacje.
- Nowa lub edytowana rezerwacja oczekuje na decyzję. Aktywna rezerwacja blokuje termin. Anulowanie i odrzucenie zwalniają termin. Po usunięciu usługi z katalogu klient może zachować usługę i jej cenę przy zmianie terminu istniejącej rezerwacji. Terminy są wyświetlane w strefie `Europe/Warsaw`.

## Struktura projektu

- `Models/` zawiera encje i modele formularzy. `Reservation` łączy konto `AppUser`, usługę `Service` i termin `AppointmentSlot`.
- `Controllers/` obsługuje routing, uprawnienia, walidację i operacje na danych.
- `Views/` zawiera widoki Razor, wspólny layout i widoki częściowe. JavaScript w `wwwroot/js/site.js` filtruje godziny według wybranej daty, sprawdza pola formularzy i potwierdza anulowanie.
- `Data/` zawiera kontekst EF Core, migrację, dane początkowe i ograniczenie unikalności aktywnej rezerwacji dla danego terminu.
