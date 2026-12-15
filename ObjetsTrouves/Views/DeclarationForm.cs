using ObjetsTrouves.Models;

namespace ObjetsTrouves.Views;
public partial class DeclarationForm : Form
{
    private SprintController? service;
    private TypeAnnonce type;
    private Guid id = Guid.NewGuid();
    private readonly List<Photo> photos = new();
    private readonly Dictionary<string, string> cachedHashes = new();
    private const string Stored = "[réponse protégée]";
    private readonly System.Windows.Forms.Timer autosave = new()
    {
        Interval = 3000
    };
    private bool pending, done, initializing, dirty;
    private int retryTicks;
    public Guid PublishedId { get; private set; }

    public DeclarationForm()
    {
        InitializeComponent();
        Ui.Fit(this);
        foreach (var control in new Control[]
        {
            leftCard,
            rightCard,
            preview,
            btnAdd,
            btnCamera,
            btnReplace,
            btnRemove,
            btnUp,
            btnDown,
            btnCancel,
            btnDraft,
            btnPublish
        }

        )
            Ui.Round(control, 9);
    }

    public DeclarationForm(SprintController app, TypeAnnonce t) : this()
    {
        service = app;
        type = t;
        initializing = true;
        heading.Text = t == TypeAnnonce.Trouve ? "Déclarer un objet trouvé" : "Déclarer un objet perdu";
        Ui.Grid(gridFields, "Champ", "Valeur");
        gridFields.Columns[0].ReadOnly = true;
        Ui.Grid(gridQuestions, "Question", "Réponse");
        gridQuestions.Rows.Add(3);
        cmbCategory.Items.AddRange(app.Categories().Cast<object>().ToArray());
        if (t == TypeAnnonce.Perdu)
            cmbZone.Items.Add("Inconnue");
        cmbZone.Items.AddRange(app.Zones().Cast<object>().ToArray());
        cmbDepot.Items.AddRange(new object[] { SprintController.Garde, SprintController.PointCollecte });
        cmbCategory.SelectedIndex = -1;
        cmbZone.SelectedIndex = t == TypeAnnonce.Perdu ? 0 : -1;
        cmbDepot.SelectedIndex = 0;
        dateObject.Value = DateTime.Now;
        bool found = t == TypeAnnonce.Trouve;
        cmbDepot.Visible = ldepot.Visible = qTitle.Visible = qHint.Visible = gridQuestions.Visible = found;
        photoTitle.Text = found ? "PHOTOS *  (1 À 3)" : "PHOTO  (FACULTATIVE)";
        lz.Text = found ? "Zone *" : "Zone probable";
        cmbCategory.SelectedIndexChanged += (_, _) =>
        {
            UpdateCategory();
            Changed();
        };
        cmbSub.SelectedIndexChanged += (_, _) => Changed();
        cmbZone.SelectedIndexChanged += (_, _) => Changed();
        cmbDepot.SelectedIndexChanged += (_, _) => Changed();
        dateObject.ValueChanged += (_, _) => Changed();
        txtDescription.TextChanged += (_, _) =>
        {
            charCount.Text = $"{txtDescription.Text.Length} / 1000";
            Changed();
        };
        gridFields.CellValueChanged += (_, _) => Changed();
        gridQuestions.CellValueChanged += (_, _) => Changed();
        listPhotos.SelectedIndexChanged += (_, _) => Preview();
        btnAdd.Click += (_, _) => Import(false, false);
        btnCamera.Click += (_, _) => Import(false, true);
        btnReplace.Click += (_, _) => Import(true, false);
        btnRemove.Click += (_, _) => Remove();
        btnUp.Click += (_, _) => MovePhoto(-1);
        btnDown.Click += (_, _) => MovePhoto(1);
        btnPublish.Click += (_, _) => Publish();
        btnDraft.Click += (_, _) =>
        {
            try
            {
                SaveDraft();
                status.Text = "Brouillon enregistré.";
            }
            catch (Exception e)
            {
                Ui.Error(e);
            }
        };
        btnCancel.Click += (_, _) => Close();
        FormClosing += OnDraftClosing;
        Disposed += (_, _) =>
        {
            autosave.Stop();
            autosave.Dispose();
            preview.Image?.Dispose();
        };
        Restore();
        initializing = false;
        RefreshPhotos();
        autosave.Tick += (_, _) => AutoSave();
        Shown += (_, _) => autosave.Start();
    }

