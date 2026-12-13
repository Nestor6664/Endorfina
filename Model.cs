namespace Endorfina;

public record Klient(long Id, string Nazwa, string Telefon)
{
    public override string ToString() => $"FC-{Id:000}   {Nazwa}";
}

public record Zajecia(long Id, string Nazwa, string Instruktor, string Sala, DateTime Termin, int Limit);
public record Uczestnik(long Id, string Nazwa);
public record Wizyta(string Data, string Klient, string Karnet);

public abstract class Karnet(long id, DateTime koniec)
{
    public long Id { get; } = id;
    public DateTime Koniec { get; } = koniec;
    public abstract string Nazwa { get; }
    public virtual string Stan => Koniec < DateTime.Today ? "Wygasł" : "Aktywny";

    public void Sprawdz()
    {
        if (Stan != "Aktywny")
            throw new InvalidOperationException("Odmowa wejścia. " + Stan);
    }
}

public class Miesieczny(long id, DateTime koniec) : Karnet(id, koniec)
{
    public override string Nazwa => "Miesięczny";
}

public class Wejsciowy(long id, DateTime koniec, int pozostalo) : Karnet(id, koniec)
{
    public int Pozostalo { get; } = pozostalo;
    public override string Nazwa => $"8 wejść · zostało {Pozostalo}";
    public override string Stan => Pozostalo <= 0 ? "Brak wejść" : base.Stan;
}
