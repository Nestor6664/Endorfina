using Microsoft.Data.Sqlite;

namespace Endorfina;

public sealed class Baza : IDisposable
{
    private readonly SqliteConnection db;
    private SqliteTransaction? transakcja;

    public Baza(string plik)
    {
        db = new SqliteConnection(new SqliteConnectionStringBuilder
            { DataSource = plik, ForeignKeys = true }.ToString());
        db.Open();
        Zapisz(() =>
        {
            if (Lista("PRAGMA user_version", r => r.GetInt32(0))[0] != 0) return;
            Wykonaj("""
                CREATE TABLE Klienci(id INTEGER PRIMARY KEY AUTOINCREMENT, nazwa TEXT NOT NULL, telefon TEXT UNIQUE NOT NULL);
                CREATE TABLE Karnety(id INTEGER PRIMARY KEY, klient INTEGER NOT NULL REFERENCES Klienci, koniec TEXT NOT NULL, limitWejsc INTEGER);
                CREATE TABLE Wizyty(id INTEGER PRIMARY KEY, karnet INTEGER NOT NULL REFERENCES Karnety, czas TEXT NOT NULL);
                CREATE TABLE Zajecia(id INTEGER PRIMARY KEY, nazwa TEXT NOT NULL, instruktor TEXT NOT NULL,
                    sala TEXT NOT NULL, termin TEXT NOT NULL, miejsca INTEGER NOT NULL CHECK(miejsca>0),
                    UNIQUE(sala,termin), UNIQUE(instruktor,termin));
                CREATE TABLE Zapisy(zajecia INTEGER REFERENCES Zajecia, klient INTEGER REFERENCES Klienci,
                    PRIMARY KEY(zajecia,klient));
                PRAGMA user_version=1;
                """);
        });
    }

    private SqliteCommand Polecenie(string sql, params object[] dane)
    {
        var cmd = db.CreateCommand();
        cmd.Transaction = transakcja;
        cmd.CommandText = sql;
        for (int i = 0; i < dane.Length; i++)
            cmd.Parameters.AddWithValue("@p" + i, dane[i]);
        return cmd;
    }

    public void Wykonaj(string sql, params object[] dane)
    {
        using var cmd = Polecenie(sql, dane);
        cmd.ExecuteNonQuery();
    }

    public List<T> Lista<T>(string sql, Func<SqliteDataReader,T> mapuj, params object[] dane)
    {
        using var cmd = Polecenie(sql, dane);
        using var reader = cmd.ExecuteReader();
        var wynik = new List<T>();
        while (reader.Read()) wynik.Add(mapuj(reader));
        return wynik;
    }

    public void Zapisz(Action operacja)
    {
        using var tx = db.BeginTransaction();
        transakcja = tx;
        try
        {
            operacja();
            tx.Commit();
        }
        finally { transakcja = null; }
    }

    public void Dispose() => db.Dispose();
}
