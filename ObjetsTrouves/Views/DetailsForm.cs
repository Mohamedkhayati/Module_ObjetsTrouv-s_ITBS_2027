using ObjetsTrouves.Models;

namespace ObjetsTrouves.Views;
public partial class DetailsForm : Form
{
    private SprintController? service;
    private Annonce? item;
    private int index;
    public DetailsForm()
    {
        InitializeComponent();
        Ui.Fit(this);
        foreach (var control in new Control[]
        {
            preview,
            btnPrev,
            btnNext,
            btnClose
        }

        )
            Ui.Round(control, 9);
    }

    public DetailsForm(SprintController app, Annonce a) : this()
    {
        service = app;
        item = a;
        heading.Text = (a.Type == TypeAnnonce.Trouve ? "Objet trouvé" : "Objet perdu") + "  •  " + a.Statut;
        meta.Text = $"{app.CategoryName(a.CategorieId)} / {a.SousCategorie}   |   {app.ZoneName(a.ZoneId)}\n{a.DateObjet:dd/MM/yyyy HH:mm}   |   Réf. {a.Id.ToString()[..8]}";
        description.Text = a.Description + "\r\n\r\n" + string.Join("\r\n", a.Champs.Select(x => $"{x.Key} : {x.Value}")) + (a.Type == TypeAnnonce.Trouve ? "\r\nDépôt : " + a.Depot : "") + (a.Sensible ? "\r\nObjet sensible : adressez-vous au point de collecte." : "");
        btnPrev.Click += (_, _) =>
        {
            index--;
            ShowPhoto();
        };
        btnNext.Click += (_, _) =>
        {
            index++;
            ShowPhoto();
        };
        btnClose.Click += (_, _) => Close();
        FormClosed += (_, _) => Ui.Image(preview, null);
        ShowPhoto();
    }

    private void ShowPhoto()
    {
        if (item == null || service == null)
            return;
        var n = item.Sensible ? 0 : item.Photos.Count;
        index = Math.Clamp(index, 0, Math.Max(0, n - 1));
        btnPrev.Enabled = n > 0 && index > 0;
        btnNext.Enabled = n > 0 && index < n - 1;
        try
        {
            Ui.Image(preview, n > 0 ? service.Photos.Preview(item.Photos[index], true) : null);
            photoStatus.Text = item.Sensible ? "Photo privée — objet sensible" : n == 0 ? "Aucune photo" : $"Photo {index + 1} / {n}";
        }
        catch (Exception e)
        {
            photoStatus.Text = e.Message;
        }
    }
}
