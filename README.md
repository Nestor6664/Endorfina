# Endorfina — recepcja klubu fitness

C# / Windows Forms / .NET 10 / MySQL Community Server 8.4 / MySqlConnector.
Aplikacja i projekt baz danych korzystają z tych samych dziesięciu tabel InnoDB.

## Gotowy program dla Windows x64

[Pobierz Endorfina.exe](https://github.com/Nestor6664/Endorfina/raw/refs/heads/main/Windows-x64/Endorfina.exe) lub otwórz plik w katalogu Windows-x64 po rozpakowaniu projektu. Wersja zawiera środowisko .NET i sterownik MySQL. Do pracy wymaga skonfigurowanego serwera MySQL z bazą Endorfina. Nie kopiuj plików z hasłami pomiędzy komputerami.

## Pierwsze uruchomienie na innym komputerze

1. Przygotuj MySQL 8.4 i Windows x64. Do kompilacji ze źródeł potrzebny jest również .NET 10 SDK. W MySQL Workbench połącz się z serwerem jako administrator. Utwórz nową bazę i ustaw ją jako domyślną w karcie skryptu.

```sql
CREATE DATABASE endorfina CHARACTER SET utf8mb4;
USE endorfina;
```

2. W tej bazie wykonaj cały plik [sql/73068_Endorfina.sql](sql/73068_Endorfina.sql) jeden raz. Zawiera tabele, wyzwalacze i dane demonstracyjne. W nowej karcie Workbench ponownie wybierz bazę. W razie przerwania importu DDL użyj nowej pustej bazy.
3. Utwórz konto aplikacji. Zastąp tekst w nawiasach własnym losowym hasłem.

```sql
CREATE USER 'recepcja'@'127.0.0.1' IDENTIFIED BY '<własne hasło>';
GRANT SELECT, INSERT, UPDATE, DELETE ON endorfina.* TO 'recepcja'@'127.0.0.1';
```

4. W PowerShell w katalogu projektu ustaw połączenie dla bieżącej sesji i uruchom program. Podaj faktyczny port serwera. W poniższym przykładzie użyto portu 3306 i połączenia TLS.

```powershell
$haslo = Read-Host "Hasło MySQL" -AsSecureString
$wartosc = [System.Net.NetworkCredential]::new('', $haslo).Password.Replace("'", "''")
$env:ENDORFINA_MYSQL = "Server=127.0.0.1;Port=3306;Database=endorfina;User ID=recepcja;Password='$wartosc';SslMode=Required"
.\Windows-x64\Endorfina.exe
```

Aby uruchomić kod źródłowy, zamiast EXE wykonaj `dotnet run --project Endorfina.csproj` w tej samej sesji. Pierwsza kompilacja pobiera pakiety NuGet. W Visual Studio otwórz Endorfina.csproj z ustawioną zmienną środowiskową. Na przygotowanym stanowisku demonstracyjnym bez tej zmiennej program korzysta z lokalnej konfiguracji w %LOCALAPPDATA%\Endorfina\MySQL i uruchamia serwer na porcie 33368. Pliki konfiguracyjne i hasła są poza repozytorium.

## Demonstracja

- Dodaj klienta (imię i nazwisko, unikalny telefon 7–15 cyfr), wydaj pakiet i potwierdź wejście. Liczba pozostałych wejść zmieni się z 8 na 7.
- Sprawdź historię. Klient powiązany z wizytami, płatnościami lub rezerwacjami jest chroniony przed usunięciem.
- Wprowadź przyszły termin, imię i nazwisko prowadzącego oraz salę. Przy pierwszym użyciu nowej sali limit wyznacza jej pojemność. Nowy rodzaj zajęć domyślnie trwa 60 minut. Dla tej samej sali możesz później podać mniejszy limit.
- Rezerwacja miejsca nie zużywa wejścia. Wypisanie uczestnika zwalnia miejsce. Wpłaty są dostępne w SQL. Interfejs obsługuje recepcję.

## Testy SQL

Na świeżej kopii danych uruchom jako administrator [sql/73068_Testy.sql](sql/73068_Testy.sql) w całości. Wymaga uprawnień do procedur. Skrypt zakłada początkowe identyfikatory i stan danych. Sprawdza saldo, zapis, odmowę przy pełnej sali, zmianę telefonu oraz odmowę po terminie. ROLLBACK wycofuje zmiany danych testowych. Procedura pomocnicza jest usuwana na końcu.

