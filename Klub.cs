namespace Endorfina;

public class Klub(Baza baza)
{
    public List<Klient> Klienci() => baza.Lista("SELECT * FROM Klienci ORDER BY nazwa",
        r => new Klient(r.GetInt64(0), r.GetString(1), r.GetString(2)));

    public void ZapiszKlienta(long id, string nazwa, string telefon)
    {
        telefon = telefon.Replace(" ", "");
        if (nazwa.Trim().Length < 3 || telefon.Length is < 7 or > 15 || !telefon.All(char.IsAsciiDigit))
            throw new InvalidOperationException("Podaj imię i nazwisko oraz telefon (7–15 cyfr).");
        if (id == 0)
            baza.Wykonaj("INSERT INTO Klienci(nazwa,telefon) VALUES(@p0,@p1)", nazwa.Trim(), telefon);
        else
            baza.Wykonaj("UPDATE Klienci SET nazwa=@p0,telefon=@p1 WHERE id=@p2", nazwa.Trim(), telefon, id);
    }

    public void Usun(long id) => baza.Zapisz(() =>
    {
        baza.Wykonaj("DELETE FROM Karnety WHERE klient=@p0", id);
        baza.Wykonaj("DELETE FROM Klienci WHERE id=@p0", id);
    });

    public Karnet? Aktualny(long klient) => baza.Lista<Karnet>("""
        SELECT k.id,k.koniec,k.limitWejsc-count(w.id)
        FROM Karnety k LEFT JOIN Wizyty w ON w.karnet=k.id
        WHERE k.klient=@p0 GROUP BY k.id ORDER BY k.id DESC LIMIT 1
        """, r => r.IsDBNull(2) ? new Miesieczny(r.GetInt64(0), r.GetDateTime(1))
                              : new Wejsciowy(r.GetInt64(0), r.GetDateTime(1), r.GetInt32(2)), klient).FirstOrDefault();

    public void Wydaj(long klient, bool pakiet) => baza.Zapisz(() =>
    {
        if (Aktualny(klient)?.Stan == "Aktywny")
            throw new InvalidOperationException("Klient ma już aktywny karnet.");
        baza.Wykonaj("INSERT INTO Karnety(klient,koniec,limitWejsc) VALUES(@p0,@p1,@p2)",
            klient, DateTime.Today.AddMonths(1).AddDays(-1), pakiet ? 8 : DBNull.Value);
    });

    public void Wejscie(long klient) => baza.Zapisz(() =>
    {
        var karnet = Aktualny(klient) ?? throw new InvalidOperationException("Najpierw wydaj karnet.");
        karnet.Sprawdz();
        baza.Wykonaj("INSERT INTO Wizyty(karnet,czas) VALUES(@p0,@p1)", karnet.Id, DateTime.Now);
    });

    public List<Wizyta> Historia() => baza.Lista("""
        SELECT w.czas,c.nazwa,k.limitWejsc FROM Wizyty w
        JOIN Karnety k ON w.karnet=k.id JOIN Klienci c ON c.id=k.klient ORDER BY w.id DESC
        """, r => new Wizyta(r.GetDateTime(0).ToString("dd.MM.yyyy   HH:mm:ss"),
            r.GetString(1), r.IsDBNull(2) ? "Miesięczny" : "8 wejść"));

    public List<Zajecia> Grafik() => baza.Lista("SELECT * FROM Zajecia ORDER BY termin",
        r => new Zajecia(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetDateTime(4), r.GetInt32(5)));

    public void DodajZajecia(string nazwa, string instruktor, string sala, DateTime termin, int limit)
    {
        termin = termin.Date.AddHours(termin.Hour).AddMinutes(termin.Minute);
        if (termin <= DateTime.Now || new[] { nazwa, instruktor, sala }.Any(string.IsNullOrWhiteSpace))
            throw new InvalidOperationException("Uzupełnij pola i wybierz przyszły termin.");
        baza.Wykonaj("INSERT INTO Zajecia(nazwa,instruktor,sala,termin,miejsca) VALUES(@p0,@p1,@p2,@p3,@p4)",
            nazwa.Trim(), instruktor.Trim(), sala.Trim(), termin, limit);
    }

    public List<Uczestnik> Uczestnicy(long id) => baza.Lista("""
        SELECT k.id,k.nazwa FROM Zapisy z JOIN Klienci k ON k.id=z.klient WHERE z.zajecia=@p0
        """, r => new Uczestnik(r.GetInt64(0), r.GetString(1)), id);

    public void Zapisz(Zajecia zajecia, long klient) => baza.Zapisz(() =>
    {
        var lista = Uczestnicy(zajecia.Id);
        if (zajecia.Termin <= DateTime.Now) throw new InvalidOperationException("Zajęcia już się rozpoczęły.");
        if (lista.Any(u => u.Id == klient)) throw new InvalidOperationException("Klient jest już na liście.");
        if (lista.Count >= zajecia.Limit) throw new InvalidOperationException("Brak wolnych miejsc.");
        baza.Wykonaj("INSERT INTO Zapisy VALUES(@p0,@p1)", zajecia.Id, klient);
    });

    public void Wypisz(long zajecia, long klient) =>
        baza.Wykonaj("DELETE FROM Zapisy WHERE zajecia=@p0 AND klient=@p1", zajecia, klient);
}
