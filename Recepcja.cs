using static Endorfina.Styl;
using MySqlConnector;

namespace Endorfina;

public class Recepcja : Form
{
    private readonly Klub klub;
    private readonly DataGridView tabela = new();
    private readonly TextBox szukaj;
    private readonly Label tytul, stan, podtytul;
    private readonly Panel akcje;
    private readonly Button[] menu = new Button[3];
    private readonly System.Windows.Forms.Timer ruch = new() { Interval = 16 };
    private readonly string[] nazwy = ["Klienci", "Zajęcia", "Historia wejść"];
    private int karta;

    public Recepcja(Klub klub)
    {
        this.klub = klub;
        Icon = new Icon(typeof(Recepcja), "Endorfina.ico");
        Text = "Endorfina  /  Recepcja";
        ClientSize = new Size(1100, 660);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Tlo;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        Dodaj(this, new Logo(), 28, 20, 54, 54);
        Tekst(this, "Endorfina", 92, 19, 220, 21).Font = new Font("Arial", 22, FontStyle.Bold | FontStyle.Italic);
        for (int i = 0; i < menu.Length; i++)
        {
            int index = i;
            menu[i] = Przycisk(this, nazwy[i], 584 + i * 164, 27, 156, () => Zmien(index));
        }
        Dodaj(this, new Panel { BackColor = Styl.Panel }, 30, 92, 1040, 1);
        tytul = Tekst(this, "", 30, 108, 500, 24);
        podtytul = Tekst(this, "", 32, 164, 490);
        szukaj = Pole(this, 552, 132, 296);
        szukaj.PlaceholderText = "Szukaj klienta lub telefonu";
        szukaj.TextChanged += (_, _) => Odswiez();
        akcje = Dodaj(this, new Panel(), 30, 544, 1040, 50);
        stan = Tekst(this, "", 30, 605, 1040);
        UstawTabele();
        ruch.Tick += (_, _) =>
        {
            tabela.Top -= 2;
            if (tabela.Top <= 210) { tabela.Top = 210; ruch.Stop(); }
        };
        FormClosed += (_, _) => ruch.Dispose();
        Zmien(0);
    }

