namespace Endorfina;

public class Klub(Baza baza)
{
    public List<Klient> Klienci() => baza.Lista("SELECT id, CONCAT(imie,' ',nazwisko) AS nazwa, telefon FROM klienci ORDER BY nazwa",
        r => new Klient(r.GetInt64(0), r.GetString(1), r.GetString(2)));

    public void ZapiszKlienta(long id, string nazwa, string telefon)
    {
        telefon = telefon.Replace(" ", "");
        if (nazwa.Trim().Length < 3 || telefon.Length is < 7 or > 15 || !telefon.All(char.IsAsciiDigit))
            throw new InvalidOperationException("Podaj imię i nazwisko oraz telefon (7–15 cyfr).");
        var osoba = Osoba(nazwa);
        if (id == 0)
            baza.Wykonaj("INSERT INTO klienci(imie,nazwisko,telefon) VALUES(@p0,@p1,@p2)", osoba[0], osoba[1], telefon);
        else
            baza.Wykonaj("UPDATE klienci SET imie=@p0,nazwisko=@p1,telefon=@p2 WHERE id=@p3", osoba[0], osoba[1], telefon, id);
    }

    private static string[] Osoba(string nazwa)
    {
        var dane = nazwa.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (dane.Length != 2 || dane[0].Length > 40 || dane[1].Length > 60)
            throw new InvalidOperationException("Wpisz imię i nazwisko.");
        return dane;
    }

    private void BlokujKlienta(long id) =>
        baza.Lista("SELECT id FROM klienci WHERE id=@p0 FOR UPDATE", r => r.GetInt32(0), id).Single();

    public void Usun(long id) => baza.Zapisz(() =>
    {
        baza.Wykonaj("DELETE FROM karnety WHERE klient_id=@p0", id);
        baza.Wykonaj("DELETE FROM klienci WHERE id=@p0", id);
    });

    public Karnet? Aktualny(long klient) => baza.Lista<Karnet>("""
        SELECT k.id,k.do_dnia,t.limit_wejsc-count(w.id)
        FROM karnety k JOIN typy_karnetow t ON t.id=k.typ_id LEFT JOIN wejscia w ON w.karnet_id=k.id
        WHERE k.klient_id=@p0 GROUP BY k.id,k.do_dnia,t.limit_wejsc ORDER BY k.id DESC LIMIT 1
        """, r => r.IsDBNull(2) ? new Miesieczny(r.GetInt64(0), r.GetDateTime(1))
                              : new Wejsciowy(r.GetInt64(0), r.GetDateTime(1), r.GetInt32(2)), klient).FirstOrDefault();

    public void Wydaj(long klient, bool pakiet) => baza.Zapisz(() =>
    {
        BlokujKlienta(klient);
        if (Aktualny(klient)?.Stan == "Aktywny")
            throw new InvalidOperationException("Klient ma już aktywny karnet.");
        baza.Wykonaj("INSERT INTO karnety(klient_id,do_dnia,typ_id,od) VALUES(@p0,@p1,@p2,CURRENT_DATE)",
            klient, DateTime.Today.AddMonths(1).AddDays(-1), pakiet ? 2 : 1);
    });

    public void Wejscie(long klient) => baza.Zapisz(() =>
    {
        BlokujKlienta(klient);
        var karnet = Aktualny(klient) ?? throw new InvalidOperationException("Najpierw wydaj karnet.");
        karnet.Sprawdz();
        baza.Wykonaj("INSERT INTO wejscia(karnet_id) VALUES(@p0)", karnet.Id);
    });

    public List<Wizyta> Historia() => baza.Lista("""
        SELECT w.czas,CONCAT(c.imie,' ',c.nazwisko),t.limit_wejsc FROM wejscia w
        JOIN karnety k ON w.karnet_id=k.id JOIN klienci c ON c.id=k.klient_id JOIN typy_karnetow t ON t.id=k.typ_id ORDER BY w.id DESC
        """, r => new Wizyta(r.GetDateTime(0).ToString("dd.MM.yyyy   HH:mm:ss"),
            r.GetString(1), r.IsDBNull(2) ? "Miesięczny" : "8 wejść"));

