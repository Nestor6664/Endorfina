# Endorfina

Aplikacja recepcji klubu fitness w C# (WinForms, .NET 10, SQLite).

## Uruchomienie

Windows z zestawem .NET 10 SDK. Otwórz Endorfina.csproj w Visual Studio z obsługą aplikacji klasycznych .NET i naciśnij F5 lub wykonaj w katalogu projektu:

```
dotnet run --project Endorfina.csproj
```

Pierwsze uruchomienie wymaga pobrania pakietów NuGet. Pusta baza powstaje automatycznie w %LOCALAPPDATA%\Endorfina\klub.db.

## Przykład

1. Dodaj klienta z unikalnym numerem telefonu (7–15 cyfr).
2. Wybierz klienta, wydaj pakiet 8 wejść i potwierdź wejście. Pozostanie 7 wizyt. Sprawdź historię.
3. Dodaj zajęcia z jednym miejscem. Zapisz klienta i sprawdź listę uczestników. Przycisk Wypisz zwalnia miejsce.
4. Edycja danych zachowuje historię. Usuwanie klienta z wizytami lub zapisami jest zablokowane.

Karnet jest ważny od dnia wydania do dnia poprzedzającego datę przesuniętą o miesiąc. Rezerwacja miejsca nie zużywa wejścia. Aplikacja jest przeznaczona dla jednego stanowiska recepcji.
