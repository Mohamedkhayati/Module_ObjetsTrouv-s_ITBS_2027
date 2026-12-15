using System.Drawing.Drawing2D;

namespace ObjetsTrouves.Views;
public partial class LoginForm : Form
{
    private SprintController? service;
    private static readonly Color Blue = Color.FromArgb(107, 122, 224);
    private static readonly Color Purple = Color.FromArgb(112, 72, 156);
    public LoginForm()
    {
        InitializeComponent();
        DoubleBuffered = true;
        AcceptButton = btnLogin;
        Ui.Round(card, 22);
        Ui.Round(btnLogin, 8);
        Ui.Round(logo, 28);
        Ui.Round(loginBorder, 7);
        Ui.Round(passwordBorder, 7);
        logo.Paint += PaintLogo;
        btnLogin.Paint += PaintLoginButton;
        loginBorder.Paint += PaintInputBorder;
        passwordBorder.Paint += PaintInputBorder;
        txtLogin.Enter += (_, _) => loginBorder.Invalidate();
        txtLogin.Leave += (_, _) => loginBorder.Invalidate();
        txtPassword.Enter += (_, _) => passwordBorder.Invalidate();
        txtPassword.Leave += (_, _) => passwordBorder.Invalidate();
        txtLogin.TextChanged += (_, _) => error.Text = "";
        txtPassword.TextChanged += (_, _) => error.Text = "";
        btnLogin.Click += Login;
        forgot.LinkClicked += (_, _) => MessageBox.Show(this, "Cette version utilise des comptes de démonstration locaux. La récupération de mot de passe du portail ITBS n'est pas connectée.", "Mot de passe oublié", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Resize += (_, _) => CenterCard();
        Shown += (_, _) =>
        {
            CenterCard();
            txtLogin.Focus();
        };
        CenterCard();
    }

    public LoginForm(SprintController app) : this()
    {
        service = app;
    }

    private void CenterCard()
    {
        card.Location = new Point(Math.Max(0, (ClientSize.Width - card.Width) / 2), Math.Max(0, (ClientSize.Height - card.Height) / 2));
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (ClientSize.Width < 1 || ClientSize.Height < 1)
            return;
        using var gradient = new LinearGradientBrush(ClientRectangle, Blue, Purple, 42f);
        e.Graphics.FillRectangle(gradient, ClientRectangle);
        if (card == null || !card.Visible)
            return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 20; i >= 1; i--)
        {
            var shadow = new Rectangle(card.Left - i, card.Top - i + 9, card.Width + i * 2, card.Height + i * 2);
            using var path = RoundedPath(shadow, 22 + i);
            using var brush = new SolidBrush(Color.FromArgb(3, 25, 15, 70));
            e.Graphics.FillPath(brush, path);
        }
    }

    private static GraphicsPath RoundedPath(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int d = Math.Max(2, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private void PaintLogo(object? sender, PaintEventArgs e)
    {
        if (logo.Width < 1 || logo.Height < 1)
            return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var gradient = new LinearGradientBrush(logo.ClientRectangle, Blue, Purple, 45f);
        g.FillEllipse(gradient, 0, 0, logo.Width - 1, logo.Height - 1);
        var state = g.Save();
        g.ScaleTransform(logo.Width / 56f, logo.Height / 56f);
        g.FillPolygon(Brushes.White, new PointF[] { new(14, 24), new(28, 16), new(42, 24), new(28, 32) });
        g.FillPolygon(Brushes.White, new PointF[] { new(19, 29), new(28, 34), new(37, 29), new(37, 35), new(28, 40), new(19, 35) });
        using var pen = new Pen(Color.White, 1.6f);
        g.DrawLine(pen, 41, 25, 41, 35);
        g.Restore(state);
    }

    private void PaintLoginButton(object? sender, PaintEventArgs e)
    {
        if (btnLogin.Width < 1 || btnLogin.Height < 1)
            return;
        using var gradient = new LinearGradientBrush(btnLogin.ClientRectangle, Blue, Purple, 0f);
        e.Graphics.FillRectangle(gradient, btnLogin.ClientRectangle);
        TextRenderer.DrawText(e.Graphics, btnLogin.Text, btnLogin.Font, btnLogin.ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (btnLogin.Focused && ShowFocusCues)
        {
            var r = btnLogin.ClientRectangle;
            r.Inflate(-4, -4);
            ControlPaint.DrawFocusRectangle(e.Graphics, r, Color.White, Purple);
        }
    }

    private void PaintInputBorder(object? sender, PaintEventArgs e)
    {
        if (sender is not Panel panel || panel.Width < 3 || panel.Height < 3)
            return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = RoundedPath(new Rectangle(0, 0, panel.Width - 1, panel.Height - 1), 7);
        using var pen = new Pen(panel.ContainsFocus ? Purple : Color.FromArgb(200, 201, 206));
        e.Graphics.DrawPath(pen, path);
    }

    private void Login(object? sender, EventArgs e)
    {
        if (service == null)
            return;
        if (string.IsNullOrWhiteSpace(txtLogin.Text) || string.IsNullOrEmpty(txtPassword.Text))
        {
            error.Text = "Veuillez renseigner les deux champs.";
            return;
        }

        try
        {
            if (!service.Login(txtLogin.Text, txtPassword.Text))
            {
                error.Text = "Identifiant ou mot de passe incorrect.";
                return;
            }

            error.Text = "";
            txtPassword.Clear();
            Hide();
            try
            {
                using var dashboard = new DashboardForm(service);
                dashboard.ShowDialog();
            }
            finally
            {
                service.Logout();
                Show();
                txtLogin.Focus();
            }
        }
        catch (Exception ex)
        {
            Ui.Error(ex);
        }
    }
}