    private Button? dodaj;
    private void UstawTabele()
    {
        Dodaj(this, tabela, 30, 210, 1040, 310);
        tabela.BackgroundColor = Tlo;
        tabela.BorderStyle = BorderStyle.None;
        tabela.ReadOnly = true;
        tabela.MultiSelect = false;
        tabela.AllowUserToAddRows = tabela.AllowUserToDeleteRows = false;
        tabela.AllowUserToResizeRows = false;
        tabela.RowHeadersVisible = false;
        tabela.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        tabela.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        tabela.EnableHeadersVisualStyles = false;
        tabela.ColumnHeadersHeight = 38;
        tabela.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        tabela.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Styl.Panel, ForeColor = Szary, Padding = new Padding(10, 0, 0, 0) };
        tabela.RowTemplate.Height = 51;
        tabela.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Tlo,
            ForeColor = Color.White,
            SelectionBackColor = Color.FromArgb(49, 56, 37),
            SelectionForeColor = Akcent,
            Padding = new Padding(10, 0, 4, 0)
        };
        tabela.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        tabela.GridColor = Styl.Panel;
        tabela.CellMouseEnter += (_, e) => { if (e.RowIndex >= 0) tabela.Rows[e.RowIndex].DefaultCellStyle.BackColor = Styl.Panel; };
        tabela.CellMouseLeave += (_, e) => { if (e.RowIndex >= 0 && e.RowIndex < tabela.Rows.Count) tabela.Rows[e.RowIndex].DefaultCellStyle.BackColor = Tlo; };
    }

    private void Zmien(int index)
    {
        if (index == karta && dodaj != null) return;
        karta = index;
        stan.Text = "";
        tytul.Text = nazwy[index];
        for (int i = 0; i < menu.Length; i++) menu[i].ForeColor = i == index ? Akcent : Szary;
        szukaj.Visible = index == 0;
        dodaj?.Dispose();
        while (akcje.Controls.Count > 0) akcje.Controls[0].Dispose();
        if (index == 0)
        {
            dodaj = Przycisk(this, "+  Dodaj klienta", 868, 126, 202, () => Edytuj(null), true);
            Akcja("Wejście  →", 0, 200, Wejscie, true);
            Akcja("Wydaj karnet", 212, 182, Karnet);
            Akcja("Edytuj", 790, 120, () => Edytuj(Wybrany<Klient>()));
            Akcja("Usuń", 920, 120, Usun);
        }
        else if (index == 1)
        {
            dodaj = Przycisk(this, "+  Dodaj zajęcia", 868, 126, 202, DodajZajecia, true);
            Akcja("Zapisz klienta", 0, 200, () => Lista(false), true);
            Akcja("Uczestnicy / wypisz", 212, 218, () => Lista(true));
        }
        Odswiez();
        tabela.Top = 220;
        ruch.Start();
    }

    private void Akcja(string nazwa, int x, int szerokosc, Action klik, bool glowna = false) =>
        Przycisk(akcje, nazwa, x, 0, szerokosc, () => Proba(klik), glowna);

    private bool Proba(Action akcja)
    {
        try { akcja(); return true; }
        catch (MySqlException ex) when (ex.Number == 1062)
        { MessageBox.Show("Telefon jest zajęty lub termin koliduje z salą albo instruktorem.", "Endorfina"); }
        catch (MySqlException ex) when (ex.Number == 1644) { MessageBox.Show(ex.Message, "Endorfina"); }
        catch (MySqlException) { MessageBox.Show("Sprawdź powiązane zapisy, historię wizyt i dostęp do bazy.", "Endorfina"); }
        catch (InvalidOperationException ex) { MessageBox.Show(ex.Message, "Endorfina"); }
        return false;
    }

    private T Wybrany<T>() where T : class => tabela.CurrentRow?.Tag as T
        ?? throw new InvalidOperationException("Wybierz wiersz z listy.");

    private void Kolumny(params string[] nazwyKolumn)
    {
        tabela.Columns.Clear();
        foreach (string nazwa in nazwyKolumn)
        {
            int i = tabela.Columns.Add(nazwa, nazwa);
            tabela.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
        }
    }

    private void Odswiez(long wybrane = 0)
    {
        if (karta == 0)
        {
            Kolumny("Klient", "Telefon", "Karnet", "Ważny do", "Status");
            tabela.Columns[0].FillWeight = 145;
            foreach (var k in klub.Klienci())
            {
                if (!($"{k} {k.Telefon}").Contains(szukaj.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)) continue;
                var a = klub.Aktualny(k.Id);
                int i = tabela.Rows.Add(k.ToString(), k.Telefon, a?.Nazwa ?? "—", a?.Koniec.ToString("dd.MM.yyyy") ?? "—", a?.Stan ?? "Bez karnetu");
                tabela.Rows[i].Tag = k;
                tabela.Rows[i].Cells[4].Style.ForeColor = a?.Stan == "Aktywny" ? Akcent : Color.LightSalmon;
                if (k.Id == wybrane) tabela.CurrentCell = tabela.Rows[i].Cells[0];
            }
            podtytul.Text = $"Recepcja    /    Liczba wyników: {tabela.Rows.Count}";
        }
        else if (karta == 1)
        {
            Kolumny("Termin", "Zajęcia", "Instruktor", "Sala", "Zapisani / limit");
            foreach (var z in klub.Grafik())
            {
                int i = tabela.Rows.Add(z.Termin.ToString("dd.MM.yyyy   HH:mm"), z.Nazwa, z.Instruktor, z.Sala, $"{klub.Uczestnicy(z.Id).Count} / {z.Limit}");
                tabela.Rows[i].Tag = z;
                if (z.Id == wybrane) tabela.CurrentCell = tabela.Rows[i].Cells[0];
            }
            podtytul.Text = "Grafik grupowy    /    Wybierz termin z listy";
        }
        else
        {
            Kolumny("Data i godzina", "Klient", "Rodzaj karnetu");
            foreach (var w in klub.Historia()) tabela.Rows.Add(w.Data, w.Klient, w.Karnet);
            podtytul.Text = $"Od najnowszych    /    Liczba wejść: {tabela.Rows.Count}";
        }
        stan.Text = tabela.Rows.Count == 0 ? "Brak wyników." : "";
    }

    private void Edytuj(Klient? k)
    {
        using var f = new Formularz(k == null ? "Nowy klient" : "Edycja klienta");
        var nazwa = f.PoleTekstowe("Imię i nazwisko", k?.Nazwa ?? "");
        var tel = f.PoleTekstowe("Telefon", k?.Telefon ?? "");
        if (f.Pokaz(this, () => Proba(() => klub.ZapiszKlienta(k?.Id ?? 0, nazwa.Text, tel.Text))))
        {
            szukaj.Clear();
            Odswiez(k?.Id ?? klub.Klienci().Max(x => x.Id));
        }
    }

    private void Usun()
    {
        var k = Wybrany<Klient>();
        if (MessageBox.Show($"Usunąć klienta {k.Nazwa} i jego karnety?", "Potwierdzenie", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        klub.Usun(k.Id);
        Odswiez();
    }

    private void Wejscie()
    {
        var k = Wybrany<Klient>();
        if (MessageBox.Show($"Zarejestrować wejście?\n{k}", "Recepcja", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        klub.Wejscie(k.Id);
        Odswiez(k.Id);
        stan.ForeColor = Akcent;
        stan.Text = $"Zarejestrowano wejście    /    {k.Nazwa}    /    {DateTime.Now:HH:mm:ss}";
    }

    private void Karnet()
    {
        var k = Wybrany<Klient>();
        using var f = new Formularz(k.Nazwa);
        var typ = f.Wiersz("Rodzaj karnetu na miesiąc", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        typ.Items.AddRange(["Miesięczny bez limitu", "Pakiet 8 wejść"]);
        typ.SelectedIndex = 0;
        if (f.Pokaz(this, () => Proba(() => klub.Wydaj(k.Id, typ.SelectedIndex == 1)))) Odswiez(k.Id);
    }

    private void DodajZajecia()
    {
        using var f = new Formularz("Nowe zajęcia");
        var nazwa = f.PoleTekstowe("Nazwa zajęć");
        var trener = f.PoleTekstowe("Instruktor");
        var sala = f.PoleTekstowe("Sala");
        var data = f.Wiersz("Termin", new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy HH:mm", Value = DateTime.Today.AddDays(1).AddHours(17) });
        var limit = f.Wiersz("Liczba miejsc", new NumericUpDown { Minimum = 1, Maximum = 200, Value = 12 });
        if (f.Pokaz(this, () => Proba(() => klub.DodajZajecia(nazwa.Text, trener.Text, sala.Text, data.Value, (int)limit.Value)))) Odswiez();
    }

    private void Lista(bool wypisz)
    {
        var z = Wybrany<Zajecia>();
        using var f = new Formularz(z.Nazwa + " · " + z.Termin.ToString("dd.MM HH:mm"));
        var osoby = f.Wiersz(wypisz ? "Uczestnicy — wybierz osobę do wypisania" : "Wybierz klienta", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        if (wypisz)
            foreach (var u in klub.Uczestnicy(z.Id)) osoby.Items.Add(new Klient(u.Id, u.Nazwa, ""));
        else
            foreach (var k in klub.Klienci()) osoby.Items.Add(k);
        if (osoby.Items.Count == 0) throw new InvalidOperationException("Lista jest pusta.");
        osoby.SelectedIndex = 0;
        if (f.Pokaz(this, () => Proba(() =>
        {
            long id = ((Klient)osoby.SelectedItem!).Id;
            if (wypisz) klub.Wypisz(z.Id, id);
            else klub.Zapisz(z, id);
        }), wypisz ? "Wypisz" : "Zapisz")) Odswiez(z.Id);
    }
}

