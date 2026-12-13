namespace Endorfina;

internal static class Styl
{
    public static readonly Color Tlo = Color.FromArgb(20, 20, 22);
    public static readonly Color Panel = Color.FromArgb(35, 35, 38);
    public static readonly Color Akcent = Color.FromArgb(205, 253, 85);
    public static readonly Color Szary = Color.FromArgb(183, 184, 190);

    public static T Dodaj<T>(Control parent, T element, int x, int y, int w, int h) where T : Control
    {
        element.SetBounds(x, y, w, h);
        parent.Controls.Add(element);
        return element;
    }

    public static Label Tekst(Control parent, string tekst, int x, int y, int width, int size = 10) =>
        Dodaj(parent, new Label
        {
            Text = tekst,
            ForeColor = size > 10 ? Color.White : Szary,
            Font = new Font("Segoe UI", size, size > 10 ? FontStyle.Bold : FontStyle.Regular),
            TextAlign = ContentAlignment.MiddleLeft
        }, x, y, width, size * 2 + 12);

    public static Button Przycisk(Control parent, string tekst, int x, int y, int w, Action klik, bool glowne = false)
    {
        var b = Dodaj(parent, new Button
        {
            Text = tekst,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            BackColor = glowne ? Akcent : Panel,
            ForeColor = glowne ? Tlo : Color.White
        }, x, y, w, 40);
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = glowne ? Color.FromArgb(224, 255, 150) : Color.FromArgb(56, 56, 60);
        b.Click += (_, _) => klik();
        return b;
    }

    public static TextBox Pole(Control parent, int x, int y, int w) =>
        Dodaj(parent, new TextBox
        {
            BackColor = Panel,
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 13),
            MaxLength = 65
        }, x, y, w, 34);
}

internal class Logo : Control
{
    private int skos;
    public Logo() => DoubleBuffered = true;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        skos = (e.X - Width / 2) / 5;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        skos = 0;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var pen = new Pen(Styl.Akcent, 4);
        g.DrawLines(pen, new Point[]{new(43-skos,16),new(32+skos,5),new(10+skos,11),
            new(5-skos,32),new(19-skos,46),new(39-skos,40),new(43-skos,30)});
        g.DrawLine(pen, 21, 24, 47, 24);
    }
}
