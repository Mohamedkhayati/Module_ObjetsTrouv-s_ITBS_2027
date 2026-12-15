using System.Security.Cryptography;
using System.Data;
using System.Runtime.Serialization;
using System.Xml;
using Microsoft.Data.SqlClient;
using ObjetsTrouves.Models;

namespace ObjetsTrouves.Controllers;
public sealed class SprintController
{
    public const string PointCollecte = "Point de collecte";
    public const string Garde = "Je le garde";
    private readonly string root;
    private readonly SqlRepository repository;
    private readonly DataContractSerializer draftSerializer = new(typeof(Brouillon));
    public PhotoService Photos { get; }
    public Utilisateur? Session { get; private set; }
    public string Root => root;

    public SprintController(string? location = null, string? testDatabase = null)
    {
        repository = new SqlRepository(testDatabase);
        // Le cache est isolé par serveur/base, y compris pour les tests.
        var key = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(repository.ConnectionString)))[..16];
        root = location ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ITBS", "ObjetsTrouvesNet8", key);
        Directory.CreateDirectory(root);
        Photos = new PhotoService(Path.Combine(root, "photos"));
        repository.Initialize(Seed);
    }

    internal void DropTestDatabase(string name) => repository.DropTestDatabase(name);
    private void RequireSession()
    {
        if (Session == null)
            throw new InvalidOperationException("Connectez-vous.");
    }

    public static string Hash(string value)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(value, salt, 150000, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }

    public static bool Check(string value, string encoded)
    {
        try
        {
            var p = encoded.Split(':');
            return CryptographicOperations.FixedTimeEquals(Convert.FromBase64String(p[1]), Rfc2898DeriveBytes.Pbkdf2(value, Convert.FromBase64String(p[0]), 150000, HashAlgorithmName.SHA256, 32));
        }
        catch
        {
            return false;
        }
    }

    public bool Login(string login, string password)
    {
        Session = null;
        using var c = repository.Open();
        var u = SqlRepository.User(c, login.Trim());
        if (u == null || !Check(password, u.MotDePasseHash))
            return false;
        Session = u;
        Session.MotDePasseHash = "";
        return true;
    }

    public void Logout() => Session = null;
    private Utilisateur Require(Role role) => Session?.Role == role ? Session : throw new InvalidOperationException("Accès non autorisé.");
    public List<Categorie> Categories(bool all = false)
    {
        RequireSession();
        if (all)
            Require(Role.Administrateur);
        using var c = repository.Open();
        return SqlRepository.Categories(c).Where(x => all || x.Active).ToList();
    }

    public List<Zone> Zones(bool all = false)
    {
        RequireSession();
        if (all)
            Require(Role.Administrateur);
        using var c = repository.Open();
        return SqlRepository.Zones(c).Where(x => all || x.Active).ToList();
    }

    public string CategoryName(Guid id)
    {
        RequireSession();
        using var c = repository.Open();
        return SqlRepository.Categories(c).FirstOrDefault(x => x.Id == id)?.NomFr ?? "Inconnue";
    }

    public string ZoneName(Guid? id)
    {
        RequireSession();
        using var c = repository.Open();
        return SqlRepository.Zones(c).FirstOrDefault(x => x.Id == id)?.Nom ?? "Inconnue";
    }

    public static string[] Items(string s) => s.Split(new[] { ';', '\n', '\r' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    public void SaveCategory(Categorie c)
    {
        Require(Role.Administrateur);
        c.NomFr = c.NomFr.Trim();
        c.NomAr = c.NomAr.Trim();
        c.NomEn = c.NomEn.Trim();
        if (new[]
        {
            c.NomFr,
            c.NomAr,
            c.NomEn
        }.Any(n => n.Length == 0 || n.Length > 150) || c.Icone.Length > 32)
            throw new InvalidOperationException("Noms FR/AR/EN : 1 à 150 caractères ; icône : 32 maximum.");
        if (Items(c.SousCategories).Any(x => x.Length > 300) || Items(c.ChampsSpecifiques).Any(x => x.Length > 200))
            throw new InvalidOperationException("Sous-catégorie limitée à 300 caractères et champ à 200.");
        if (c.ConservationJours < 1 || c.ConservationJours > 3650)
            throw new InvalidOperationException("Durée : 1 à 3650 jours.");
        using var db = repository.Open();
        using var tx = db.BeginTransaction(IsolationLevel.Serializable);
        if (SqlRepository.Categories(db, tx).Any(x => x.Id != c.Id && (x.NomFr.Equals(c.NomFr, StringComparison.OrdinalIgnoreCase) || x.NomAr.Equals(c.NomAr, StringComparison.OrdinalIgnoreCase) || x.NomEn.Equals(c.NomEn, StringComparison.OrdinalIgnoreCase))))
            throw new InvalidOperationException("Cette catégorie existe déjà.");
        try
        {
            SqlRepository.PutCategory(db, tx, c);
            SqlRepository.ProtectHistory(db, tx, c, PointCollecte);
            tx.Commit();
        }
        catch (SqlException e) when (e.Number == 2601 || e.Number == 2627)
        {
            throw new InvalidOperationException("Cette catégorie existe déjà.", e);
        }
    }

    public void SaveZone(Zone z)
    {
        Require(Role.Administrateur);
        z.Nom = z.Nom.Trim();
        if (z.Nom.Length == 0 || z.Nom.Length > 150 || z.Type.Length == 0 || z.Type.Length > 64)
            throw new InvalidOperationException("Nom et type de zone obligatoires (150 et 64 caractères maximum).");
        using var db = repository.Open();
        using var tx = db.BeginTransaction(IsolationLevel.Serializable);
        if (SqlRepository.Zones(db, tx).Any(x => x.Id != z.Id && x.Nom.Equals(z.Nom, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Cette zone existe déjà.");
        try
        {
            SqlRepository.PutZone(db, tx, z);
            tx.Commit();
        }
        catch (SqlException e) when (e.Number == 2601 || e.Number == 2627)
        {
            throw new InvalidOperationException("Cette zone existe déjà.", e);
        }
    }

    public List<Annonce> List(TypeAnnonce type)
    {
        RequireSession();
        using var db = repository.Open();
        return SqlRepository.List(db, type, Photos);
    }

    public void Validate(Annonce a)
    {
        using var db = repository.Open();
        Validate(a, db, null);
    }

    private void Validate(Annonce a, SqlConnection db, SqlTransaction? tx)
    {
        Require(Role.Etudiant);
        var c = SqlRepository.Categories(db, tx).FirstOrDefault(x => x.Id == a.CategorieId && x.Active) ?? throw new InvalidOperationException("Sélectionnez une catégorie active.");
        a.Valider(c, DateTime.Now);
        if (a.SousCategorie.Length > 300 || a.Champs.Keys.Any(k => k.Length > 200))
            throw new InvalidOperationException("Sous-catégorie ou nom de champ trop long.");
        if (a.ZoneId.HasValue && !SqlRepository.Zones(db, tx).Any(x => x.Id == a.ZoneId && x.Active))
            throw new InvalidOperationException("Sélectionnez une zone active.");
        if (a.Photos.Any(p => !Photos.Exists(p)))
            throw new InvalidOperationException("Photo absente. Veuillez la remplacer.");
    }

    public void Publish(Annonce a)
    {
        var u = Require(Role.Etudiant);
        using var db = repository.Open();
        using var tx = db.BeginTransaction(IsolationLevel.Serializable);
        var author = SqlRepository.Author(db, tx, a.Id);
        if (author == u.Login)
        {
            tx.Commit();
            return;
        } // Reprise idempotente.

        if (author != null)
            throw new InvalidOperationException("Identifiant de déclaration déjà utilisé.");
        Validate(a, db, tx);
        a.Auteur = u.Login;
        a.Statut = "OPEN";
        a.CreeLe = DateTime.Now;
        a.Description = a.Description.Trim();
        SqlRepository.InsertAnnonce(db, tx, a, Photos);
        tx.Commit();
    }

    private string DraftPath(TypeAnnonce type) => Path.Combine(root, "draft-" + Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Require(Role.Etudiant).Login))) + "-" + type + ".xml");
    private string Encode(Brouillon draft)
    {
        using var sw = new StringWriter();
        using (var writer = XmlWriter.Create(sw, new XmlWriterSettings { OmitXmlDeclaration = true }))
            draftSerializer.WriteObject(writer, draft);
        return sw.ToString();
    }

    private Brouillon Decode(string xml)
    {
        using var r = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return (Brouillon)draftSerializer.ReadObject(r)!;
    }

    public Brouillon? LoadDraft(TypeAnnonce t)
    {
        var path = DraftPath(t);
        if (File.Exists(path))
            return Decode(File.ReadAllText(path));
        try
        {
            return repository.ReadDraft(Require(Role.Etudiant).Login, t, Photos, Decode);
        }
        catch (SqlException)
        {
            return null;
        }
    }

    public void SaveDraft(Brouillon draft)
    {
        var path = DraftPath(draft.Annonce.Type);
        var xml = Encode(draft);
        File.WriteAllText(path + ".tmp", xml);
        File.Move(path + ".tmp", path, true);
        try
        {
            repository.WriteDraft(Require(Role.Etudiant).Login, draft, xml, Photos);
        }
        catch (SqlException)
        { /* Le cache local reste disponible hors ligne. */
        }
    }

    public void ClearDraft(TypeAnnonce t)
    {
        var path = DraftPath(t);
        repository.RemoveDraft(Require(Role.Etudiant).Login, t);
        File.Delete(path);
    }

    public void DeleteUnreferenced(Photo photo)
    {
        // Ne jamais effacer un fichier si la base ne permet pas de vérifier les références.
        try
        {
            if (repository.IsReferenced(photo.Nom))
                return;
        }
        catch (SqlException)
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(root, "draft-*.xml"))
            if (Decode(File.ReadAllText(file)).Annonce.Photos.Any(p => p.Nom == photo.Nom))
                return;
        Photos.Delete(photo);
    }

    public bool IsPublished(Guid id)
    {
        RequireSession();
        using var db = repository.Open();
        return SqlRepository.Author(db, null, id) != null;
    }

    // Optional, explicitly fictional local examples. Normal publication validation is reused.
    public void AddDemoExamples(string assets)
    {
        Require(Role.Etudiant);
        var electronics = Categories().FirstOrDefault(c => c.Active && c.NomFr == "Électronique" && !c.Sensible);
        var school = Categories().FirstOrDefault(c => c.Active && c.NomFr == "Fournitures scolaires" && !c.Sensible);
        var zone = Zones().FirstOrDefault(z => z.Active && z.Nom == "Bibliothèque") ?? Zones().FirstOrDefault(z => z.Active);
        if (electronics == null || school == null || zone == null)
            throw new InvalidOperationException("Les catégories et zones de démonstration doivent être actives.");
        void Add(string id, TypeAnnonce type, Categorie category, string sub, string description, string? image)
        {
            var guid = Guid.Parse(id);
            if (IsPublished(guid))
                return;
            var a = Annonce.Create(type);
            a.Id = guid;
            a.CategorieId = category.Id;
            a.SousCategorie = Items(category.SousCategories).Contains(sub) ? sub : Items(category.SousCategories).FirstOrDefault() ?? "";
            a.ZoneId = zone.Id;
            a.DateObjet = DateTime.Now.AddHours(-2);
            a.Description = description;
            a.Depot = PointCollecte;
            if (type == TypeAnnonce.Trouve)
                a.Questions.Add(new() { Texte = "Quel signe distinctif possède cet objet ?", ReponseHash = Hash("exemple fictif") });
            try
            {
                if (image != null)
                    a.Photos.Add(Photos.Import(Path.Combine(assets, image)));
                Publish(a);
            }
            catch
            {
                foreach (var photo in a.Photos)
                    DeleteUnreferenced(photo);
                throw;
            }
        }

        Add("e1eb0000-0000-4000-8000-000000000001", TypeAnnonce.Trouve, electronics, "Écouteurs", "Casque audio noir. Exemple fictif : casque retrouvé près de la bibliothèque.", "demo-casque.jpg");
        Add("e1eb0000-0000-4000-8000-000000000002", TypeAnnonce.Perdu, school, "Cahier", "Cahier de cours bleu. Exemple fictif : perdu sur le campus.", null);
        Add("e1eb0000-0000-4000-8000-000000000003", TypeAnnonce.Trouve, electronics, "Téléphone", "Téléphone Nokia. Exemple fictif : téléphone retrouvé sur une table.", "demo-telephone.jpg");
    }

    private static Donnees Seed()
    {
        var d = new Donnees();
        d.Utilisateurs.Add(new() { Login = "etudiant", Nom = "Étudiant ITBS", Role = Role.Etudiant, MotDePasseHash = Hash("Etudiant123!") });
        d.Utilisateurs.Add(new() { Login = "admin", Nom = "Administration ITBS", Role = Role.Administrateur, MotDePasseHash = Hash("Admin123!") });
        void C(string fr, string ar, string en, string icon, bool sensitive, string sub, int days = 30) => d.Categories.Add(new() { NomFr = fr, NomAr = ar, NomEn = en, Icone = icon, Sensible = sensitive, SousCategories = sub, ConservationJours = days, ChampsSpecifiques = sensitive ? "" : "Couleur;Marque" });
        C("Documents et cartes", "وثائق وبطاقات", "Documents and cards", "▤", true, "Carte étudiante;CIN;Autre", 90);
        C("Clés", "مفاتيح", "Keys", "⌘", true, "Clé;Trousseau;Autre");
        C("Portefeuille et sacs", "محافظ وحقائب", "Wallets and bags", "▣", true, "Portefeuille;Sac;Autre");
        C("Électronique", "إلكترونيات", "Electronics", "▣", false, "Téléphone;Ordinateur;Écouteurs;Autre");
        C("Vêtements", "ملابس", "Clothing", "◇", false, "Veste;Pull;Autre");
        C("Accessoires", "إكسسوارات", "Accessories", "◇", false, "Montre;Lunettes;Autre");
        C("Fournitures scolaires", "أدوات مدرسية", "School supplies", "▤", false, "Cahier;Stylo;Autre");
        C("Bouteilles et boîtes", "قوارير وعلب", "Bottles and boxes", "◇", false, "Bouteille;Boîte;Autre");
        C("Sport", "رياضة", "Sports", "○", false, "Équipement;Autre");
        C("Autre", "أخرى", "Other", "…", false, "Autre");
        foreach (var(n, t)in new[]
        {
            ("Bloc A", "Bloc"),
            ("Bloc B", "Bloc"),
            ("Salle informatique", "Salle"),
            ("Cafétéria", "Cafétéria"),
            ("Bibliothèque", "Bibliothèque"),
            ("Parking", "Parking")
        }

        )
            d.Zones.Add(new() { Nom = n, Type = t });
        return d;
    }
}
