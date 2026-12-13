namespace Endorfina;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            using var baza = new Baza(Serwer.Polaczenie());
            Application.Run(new Recepcja(new Klub(baza)));
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Endorfina"); }
    }
}