    private void Changed()
    {
        if (!initializing)
        {
            dirty = true;
            pending = false;
            retryTicks = 0;
            status.Text = "Modifications en cours…";
        }
    }

    private void UpdateCategory()
    {
        var c = cmbCategory.SelectedItem as Categorie;
        cmbSub.Items.Clear();
        gridFields.Rows.Clear();
        if (c != null)
        {
            cmbSub.Items.AddRange(SprintController.Items(c.SousCategories).Cast<object>().ToArray());
            foreach (var f in SprintController.Items(c.ChampsSpecifiques))
                if (!c.Sensible)
                    gridFields.Rows.Add(f, "");
        }

        if (cmbSub.Items.Count > 0)
            cmbSub.SelectedIndex = 0;
        bool sensitiveObject = c?.Sensible == true;
        if (sensitiveObject && type == TypeAnnonce.Trouve)
            cmbDepot.SelectedItem = SprintController.PointCollecte;
        cmbDepot.Enabled = !sensitiveObject;
        gridFields.Enabled = !sensitiveObject;
        sensitive.Text = sensitiveObject ? (type == TypeAnnonce.Trouve ? "Objet sensible : dépôt obligatoire au point de collecte. Photo non publique." : "Objet sensible : rendez-vous au point de collecte. N’indiquez aucune donnée personnelle.") : "";
        ldesc.Text = sensitiveObject ? "Description * (sans identité ni coordonnées)" : "Description *";
    }

    private void Restore()
    {
        var draft = service!.LoadDraft(type);
        if (draft == null)
            return;
        var a = draft.Annonce;
        try
        {
            if (service.IsPublished(a.Id))
            {
                service.ClearDraft(type);
                return;
            }
        }
        catch (Microsoft.Data.SqlClient.SqlException)
        { /* Brouillon local utilisable si le serveur se déconnecte. */
        }

        id = a.Id;
        cmbCategory.SelectedItem = cmbCategory.Items.Cast<Categorie>().FirstOrDefault(x => x.Id == a.CategorieId);
        UpdateCategory();
        if (cmbSub.Items.Contains(a.SousCategorie))
            cmbSub.SelectedItem = a.SousCategorie;
        if (a.ZoneId.HasValue)
            cmbZone.SelectedItem = cmbZone.Items.OfType<Zone>().FirstOrDefault(z => z.Id == a.ZoneId);
        else if (type == TypeAnnonce.Perdu)
            cmbZone.SelectedIndex = 0;
        dateObject.Value = a.DateObjet;
        txtDescription.Text = a.Description;
        if (cmbDepot.Enabled && cmbDepot.Items.Contains(a.Depot))
            cmbDepot.SelectedItem = a.Depot;
        foreach (DataGridViewRow r in gridFields.Rows)
        {
            string key = Convert.ToString(r.Cells[0].Value) ?? "";
            if (a.Champs.TryGetValue(key, out var value))
                r.Cells[1].Value = value;
        }

        for (int i = 0; i < a.Questions.Count && i < 3; i++)
        {
            var q = a.Questions[i];
            gridQuestions.Rows[i].Cells[0].Value = q.Texte;
            if (q.ReponseHash.Length > 0)
            {
                gridQuestions.Rows[i].Cells[1].Value = Stored;
                cachedHashes[i + ":" + Stored] = q.ReponseHash;
            }
        }

        photos.AddRange(a.Photos.Where(service.Photos.Exists));
        pending = draft.EnvoiDemande;
        status.Text = pending ? "Envoi en attente — reprise automatique." : "Brouillon récupéré.";
    }

