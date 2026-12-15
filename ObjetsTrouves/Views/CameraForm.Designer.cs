#nullable enable
namespace ObjetsTrouves.Views;
partial class CameraForm
{
    private Label heading = null!;
    private PictureBox preview = null!;
    private Label status = null!;
    private Button btnCapture = null!;
    private System.ComponentModel.IContainer? components = null;
    protected override void Dispose(bool disposing)
    {
        if (disposing)
            components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        SuspendLayout();
        heading = new Label();
        preview = new PictureBox();
        status = new Label();
        btnCapture = new Button();
        heading.Location = new Point(22, 10);
        heading.Size = new Size(700, 50);
        heading.Name = "heading";
        heading.TabIndex = 0;
        heading.Font = new Font("Segoe UI Semibold", 22F, FontStyle.Bold);
        heading.Text = "Prendre une photo";
        heading.ForeColor = Color.FromArgb(25, 33, 48);
        heading.AutoSize = false;
        heading.TextAlign = ContentAlignment.MiddleLeft;
        preview.Location = new Point(22, 72);
        preview.Size = new Size(696, 390);
        preview.Name = "preview";
        preview.TabIndex = 1;
        preview.Font = new Font("Segoe UI", 10F);
        preview.BackColor = Color.FromArgb(91, 70, 190);
        preview.SizeMode = PictureBoxSizeMode.Zoom;
        status.Location = new Point(22, 472);
        status.Size = new Size(430, 45);
        status.Name = "status";
        status.TabIndex = 2;
        status.Font = new Font("Segoe UI", 10F);
        status.Text = "Initialisation de la caméra…";
        status.ForeColor = Color.FromArgb(103, 108, 125);
        status.AutoSize = false;
        status.TextAlign = ContentAlignment.MiddleLeft;
        btnCapture.Location = new Point(490, 472);
        btnCapture.Size = new Size(228, 50);
        btnCapture.Name = "btnCapture";
        btnCapture.TabIndex = 3;
        btnCapture.Font = new Font("Segoe UI", 10F);
        btnCapture.Text = "Capturer";
        btnCapture.BackColor = Color.FromArgb(91, 70, 190);
        btnCapture.ForeColor = Color.White;
        btnCapture.FlatStyle = FlatStyle.Flat;
        btnCapture.UseVisualStyleBackColor = false;
        btnCapture.Cursor = Cursors.Hand;
        btnCapture.FlatAppearance.BorderSize = 0;
        Controls.Add(heading);
        Controls.Add(preview);
        Controls.Add(status);
        Controls.Add(btnCapture);
        AutoScroll = true;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(244, 245, 249);
        ClientSize = new Size(740, 550);
        Font = new Font("Segoe UI", 10F);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Text = "ITBS | Appareil photo";
        ResumeLayout(false);
        PerformLayout();
    }
}
