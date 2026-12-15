#nullable enable
namespace ObjetsTrouves.Views;
partial class AnnonceCard
{
    private PictureBox photo = null!;
    private Label badge = null!;
    private Label placeholder = null!;
    private Label category = null!;
    private Label title = null!;
    private Label desc = null!;
    private Label meta = null!;
    private Button btnDetails = null!;
    private System.ComponentModel.IContainer? components = null;
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            photo?.Image?.Dispose();
            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        SuspendLayout();
        photo = new PictureBox();
        photo.Name = "photo";
        photo.Location = new Point(0, 0);
        photo.Size = new Size(320, 145);
        photo.BackColor = Color.FromArgb(238, 234, 250);
        photo.SizeMode = PictureBoxSizeMode.Zoom;
        badge = new Label();
        badge.Name = "badge";
        badge.Location = new Point(12, 12);
        badge.Size = new Size(74, 26);
        badge.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        badge.AutoSize = false;
        badge.Text = "Trouvé";
        badge.BackColor = Color.FromArgb(229, 246, 237);
        badge.ForeColor = Color.FromArgb(18, 119, 87);
        badge.TextAlign = ContentAlignment.MiddleCenter;
        placeholder = new Label();
        placeholder.Name = "placeholder";
        placeholder.Location = new Point(12, 48);
        placeholder.Size = new Size(296, 64);
        placeholder.Font = new Font("Segoe UI", 11F, FontStyle.Regular);
        placeholder.AutoSize = false;
        placeholder.Text = "Aucune photo publique";
        placeholder.BackColor = Color.FromArgb(238, 234, 250);
        placeholder.ForeColor = Color.FromArgb(103, 108, 125);
        placeholder.TextAlign = ContentAlignment.MiddleCenter;
        category = new Label();
        category.Name = "category";
        category.Location = new Point(14, 155);
        category.Size = new Size(292, 22);
        category.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        category.AutoSize = false;
        category.Text = "CATÉGORIE";
        category.ForeColor = Color.FromArgb(91, 70, 190);
        title = new Label();
        title.Name = "title";
        title.Location = new Point(14, 178);
        title.Size = new Size(292, 33);
        title.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        title.AutoSize = false;
        title.Text = "Objet déclaré";
        title.ForeColor = Color.FromArgb(25, 33, 48);
        desc = new Label();
        desc.Name = "desc";
        desc.Location = new Point(14, 216);
        desc.Size = new Size(292, 58);
        desc.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
        desc.AutoSize = false;
        desc.Text = "Description de l’objet.";
        desc.ForeColor = Color.FromArgb(103, 108, 125);
        meta = new Label();
        meta.Name = "meta";
        meta.Location = new Point(14, 282);
        meta.Size = new Size(292, 32);
        meta.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        meta.AutoSize = false;
        meta.Text = "Zone  ·  Date";
        meta.ForeColor = Color.FromArgb(103, 108, 125);
        btnDetails = new Button();
        btnDetails.Name = "btnDetails";
        btnDetails.Location = new Point(14, 321);
        btnDetails.Size = new Size(292, 37);
        btnDetails.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        btnDetails.Text = "Voir les détails     →";
        btnDetails.BackColor = Color.FromArgb(238, 234, 250);
        btnDetails.ForeColor = Color.FromArgb(91, 70, 190);
        btnDetails.FlatStyle = FlatStyle.Flat;
        btnDetails.FlatAppearance.BorderSize = 0;
        btnDetails.UseVisualStyleBackColor = false;
        btnDetails.Cursor = Cursors.Hand;
        btnDetails.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(photo);
        Controls.Add(badge);
        Controls.Add(placeholder);
        Controls.Add(category);
        Controls.Add(title);
        Controls.Add(desc);
        Controls.Add(meta);
        Controls.Add(btnDetails);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(244, 245, 249);
        Font = new Font("Segoe UI", 10F);
        Size = new Size(320, 370);
        BackColor = Color.White;
        Margin = new Padding(0, 0, 14, 16);
        ResumeLayout(false);
    }
}