    private Annonce Snapshot(bool strict)
    {
        gridFields.EndEdit();
        gridQuestions.EndEdit();
        var a = Annonce.Create(type);
        a.Id = id;
        a.CategorieId = (cmbCategory.SelectedItem as Categorie)?.Id ?? Guid.Empty;
        a.SousCategorie = cmbSub.Text;
        a.ZoneId = (cmbZone.SelectedItem as Zone)?.Id;
        a.DateObjet = dateObject.Value;
        a.Description = txtDescription.Text;
        a.Depot = cmbDepot.Text;
        a.Photos = photos.ToList();
        foreach (DataGridViewRow r in gridFields.Rows)
        {
            var key = Convert.ToString(r.Cells[0].Value) ?? "";
            var value = (Convert.ToString(r.Cells[1].Value) ?? "").Trim();
            if (key.Length > 0 && value.Length > 0)
                a.Champs[key] = value;
        }

        if (type == TypeAnnonce.Trouve)
            for (int i = 0; i < 3; i++)
            {
                string q = (Convert.ToString(gridQuestions.Rows[i].Cells[0].Value) ?? "").Trim();
                string answer = (Convert.ToString(gridQuestions.Rows[i].Cells[1].Value) ?? "").Trim();
                if (q.Length == 0 && answer.Length == 0)
                    continue;
                if (strict && (q.Length == 0 || answer.Length == 0))
                    throw new InvalidOperationException("Complétez chaque question avec sa réponse.");
                string hash = "";
                if (answer.Length > 0)
                {
                    string k = i + ":" + answer;
                    if (!cachedHashes.TryGetValue(k, out var savedHash))
                    {
                        if (answer == Stored)
                            throw new InvalidOperationException("Saisissez une réponse valide.");
                        hash = SprintController.Hash(answer);
                        cachedHashes[k] = hash;
                    }
                    else
                        hash = savedHash;
                }

                a.Questions.Add(new() { Texte = q, ReponseHash = hash });
            }

        return a;
    }

    private void SaveDraft()
    {
        if (service == null || done)
            return;
        var a = Snapshot(false);
        service.SaveDraft(new() { Annonce = a, EnvoiDemande = pending });
        dirty = false;
    }

    private void AutoSave()
    {
        if (done)
            return;
        try
        {
            if (dirty)
                SaveDraft();
            if (pending && ++retryTicks >= 5)
            {
                retryTicks = 0;
                Publish();
            }
        }
        catch (Exception e)
        {
            status.Text = "Brouillon non enregistré : " + e.Message;
        }
    }

