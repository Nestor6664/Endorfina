namespace Endorfina;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Endorfina");
            Directory.CreateDirectory(folder);
            using var baza = new Baza(Path.Combine(folder, "klub.db"));
            Application.Run(new Recepcja(new Klub(baza)));
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Endorfina"); }
    }
}
