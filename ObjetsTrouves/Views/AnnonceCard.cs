using ObjetsTrouves.Models;

namespace ObjetsTrouves.Views;
public partial class AnnonceCard : UserControl
{
    public AnnonceCard()
    {
        InitializeComponent();
        placeholder.BringToFront();
        badge.BringToFront();
        Ui.Round(this, 12);
        Ui.Round(badge, 7);
        Ui.Round(btnDetails, 7);
        Resize += (_, _) => LayoutCard();
        Disposed += (_, _) => photo.Image?.Dispose();
        photo.Paint += (_, e) =>
        {
            if (photo.Image is not Image src || photo.Width == 0 || photo.Height == 0)
                return;
            double scale = Math.Max((double)photo.Width / src.Width, (double)photo.Height / src.Height);
            int w = (int)Math.Ceiling(src.Width * scale), h = (int)Math.Ceiling(src.Height * scale);
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(src, (photo.Width - w) / 2, (photo.Height - h) / 2, w, h);
        };
        LayoutCard();
    }

    private void LayoutCard()
    {
        int w = Math.Max(40, ClientSize.Width - 2 * title.Left);
        photo.Width = ClientSize.Width;
        placeholder.Width = w;
        category.Width = title.Width = desc.Width = meta.Width = btnDetails.Width = w;
    }

    public void Bind(SprintController app, Annonce item, Action open)
    {
        bool found = item.Type == TypeAnnonce.Trouve;
        badge.Text = found ? "Trouvé" : "Perdu";
        badge.BackColor = found ? Color.FromArgb(229, 246, 237) : Color.FromArgb(253, 241, 222);
        badge.ForeColor = found ? Color.FromArgb(18, 119, 87) : Color.FromArgb(161, 102, 24);
        category.Text = app.CategoryName(item.CategorieId).ToUpperInvariant();
        string first = item.Description.Replace('\r', ' ').Replace('\n', ' ').Split('.')[0].Trim();
        title.Text = first.Length > 37 ? first[..34] + "…" : first;
        if (title.Text.Length == 0)
            title.Text = string.IsNullOrWhiteSpace(item.SousCategorie) ? "Objet déclaré" : item.SousCategorie;
        title.AutoEllipsis = true;
        desc.Text = item.Description.StartsWith(first + ".") ? item.Description[(first.Length + 1)..].Trim() : item.Description;
        if (desc.Text.Length == 0 || desc.Text == title.Text)
            desc.Text = item.SousCategorie;
        desc.AutoEllipsis = true;
        meta.Text = $"⌖ {app.ZoneName(item.ZoneId)}  ·  {item.DateObjet:dd/MM/yy HH:mm}";
        meta.AutoEllipsis = true;
        placeholder.Text = item.Sensible ? "Objet sensible · photo privée" : "Aucune photo";
        if (!item.Sensible && item.Photos.Count > 0)
        {
            try
            {
                Ui.Image(photo, app.Photos.Preview(item.Photos[0]));
                placeholder.Visible = false;
            }
            catch
            {
                placeholder.Text = "Photo indisponible";
            }
        }

        btnDetails.Click += (_, _) => open();
    }
}
