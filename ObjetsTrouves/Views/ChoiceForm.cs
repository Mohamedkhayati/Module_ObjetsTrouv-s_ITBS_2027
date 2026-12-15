using ObjetsTrouves.Models;

namespace ObjetsTrouves.Views;
public partial class ChoiceForm : Form
{
    public TypeAnnonce SelectedType { get; private set; }

    public ChoiceForm()
    {
        InitializeComponent();
        FormBorderStyle = FormBorderStyle.None;
        Ui.Round(this, 18);
        StyleOption(btnLost, "J’ai perdu un objet", "Indiquer ce que vous cherchez et le dernier lieu connu.");
        StyleOption(btnFound, "J’ai trouvé un objet", "Aider son propriétaire à le retrouver en toute sécurité.");
        btnLost.Click += (_, _) => Pick(TypeAnnonce.Perdu);
        btnFound.Click += (_, _) => Pick(TypeAnnonce.Trouve);
        lostIcon.Click += (_, _) => Pick(TypeAnnonce.Perdu);
        foundIcon.Click += (_, _) => Pick(TypeAnnonce.Trouve);
        Ui.Round(lostIcon, 9);
        Ui.Round(foundIcon, 9);
        btnClose.DialogResult = DialogResult.Cancel;
        CancelButton = btnClose;
        Ui.Round(icon, 12);
        Ui.Round(btnLost, 14);
        Ui.Round(btnFound, 14);
        Ui.Round(warning, 10);
    }

    private void StyleOption(Button button, string title, string note)
    {
        button.AccessibleName = title;
        button.Text = "";
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(247, 245, 255);
        button.Paint += (_, e) =>
        {
            int D(int n) => (int)Math.Round(n * DeviceDpi / 96d);
            using var bold = new Font("Segoe UI", 10f, FontStyle.Bold);
            using var body = new Font("Segoe UI", 9f);
            TextRenderer.DrawText(e.Graphics, title, bold, new Point(D(15), D(64)), button.ForeColor);
            TextRenderer.DrawText(e.Graphics, note, body, new Rectangle(D(15), D(89), button.Width - D(30), D(51)), Color.DimGray, TextFormatFlags.WordBreak);
            TextRenderer.DrawText(e.Graphics, "→", bold, new Point(button.Width - D(38), D(18)), Color.SlateGray);
        };
    }

    private void Pick(TypeAnnonce type)
    {
        SelectedType = type;
        DialogResult = DialogResult.OK;
        Close();
    }
}