    public List<Zajecia> Grafik() => baza.Lista("""
        SELECT t.id,z.nazwa,CONCAT(i.imie,' ',i.nazwisko),s.nazwa,t.start_at,LEAST(t.miejsca,s.pojemnosc)
        FROM terminy t JOIN zajecia z ON z.id=t.zajecia_id
        JOIN instruktorzy i ON i.id=t.instruktor_id JOIN sale s ON s.id=t.sala_id
        ORDER BY t.start_at
        """,
        r => new Zajecia(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetDateTime(4), r.GetInt32(5)));

    public void DodajZajecia(string nazwa, string instruktor, string sala, DateTime termin, int limit)
    {
        termin = termin.Date.AddHours(termin.Hour).AddMinutes(termin.Minute);
        if (termin <= DateTime.Now || new[] { nazwa, instruktor, sala }.Any(string.IsNullOrWhiteSpace))
            throw new InvalidOperationException("Uzupełnij pola i wybierz przyszły termin.");
        var osoba = Osoba(instruktor);
        baza.Zapisz(() =>
        {
            baza.Wykonaj("INSERT INTO zajecia(nazwa,minuty) VALUES(@p0,60) ON DUPLICATE KEY UPDATE id=id", nazwa.Trim());
            baza.Wykonaj("INSERT INTO sale(nazwa,pojemnosc) VALUES(@p0,@p1) ON DUPLICATE KEY UPDATE id=id", sala.Trim(), limit);
            int pojemnosc = baza.Lista("SELECT pojemnosc FROM sale WHERE nazwa=@p0", r => r.GetInt32(0), sala.Trim()).Single();
            if (limit > pojemnosc)
                throw new InvalidOperationException($"Pojemność tej sali wynosi {pojemnosc}.");
            baza.Wykonaj("""
                INSERT INTO instruktorzy(imie,nazwisko)
                SELECT @p0,@p1 WHERE NOT EXISTS
                (SELECT 1 FROM instruktorzy WHERE imie=@p0 AND nazwisko=@p1)
                """, osoba[0], osoba[1]);
            baza.Wykonaj("""
                INSERT INTO terminy(zajecia_id,instruktor_id,sala_id,start_at,miejsca)
                SELECT z.id,i.id,s.id,@p4,@p5 FROM zajecia z CROSS JOIN instruktorzy i CROSS JOIN sale s
                WHERE z.nazwa=@p0 AND i.imie=@p1 AND i.nazwisko=@p2 AND s.nazwa=@p3
                ORDER BY i.id LIMIT 1
                """, nazwa.Trim(), osoba[0], osoba[1], sala.Trim(), termin, limit);
        });
    }

    public List<Uczestnik> Uczestnicy(long id) => baza.Lista("""
        SELECT k.id,CONCAT(k.imie,' ',k.nazwisko) FROM zapisy z JOIN klienci k ON k.id=z.klient_id WHERE z.termin_id=@p0
        """, r => new Uczestnik(r.GetInt64(0), r.GetString(1)), id);

    public void Zapisz(Zajecia zajecia, long klient) => baza.Zapisz(() =>
    {
        var lista = Uczestnicy(zajecia.Id);
        if (zajecia.Termin <= DateTime.Now) throw new InvalidOperationException("Zajęcia już się rozpoczęły.");
        if (lista.Any(u => u.Id == klient)) throw new InvalidOperationException("Klient jest już na liście.");
        if (lista.Count >= zajecia.Limit) throw new InvalidOperationException("Brak wolnych miejsc.");
        baza.Wykonaj("INSERT INTO zapisy(termin_id,klient_id) VALUES(@p0,@p1)", zajecia.Id, klient);
    });

    public void Wypisz(long zajecia, long klient) =>
        baza.Wykonaj("DELETE FROM zapisy WHERE termin_id=@p0 AND klient_id=@p1", zajecia, klient);
}
