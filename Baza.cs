using MySqlConnector;

namespace Endorfina;

public sealed class Baza : IDisposable
{
    private readonly MySqlConnection db;
    private MySqlTransaction? transakcja;

    public Baza(string ustawienia)
    {
        db = new MySqlConnection(ustawienia);
        db.Open();
    }

    private MySqlCommand Polecenie(string sql, params object[] dane)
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

    public List<T> Lista<T>(string sql, Func<MySqlDataReader, T> mapuj, params object[] dane)
    {
        using var cmd = Polecenie(sql, dane);
        using var reader = cmd.ExecuteReader();
        var wynik = new List<T>();
        while (reader.Read()) wynik.Add(mapuj(reader));
        return wynik;
    }

    public void Zapisz(Action operacja)
    {
        using var tx = db.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);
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
