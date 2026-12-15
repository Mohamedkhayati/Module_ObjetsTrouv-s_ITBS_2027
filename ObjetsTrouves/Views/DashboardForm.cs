using ObjetsTrouves.Models;

namespace ObjetsTrouves.Views;
public partial class DashboardForm : Form
{
    private SprintController? service;
    private TypeAnnonce? filter;
    private List<Annonce> all = new();
    private bool arranging;
    private readonly TextBox quick = new()
    {
        BorderStyle = BorderStyle.None,
        PlaceholderText = "Rechercher dans les annonces affichées…",
        AccessibleName = "Filtrer les annonces"
    };
    private readonly Panel searchBox = new()
    {
        BackColor = Color.White
    };
    public DashboardForm()
    {
        InitializeComponent();
    }

    public DashboardForm(SprintController app) : this()
    {
        service = app;
        DoubleBuffered = true;
        scopeHint.Visible = false;
        content.Controls.Add(searchBox);
        searchBox.Controls.Add(quick);
        Ui.Round(searchBox, 9);
        quick.TextChanged += (_, _) => RenderCards();
        quick.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                quick.Clear();
                e.SuppressKeyPress = true;
            }
        };
        heroKicker.BackColor = heroTitle.BackColor = heroText.BackColor = Color.Transparent;
        hero.Paint += PaintHero;
        hero.Resize += (_, _) => hero.Invalidate();
        heroIcon.Visible = false;
        btnHome.Click += (_, _) =>
        {
            quick.Clear();
            scroll.AutoScrollPosition = Point.Empty;
        };
        btnObjects.Click += (_, _) =>
        {
            quick.Clear();
            scroll.AutoScrollPosition = Point.Empty;
        };
        bool admin = app.Session?.Role == Role.Administrateur;
        sessionLabel.Text = app.Session?.Nom + "\n" + (admin ? "Administrateur" : "Espace Étudiant");
        btnAdmin.Visible = admin;
        btnDeclare.Visible = btnSideDeclare.Visible = btnDemo.Visible = !admin;
        btnMine.Visible = btnClaims.Visible = false;
        btnAdmin.Top = btnSideDeclare.Top;
        if (admin)
        {
            module.Text = "Administration";
            eyebrow.Text = "A D M I N I S T R A T I O N";
        }

        btnMine.Text = "▤   Mes annonces (S2)";
        btnClaims.Text = "♧   Réclamations (S2)";
        btnHome.Click += (_, _) =>
        {
            filter = null;
            Reload();
        };
        btnObjects.Click += (_, _) =>
        {
            filter = null;
            Reload();
        };
        btnDeclare.Click += (_, _) => Choose();
        btnSideDeclare.Click += (_, _) => Choose();
        btnLogout.Click += (_, _) => Close();
        btnAdmin.Click += (_, _) =>
        {
            try
            {
                using var f = new SettingsForm(app);
                f.ShowDialog(this);
                Reload();
            }
            catch (Exception e)
            {
                Ui.Error(e);
            }
        };
        btnAll.Click += (_, _) => SetFilter(null);
        btnFound.Click += (_, _) => SetFilter(TypeAnnonce.Trouve);
        btnLost.Click += (_, _) => SetFilter(TypeAnnonce.Perdu);
        btnDemo.Click += (_, _) => LoadExamples();
        foreach (var p in new Control[]
        {
            logo,
            btnObjects,
            btnDeclare,
            tip,
            btnLogout,
            hero,
            heroIcon,
            statActive,
            statFound,
            statLost,
            iconActive,
            iconFound,
            iconLost,
            btnAll,
            btnFound,
            btnLost,
            btnDemo,
            empty
        }

        )
            Ui.Round(p, 12);
        Resize += (_, _) => Arrange();
        Shown += (_, _) => Arrange();
        Reload();
    }

    private void Choose()
    {
        if (service?.Session?.Role != Role.Etudiant)
            return;
        using var choice = new ChoiceForm();
        if (choice.ShowDialog(this) == DialogResult.OK)
            Declare(choice.SelectedType);
    }

    private void Declare(TypeAnnonce type)
    {
        if (service == null)
            return;
        try
        {
            using var f = new DeclarationForm(service, type);
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                filter = type;
                quick.Clear();
                Reload();
                var a = all.FirstOrDefault(x => x.Id == f.PublishedId);
                if (a != null)
                    Details(a);
            }
        }
        catch (Exception e)
        {
            Ui.Error(e);
        }
    }

    private void Details(Annonce a)
    {
        if (service == null)
            return;
        try
        {
            using var f = new DetailsForm(service, a);
            f.ShowDialog(this);
        }
        catch (Exception ex)
        {
            Ui.Error(ex);
        }
    }

    private void SetFilter(TypeAnnonce? type)
    {
        filter = type;
        RenderCards();
    }

    private void Reload()
    {
        if (service == null)
            return;
        try
        {
            all = service.List(TypeAnnonce.Trouve).Concat(service.List(TypeAnnonce.Perdu)).OrderByDescending(x => x.CreeLe).ToList();
            numActive.Text = all.Count(x => x.Statut == "OPEN").ToString();
            numFound.Text = all.Count(x => x.Type == TypeAnnonce.Trouve).ToString();
            numLost.Text = all.Count(x => x.Type == TypeAnnonce.Perdu).ToString();
            RenderCards();
        }
        catch (Exception e)
        {
            Ui.Error(e);
        }
    }

    private void RenderCards()
    {
        if (service == null)
            return;
        var list = all.Where(a => filter == null || a.Type == filter).Where(a => (a.Description + " " + a.SousCategorie + " " + string.Join(" ", a.Champs.Values)).Contains(quick.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList();
        empty.Text = all.Count == 0 ? "Aucune annonce pour le moment." : "Aucune annonce ne correspond à votre sélection.";
        cards.SuspendLayout();
        try
        {
            foreach (Control child in cards.Controls.Cast<Control>().ToArray())
                child.Dispose();
            foreach (var a in list)
            {
                var card = new AnnonceCard();
                card.Bind(service, a, () => Details(a));
                cards.Controls.Add(card);
            }

            empty.Visible = list.Count == 0;
            cards.Visible = list.Count > 0;
            count.Text = $"{list.Count} annonce{(list.Count > 1 ? "s" : "")} disponible{(list.Count > 1 ? "s" : "")}";
            btnAll.Text = "Tous";
            btnFound.Text = $"Trouvé {all.Count(a => a.Type == TypeAnnonce.Trouve)}";
            btnLost.Text = $"Perdu {all.Count(a => a.Type == TypeAnnonce.Perdu)}";
            Mark(btnAll, filter == null);
            Mark(btnFound, filter == TypeAnnonce.Trouve);
            Mark(btnLost, filter == TypeAnnonce.Perdu);
        }
        finally
        {
            cards.ResumeLayout();
        }

        Arrange();
    }

    private static void Mark(Button b, bool active)
    {
        b.BackColor = active ? Color.FromArgb(238, 234, 250) : Color.White;
        b.ForeColor = active ? Color.FromArgb(91, 70, 190) : Color.FromArgb(103, 108, 125);
    }

    private void Arrange()
    {
        if (arranging || IsDisposed)
            return;
        arranging = true;
        try
        {
            int D(int units) => (int)Math.Round(units * DeviceDpi / 96d);
            int side = D(232), head = D(82);
            sidebar.SetBounds(0, 0, side, ClientSize.Height);
            header.SetBounds(side, 0, Math.Max(1, ClientSize.Width - side), head);
            scroll.SetBounds(side, head, header.Width, Math.Max(1, ClientSize.Height - head));
            sessionLabel.Top = sidebar.Height - D(110);
            btnLogout.Top = sidebar.Height - D(53);
            tip.Visible = sidebar.Height >= D(685);
            btnDeclare.Left = header.Width - D(230);
            heading.Width = Math.Max(1, btnDeclare.Left - heading.Left - D(10));
            int w = Math.Max(D(575), scroll.Width - D(60) - SystemInformation.VerticalScrollBarWidth);
            int columns = w >= D(885) ? 3 : w >= D(570) ? 2 : 1;
            int rows = (cards.Controls.Count + columns - 1) / columns;
            int gap = D(14);
            int cw = (w - gap * (columns - 1)) / columns;
            cards.SuspendLayout();
            for (int i = 0; i < cards.Controls.Count; i++)
            {
                var card = cards.Controls[i];
                card.Margin = new Padding(0, 0, (i + 1) % columns == 0 ? 0 : gap, D(16));
                card.Size = new Size(cw, D(370));
            }

            cards.ResumeLayout();
            cards.Height = Math.Max(D(145), rows * (D(370) + D(16)) + D(4));
            int h = D(447) + cards.Height + D(18);
            scroll.AutoScrollMinSize = new Size(w + D(60), h + D(48));
            content.SetBounds(D(30) + scroll.AutoScrollPosition.X, D(24) + scroll.AutoScrollPosition.Y, w, h);
            hero.Width = w;
            heroTitle.Width = heroText.Width = w - D(w < D(765) ? 55 : 225);
            heroKicker.Width = w - D(55);
            int sw = (w - D(28)) / 3;
            var stats = new[]
            {
                statActive,
                statFound,
                statLost
            };
            var nums = new[]
            {
                numActive,
                numFound,
                numLost
            };
            var labels = new[]
            {
                labelActive,
                labelFound,
                labelLost
            };
            for (int i = 0; i < 3; i++)
            {
                stats[i].SetBounds(i * (sw + gap), D(190), sw, D(74));
                nums[i].Width = labels[i].Width = sw - D(70);
            }

            btnAll.Left = w - D(282);
            btnLost.Left = w - D(186);
            btnFound.Left = w - D(90);
            explore.Width = exploreSub.Width = w - D(290);
            btnDemo.Left = w - D(238);
            searchBox.SetBounds(0, D(365), w - (service?.Session?.Role == Role.Etudiant ? D(250) : 0), D(38));
            quick.SetBounds(D(14), (searchBox.Height - quick.PreferredHeight) / 2, searchBox.Width - D(28), quick.PreferredHeight);
            count.Width = cards.Width = empty.Width = w;
        }
        finally
        {
            arranging = false;
        }
    }

    private void PaintHero(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        if (hero.Width < 2 || hero.Height < 2)
            return;
        using var bg = new System.Drawing.Drawing2D.LinearGradientBrush(hero.ClientRectangle, Color.FromArgb(241, 236, 255), Color.FromArgb(231, 227, 255), 10f);
        g.FillRectangle(bg, hero.ClientRectangle);
        float scale = DeviceDpi / 96f;
        if (hero.Width / scale < 765)
            return;
        var state = g.Save();
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TranslateTransform(hero.Width - 120 * scale, hero.Height / 2f);
        g.ScaleTransform(scale, scale);
        using var ring = new Pen(Color.FromArgb(194, 184, 240), 1);
        g.RotateTransform(-24);
        g.DrawEllipse(ring, -100, -60, 200, 120);
        g.RotateTransform(68);
        g.DrawEllipse(ring, -92, -72, 184, 144);
        g.RotateTransform(-52);
        using var violet = new SolidBrush(Color.FromArgb(92, 72, 198));
        using var line = new Pen(Color.White, 3)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };
        g.FillEllipse(violet, -32, -32, 64, 64);
        g.DrawEllipse(line, -14, -14, 22, 22);
        g.DrawLine(line, 5, 5, 15, 15);
        g.FillEllipse(Brushes.White, 58, -52, 34, 34);
        g.FillEllipse(Brushes.White, -88, 28, 34, 34);
        line.Color = violet.Color;
        g.DrawLine(line, 69, -35, 81, -35);
        g.DrawLine(line, 75, -41, 75, -29);
        line.Color = Color.DarkOrange;
        g.DrawEllipse(line, -77, 39, 12, 12);
        g.Restore(state);
    }

    private void LoadExamples()
    {
        if (service == null)
            return;
        if (MessageBox.Show("Ajouter trois annonces fictives à votre base SQL Server ? Ces exemples ne proviennent pas d’ITBS.", "Démonstration", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        try
        {
            service.AddDemoExamples(Path.Combine(AppContext.BaseDirectory, "Assets"));
            Reload();
        }
        catch (Exception e)
        {
            Ui.Error(e);
            Reload();
        }
    }
}
