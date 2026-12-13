using static Endorfina.Styl;

namespace Endorfina;

internal class Formularz : Form
{
    private int y = 16;
    public Formularz(string tytul)
    {
        Text = tytul;
        BackColor = Tlo;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
    }

    public T Wiersz<T>(string opis, T kontrolka) where T : Control
    {
        Tekst(this, opis, 24, y, 340);
        Dodaj(this, kontrolka, 24, y + 34, 340, 32);
        y += 74;
        return kontrolka;
    }

    public TextBox PoleTekstowe(string opis, string tekst = "") =>
        Wiersz(opis, new TextBox { Text = tekst, MaxLength = 65, Font = new Font("Segoe UI", 12) });

    public bool Pokaz(Form parent, Func<bool> zapisz, string przycisk = "Zapisz")
    {
        ClientSize = new Size(388, y + 82);
        AcceptButton = Przycisk(this, przycisk, 24, y + 16, 164, () =>
        {
            if (!zapisz()) return;
            DialogResult = DialogResult.OK;
        }, true);
        CancelButton = Przycisk(this, "Anuluj", 200, y + 16, 164, () => DialogResult = DialogResult.Cancel);
        Icon = parent.Icon;
        return ShowDialog(parent) == DialogResult.OK;
    }
}