    private void Publish()
    {
        if (service == null || done)
            return;
        try
        {
            var a = Snapshot(true);
            if (cmbCategory.SelectedItem is not Categorie selected)
                throw new InvalidOperationException("Sélectionnez une catégorie.");
            a.Valider(selected, DateTime.Now);
            pending = true;
            service.SaveDraft(new() { Annonce = a, EnvoiDemande = true });
            service.Publish(a);
            done = true;
            autosave.Stop();
            PublishedId = a.Id;
            try
            {
                service.ClearDraft(type);
            }
            catch (Exception ex) when (ex is IOException || ex is Microsoft.Data.SqlClient.SqlException || ex is UnauthorizedAccessException)
            {
            };
            MessageBox.Show(this, "Votre annonce a été publiée.", "Publication confirmée", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception e)
        {
            if (e is IOException || e is UnauthorizedAccessException || e is Microsoft.Data.SqlClient.SqlException)
            {
                pending = true;
                status.Text = "Envoi en attente. Nouvelle tentative automatique.";
                try
                {
                    SaveDraft();
                }
                catch
                {
                }
            }
            else
            {
                pending = false;
                status.Text = e.Message;
                try
                {
                    SaveDraft();
                }
                catch
                {
                }

                Ui.Error(e);
            }
        }
    }

    private void OnDraftClosing(object? sender, FormClosingEventArgs e)
    {
        if (done || service == null)
            return;
        try
        {
            if (dirty || pending)
                SaveDraft();
        }
        catch (Exception ex)
        {
            if (MessageBox.Show("Le brouillon n’a pas été enregistré : " + ex.Message + "\nFermer quand même ?", "Brouillon", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                e.Cancel = true;
        }
    }

    private void Import(bool replace, bool camera)
    {
        if (service == null)
            return;
        int index = listPhotos.SelectedIndex;
        if (replace && index < 0)
            return;
        if (!replace && photos.Count >= (type == TypeAnnonce.Trouve ? 3 : 1))
        {
            Ui.Error(new InvalidOperationException("Nombre maximal de photos atteint."));
            return;
        }

        try
        {
            Photo photo;
            if (camera)
            {
                using var f = new CameraForm();
                if (f.ShowDialog(this) != DialogResult.OK || f.Captured == null)
                    return;
                photo = service.Photos.Import(f.Captured);
            }
            else
            {
                using var dialog = new OpenFileDialog
                {
                    Filter = "Images|*.jpg;*.jpeg;*.png;*.webp;*.heic;*.heif|Tous les fichiers|*.*",
                    Title = "Choisir une photo"
                };
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                photo = service.Photos.Import(dialog.FileName);
            }

            Photo? previous = replace ? photos[index] : null;
            if (replace)
            {
                photos[index] = photo;
            }
            else
            {
                photos.Add(photo);
                index = photos.Count - 1;
            }

            Changed();
            RefreshPhotos(index);
            SaveDraft();
            if (previous != null)
                service.DeleteUnreferenced(previous);
        }
        catch (Exception e)
        {
            Ui.Error(e);
        }
    }

    private void Remove()
    {
        int i = listPhotos.SelectedIndex;
        if (i < 0)
            return;
        var previous = photos[i];
        photos.RemoveAt(i);
        Changed();
        RefreshPhotos(Math.Min(i, photos.Count - 1));
        try
        {
            SaveDraft();
            service!.DeleteUnreferenced(previous);
        }
        catch (Exception e)
        {
            Ui.Error(e);
        }
    }

    private void MovePhoto(int delta)
    {
        int i = listPhotos.SelectedIndex, j = i + delta;
        if (i < 0 || j < 0 || j >= photos.Count)
            return;
        (photos[i], photos[j]) = (photos[j], photos[i]);
        Changed();
        RefreshPhotos(j);
        try
        {
            SaveDraft();
        }
        catch (Exception e)
        {
            Ui.Error(e);
        }
    }

    private void RefreshPhotos(int index = 0)
    {
        listPhotos.Items.Clear();
        for (int i = 0; i < photos.Count; i++)
            listPhotos.Items.Add($"Photo {i + 1}   •   {(i == 0 ? "Principale" : "Secondaire")}");
        if (photos.Count > 0)
            listPhotos.SelectedIndex = Math.Clamp(index, 0, photos.Count - 1);
        Preview();
    }

    private void Preview()
    {
        int i = listPhotos.SelectedIndex;
        try
        {
            Ui.Image(preview, i >= 0 && i < photos.Count ? service!.Photos.Preview(photos[i]) : null);
        }
        catch (Exception e)
        {
            status.Text = e.Message;
        }

        btnReplace.Enabled = btnRemove.Enabled = i >= 0;
        btnUp.Enabled = i > 0;
        btnDown.Enabled = i >= 0 && i < photos.Count - 1;
        btnAdd.Enabled = btnCamera.Enabled = photos.Count < (type == TypeAnnonce.Trouve ? 3 : 1);
    }
}
