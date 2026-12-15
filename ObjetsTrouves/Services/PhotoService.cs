using ImageMagick;
using ObjetsTrouves.Models;

namespace ObjetsTrouves.Services;
public sealed partial class PhotoService
{
    public const int MaxBytes = 5 * 1024 * 1024;
    private readonly string root;
    public PhotoService(string path)
    {
        root = path;
        Directory.CreateDirectory(root);
    }

    public Photo Import(string path)
    {
        var file = new FileInfo(path);
        if (!file.Exists || file.Length == 0 || file.Length > MaxBytes)
            throw new InvalidOperationException("Image vide ou supérieure à 5 Mo.");
        return Import(File.ReadAllBytes(path));
    }

    public Photo Import(byte[] bytes)
    {
        if (bytes.Length == 0 || bytes.Length > MaxBytes)
            throw new InvalidOperationException("Image vide ou supérieure à 5 Mo.");
        // Signature réelle, avant décodage. HEIF/HEIC autorisé uniquement avec marque HEIC.
        bool jpeg = bytes.Length >= 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255;
        bool png = bytes.Length >= 8 && bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        bool webp = bytes.Length >= 12 && bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) && bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8);
        bool heic = bytes.Length >= 12 && bytes.AsSpan(4, 4).SequenceEqual("ftyp"u8) && new[]
        {
            "heic",
            "heix",
            "hevc",
            "hevx",
            "mif1",
            "msf1"
        }.Contains(System.Text.Encoding.ASCII.GetString(bytes, 8, 4));
        if (!jpeg && !png && !webp && !heic)
            throw new InvalidOperationException("Format réel non accepté : JPEG, PNG, WebP ou HEIC.");
        var info = new MagickImageInfo(bytes);
        if ((ulong)info.Width * info.Height > 60_000_000)
            throw new InvalidOperationException("Image trop grande (60 mégapixels max.).");
        using var image = new MagickImage(bytes);
        if (image.Format != MagickFormat.Jpeg && image.Format != MagickFormat.Png && image.Format != MagickFormat.WebP && image.Format != MagickFormat.Heic && image.Format != MagickFormat.Heif)
            throw new InvalidOperationException("Format décodé non accepté.");
        image.AutoOrient();
        image.Strip();
        image.BackgroundColor = MagickColors.White;
        image.Alpha(AlphaAction.Remove);
        if (image.Width > 1280 || image.Height > 1280)
            image.Resize(1280, 1280);
        image.Format = MagickFormat.Jpeg;
        image.Quality = 85;
        var id = Guid.NewGuid().ToString("N");
        var p = new Photo
        {
            Nom = id + ".jpg",
            Miniature = id + "_thumb.jpg"
        };
        try
        {
            image.Write(PathFor(p.Nom));
            if (image.Width > 320 || image.Height > 320)
                image.Resize(320, 320);
            image.Quality = 80;
            image.Write(PathFor(p.Miniature));
            return p;
        }
        catch
        {
            Delete(p);
            throw;
        }
    }

    private string PathFor(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || Path.GetFileName(name) != name)
            throw new InvalidOperationException("Chemin photo invalide.");
        return Path.Combine(root, name);
    }

    internal (byte[] Image, byte[] Miniature) ReadBytes(Photo p) => (File.ReadAllBytes(PathFor(p.Nom)), File.ReadAllBytes(PathFor(p.Miniature)));
    internal void Restore(Photo p, byte[] image, byte[] thumb)
    {
        if (!Exists(p))
        {
            File.WriteAllBytes(PathFor(p.Nom), image);
            File.WriteAllBytes(PathFor(p.Miniature), thumb);
        }
    }

    public bool Exists(Photo p) => File.Exists(PathFor(p.Nom)) && File.Exists(PathFor(p.Miniature));
    public void Delete(Photo p)
    {
        File.Delete(PathFor(p.Nom));
        File.Delete(PathFor(p.Miniature));
    }
}
