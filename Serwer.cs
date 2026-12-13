using MySqlConnector;
using System.Diagnostics;
using System.Net.Sockets;

namespace Endorfina;

internal static class Serwer
{
    public static string Polaczenie()
    {
        var ustawienia = Environment.GetEnvironmentVariable("ENDORFINA_MYSQL");
        if (!string.IsNullOrWhiteSpace(ustawienia)) return ustawienia;

        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Endorfina", "MySQL");
        string plik = Path.Combine(folder, "app.txt");
        if (!File.Exists(plik))
            throw new InvalidOperationException("Skonfiguruj serwer MySQL i zmienną ENDORFINA_MYSQL zgodnie z rozdziałem 3 dokumentacji.");

        if (!Dziala())
        {
            var start = new ProcessStartInfo(Path.Combine(folder, "server", "bin", "mysqld.exe"))
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            start.ArgumentList.Add("--defaults-file=" + Path.Combine(folder, "my.ini"));
            using var proces = Process.Start(start);
            for (int i = 0; i < 50 && !Dziala(); i++) Thread.Sleep(200);
        }
        return new MySqlConnectionStringBuilder
        {
            Server = "127.0.0.1",
            Port = 33368,
            UserID = "recepcja",
            Password = File.ReadAllText(plik).Trim(),
            Database = "endorfina",
            SslMode = MySqlSslMode.Required
        }.ConnectionString;
    }

    private static bool Dziala()
    {
        using var klient = new TcpClient();
        try { return klient.ConnectAsync("127.0.0.1", 33368).Wait(200); }
        catch (AggregateException ex) when (ex.InnerException is SocketException) { return false; }
    }
}
