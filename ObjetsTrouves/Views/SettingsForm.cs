using ObjetsTrouves.Models;

namespace ObjetsTrouves.Views;
public partial class SettingsForm : Form
{
    private SprintController? service;
    private Guid categoryId, zoneId;
    private bool loading;
    public SettingsForm()
    {
        InitializeComponent();
        Ui.Fit(this);
        foreach (var control in new Control[]
        {
            btnNewCat,
            btnSaveCat,
            btnDisableCat,
            btnNewZone,
            btnSaveZone,
            btnDisableZone,
            btnClose
        }

        )
            Ui.Round(control, 9);
    }

    public SettingsForm(SprintController app) : this()
    {
        service = app;
        Ui.Grid(gridCat, "Catégorie", "Sensible", "Actif");
        Ui.Grid(gridZone, "Zone", "Type", "Actif");
        cmbType.Items.AddRange(new object[] { "Bloc", "Salle", "Cafétéria", "Bibliothèque", "Parking", "Autre" });
        gridCat.CellClick += (_, _) => SelectCat();
        gridZone.CellClick += (_, _) => SelectZone();
        gridCat.SelectionChanged += (_, _) => SelectCat();
        gridZone.SelectionChanged += (_, _) => SelectZone();
        btnNewCat.Click += (_, _) => NewCat();
        btnNewZone.Click += (_, _) => NewZone();
        btnSaveCat.Click += (_, _) => SaveCat(false);
        btnDisableCat.Click += (_, _) => SaveCat(true);
        btnSaveZone.Click += (_, _) => SaveZone(false);
        btnDisableZone.Click += (_, _) => SaveZone(true);
        btnClose.Click += (_, _) => Close();
        RefreshLists();
        NewCat();
        NewZone();
    }

    private void RefreshLists()
    {
        if (service == null)
            return;
        loading = true;
        try
        {
            gridCat.Rows.Clear();
            foreach (var c in service.Categories(true))
            {
                int i = gridCat.Rows.Add(c.NomFr, c.Sensible ? "Oui" : "Non", c.Active ? "Oui" : "Non");
                gridCat.Rows[i].Tag = c;
            }

            gridZone.Rows.Clear();
            foreach (var z in service.Zones(true))
            {
                int i = gridZone.Rows.Add(z.Nom, z.Type, z.Active ? "Oui" : "Non");
                gridZone.Rows[i].Tag = z;
            }

            gridCat.ClearSelection();
            gridZone.ClearSelection();
        }
        finally
        {
            loading = false;
        }
    }

    private void SelectCat()
    {
        if (!loading && gridCat.CurrentRow?.Tag is Categorie c && gridCat.CurrentRow.Selected)
        {
            categoryId = c.Id;
            txtFr.Text = c.NomFr;
            txtAr.Text = c.NomAr;
            txtEn.Text = c.NomEn;
            txtIcon.Text = c.Icone;
            numDays.Value = c.ConservationJours;
            chkSensitive.Checked = c.Sensible;
            chkCatActive.Checked = c.Active;
            txtSubs.Text = c.SousCategories;
            txtFields.Text = c.ChampsSpecifiques;
            btnDisableCat.Enabled = c.Active;
        }
    }

    private void SelectZone()
    {
        if (!loading && gridZone.CurrentRow?.Tag is Zone z && gridZone.CurrentRow.Selected)
        {
            zoneId = z.Id;
            txtZone.Text = z.Nom;
            cmbType.SelectedItem = z.Type;
            chkZoneActive.Checked = z.Active;
            btnDisableZone.Enabled = z.Active;
        }
    }

    private void NewCat()
    {
        categoryId = Guid.Empty;
        gridCat.ClearSelection();
        txtFr.Clear();
        txtAr.Clear();
        txtEn.Clear();
        txtIcon.Clear();
        txtSubs.Clear();
        txtFields.Clear();
        numDays.Value = 30;
        chkSensitive.Checked = false;
        chkCatActive.Checked = true;
        btnDisableCat.Enabled = false;
    }

    private void NewZone()
    {
        zoneId = Guid.Empty;
        gridZone.ClearSelection();
        txtZone.Clear();
        cmbType.SelectedIndex = 0;
        chkZoneActive.Checked = true;
        btnDisableZone.Enabled = false;
    }

    private void SaveCat(bool disable)
    {
        if (service == null)
            return;
        try
        {
            if (disable)
            {
                if (categoryId == Guid.Empty)
                    return;
                var c = service.Categories(true).Single(x => x.Id == categoryId);
                c.Active = false;
                service.SaveCategory(c);
            }
            else
                service.SaveCategory(new() { Id = categoryId == Guid.Empty ? Guid.NewGuid() : categoryId, NomFr = txtFr.Text, NomAr = txtAr.Text, NomEn = txtEn.Text, Icone = txtIcon.Text, Sensible = chkSensitive.Checked, Active = chkCatActive.Checked, ConservationJours = (int)numDays.Value, SousCategories = txtSubs.Text, ChampsSpecifiques = txtFields.Text });
            RefreshLists();
            NewCat();
            status.Text = "Catégorie enregistrée. Les annonces historiques sont conservées.";
        }
        catch (Exception e)
        {
            Ui.Error(e);
        }
    }

    private void SaveZone(bool disable)
    {
        if (service == null)
            return;
        try
        {
            if (disable)
            {
                if (zoneId == Guid.Empty)
                    return;
                var z = service.Zones(true).Single(x => x.Id == zoneId);
                z.Active = false;
                service.SaveZone(z);
            }
            else
                service.SaveZone(new() { Id = zoneId == Guid.Empty ? Guid.NewGuid() : zoneId, Nom = txtZone.Text, Type = cmbType.Text, Active = chkZoneActive.Checked });
            RefreshLists();
            NewZone();
            status.Text = "Zone enregistrée. Les annonces historiques sont conservées.";
        }
        catch (Exception e)
        {
            Ui.Error(e);
        }
    }
}
