using OpenCvSharp;

namespace ObjetsTrouves.Views;
public partial class CameraForm : Form
{
    private VideoCapture? camera;
    private readonly System.Windows.Forms.Timer timer = new()
    {
        Interval = 100
    };
    private byte[]? latest;
    public byte[]? Captured { get; private set; }

    public CameraForm()
    {
        InitializeComponent();
        Ui.Fit(this);
        btnCapture.Enabled = false;
        Shown += Start;
        timer.Tick += Tick;
        btnCapture.Click += (_, _) =>
        {
            if (latest != null)
            {
                Captured = latest;
                DialogResult = DialogResult.OK;
                Close();
            }
        };
        FormClosed += (_, _) =>
        {
            timer.Stop();
            timer.Dispose();
            camera?.Dispose();
            Ui.Image(preview, null);
        };
    }

    private void Start(object? sender, EventArgs e)
    {
        try
        {
            camera = new VideoCapture(0);
            if (!camera.IsOpened())
                throw new InvalidOperationException("Caméra non disponible. Vérifiez les autorisations Windows ou utilisez la galerie.");
            timer.Start();
            status.Text = "Cadrez votre objet.";
        }
        catch (Exception ex)
        {
            status.Text = ex.Message;
        }
    }

    private void Tick(object? sender, EventArgs e)
    {
        try
        {
            using var frame = new Mat();
            if (camera == null || !camera.Read(frame) || frame.Empty())
                return;
            Cv2.ImEncode(".jpg", frame, out byte[] bytes);
            latest = bytes;
            using var stream = new MemoryStream(bytes);
            using var im = Image.FromStream(stream);
            Ui.Image(preview, new Bitmap(im));
            btnCapture.Enabled = true;
        }
        catch (Exception ex)
        {
            timer.Stop();
            status.Text = ex.Message;
        }
    }
}
