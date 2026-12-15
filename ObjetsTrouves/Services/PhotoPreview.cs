using ObjetsTrouves.Models;

namespace ObjetsTrouves.Services;
public sealed partial class PhotoService
{
    public Image Preview(Photo p, bool full = false)
    {
        using var stream = File.OpenRead(PathFor(full ? p.Nom : p.Miniature));
        using var im = Image.FromStream(stream);
        return new Bitmap(im);
    }
}
