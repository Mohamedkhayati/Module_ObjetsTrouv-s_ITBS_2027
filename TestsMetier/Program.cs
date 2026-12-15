using ObjetsTrouves.Models;
using ObjetsTrouves.Services;
using System.Runtime.Serialization;
using ImageMagick;

int total = 0;
void Check(bool ok, string name)
{
    if (!ok)
        throw new Exception("ÉCHEC | " + name);
    Console.WriteLine("OK | " + name);
    total++;
}

void Refuse(Action action, string name)
{
    try
    {
        action();
    }
    catch (InvalidOperationException)
    {
        Check(true, name);
        return;
    }

    Check(false, name);
}

var now = new DateTime(2026, 12, 15, 12, 0, 0);
var cat = new Categorie
{
    SousCategories = "Sac;Pochette"
};
var a = new AnnoncePerdue
{
    CategorieId = cat.Id,
    Description = "Sac bleu",
    DateObjet = now
};
void Validate(Annonce item) => item.Valider(cat, now);
Validate(a);
Check(a.Statut == "OPEN" && a.ZoneId == null, "Perdu sans photo, zone inconnue");
a.Description = " ";
Refuse(() => Validate(a), "Description vide");
a.Description = new string ('a', 1001);
Refuse(() => Validate(a), "1001 caractères");
a.Description = new string ('a', 1000);
Validate(a);
Check(true, "1000 caractères");
a.DateObjet = now.AddSeconds(1);
Refuse(() => Validate(a), "Date future");
a.DateObjet = now;
cat.Active = false;
Refuse(() => Validate(a), "Catégorie désactivée");
cat.Active = true;
a.Description = "contact@exemple.tn";
Refuse(() => Validate(a), "Coordonnées personnelles");
a.Description = "Sac";
a.Photos.Add(new());
a.Photos.Add(new());
Refuse(() => Validate(a), "Deux photos sur une perte");
var b = new AnnonceTrouvee
{
    CategorieId = cat.Id,
    Description = "Sac blanc",
    DateObjet = now,
    Depot = "Je le garde"
};
Refuse(() => Validate(b), "Sous-catégorie obligatoire");
b.SousCategorie = "Sac";
Refuse(() => Validate(b), "Zone obligatoire");
b.ZoneId = Guid.NewGuid();
Refuse(() => Validate(b), "Photo obligatoire");
b.Photos.Add(new());
Refuse(() => Validate(b), "Question obligatoire");
b.Questions.Add(new() { Texte = "Quel signe ?", ReponseHash = "hash" });
Validate(b);
Check(b.Depot == "Je le garde", "Trouvé ordinaire");
cat.Sensible = true;
b.Champs["Marque"] = "privé";
Validate(b);
Check(b.Sensible && b.Depot == "Point de collecte" && b.Champs.Count == 0, "Dépôt sensible et champs masqués");
b.Photos.AddRange([new(), new(), new()]);
Refuse(() => Validate(b), "Quatre photos");
b.Photos.RemoveAt(3);
for (int i = 0; i < 3; i++)
    b.Questions.Add(new() { Texte = "Question", ReponseHash = "hash" });
Refuse(() => Validate(b), "Quatre questions");
b.Questions.RemoveAt(3);
Validate(b);
Check(true, "Trois photos et trois questions");
foreach (var item in new Annonce[]
{
    a,
    b
}

)
{
    var serializer = new DataContractSerializer(typeof(Brouillon));
    using var ms = new MemoryStream();
    serializer.WriteObject(ms, new Brouillon { Annonce = item, EnvoiDemande = true });
    ms.Position = 0;
    var restored = (Brouillon)serializer.ReadObject(ms)!;
    Check(restored.Annonce.Id == item.Id && restored.Annonce.Type == item.Type && restored.EnvoiDemande && restored.Annonce.Photos.Count == item.Photos.Count, "Brouillon XML " + item.Type);
}

string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
var service = new PhotoService(folder);
try
{
    Refuse(() => service.Import(new byte[PhotoService.MaxBytes + 1]), "Plus de 5 Mo");
    Refuse(() => service.Import("faux fichier.jpg"u8.ToArray()), "Fausse image");
    using var src = new MagickImage(MagickColors.Green, 1600, 800);
    var exif = new ExifProfile();
    exif.SetValue(ExifTag.GPSLatitudeRef, "N");
    src.SetProfile(exif);
    foreach (var format in new[]
    {
        MagickFormat.Jpeg,
        MagickFormat.Png,
        MagickFormat.WebP
    }

    )
    {
        var photo = service.Import(src.ToByteArray(format));
        var data = service.ReadBytes(photo);
        using var original = new MagickImage(data.Image);
        using var mini = new MagickImage(data.Miniature);
        Check(original.Format == MagickFormat.Jpeg && original.Width == 1280 && original.Height == 640 && mini.Width == 320 && mini.Height == 160 && original.GetExifProfile() == null && mini.GetExifProfile() == null, "Import " + format + " avec compression, miniature et suppression EXIF");
        service.Delete(photo);
        Check(!service.Exists(photo), "Suppression " + format);
    }

    var heic = service.Import(Path.Combine(AppContext.BaseDirectory, "test.heic"));
    using var result = new MagickImage(service.ReadBytes(heic).Image);
    Check(result.Format == MagickFormat.Jpeg && result.Width == 80, "Conversion HEIC vers JPEG");
}
finally
{
    Directory.Delete(folder, true);
}

Console.WriteLine($"{total} contrôles réussis.");
