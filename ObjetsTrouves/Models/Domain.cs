namespace ObjetsTrouves.Models;
public enum Role
{
    Etudiant,
    Administrateur
}

public enum TypeAnnonce
{
    Trouve,
    Perdu
}

public sealed class Utilisateur
{
    public string Login { get; set; } = "";
    public string Nom { get; set; } = "";
    public Role Role { get; set; }
    public string MotDePasseHash { get; set; } = "";
}

public sealed class Categorie
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string NomFr { get; set; } = "";
    public string NomAr { get; set; } = "";
    public string NomEn { get; set; } = "";
    public string Icone { get; set; } = "";
    public bool Sensible { get; set; }
    public bool Active { get; set; } = true;
    public int ConservationJours { get; set; } = 30;
    public string SousCategories { get; set; } = "";
    public string ChampsSpecifiques { get; set; } = "";

    public override string ToString() => NomFr;
}

public sealed class Zone
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nom { get; set; } = "";
    public string Type { get; set; } = "Autre";
    public bool Active { get; set; } = true;

    public override string ToString() => Nom;
}

public sealed class Photo
{
    public string Nom { get; set; } = "";
    public string Miniature { get; set; } = "";

    public override string ToString() => Nom;
}

public sealed class Question
{
    public string Texte { get; set; } = "";
    public string ReponseHash { get; set; } = "";
}

[System.Runtime.Serialization.KnownType(typeof(AnnonceTrouvee))]
[System.Runtime.Serialization.KnownType(typeof(AnnoncePerdue))]
public abstract class Annonce
{
    public static Annonce Create(TypeAnnonce type) => type switch
    {
        TypeAnnonce.Trouve => new AnnonceTrouvee(),
        TypeAnnonce.Perdu => new AnnoncePerdue(),
        _ => throw new InvalidOperationException("Type invalide.")};
    public abstract TypeAnnonce Type { get; }

    public virtual void Valider(Categorie categorie, DateTime maintenant)
    {
        if (!categorie.Active || categorie.Id != CategorieId)
            throw new InvalidOperationException("Sélectionnez une catégorie active.");
        if (string.IsNullOrWhiteSpace(Description) || Description.Length > 1000)
            throw new InvalidOperationException("Description obligatoire (1 à 1000 caractères).");
        if (DateObjet > maintenant)
            throw new InvalidOperationException("La date ne peut pas être future.");
        if (Photos.Count > 3)
            throw new InvalidOperationException("Trois photos maximum.");
        Sensible = categorie.Sensible;
        if (Sensible)
            Champs.Clear();
        if (new[]
        {
            Description
        }.Concat(Champs.Values).Any(x => System.Text.RegularExpressions.Regex.IsMatch(x, @"[\w.+-]+@[\w.-]+\.[A-Za-z]{2,}|(?<!\d)(?:\d[ .-]?){7}\d(?!\d)")))
            throw new InvalidOperationException("Retirez les coordonnées ou numéros personnels des champs publics.");
    }

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Auteur { get; set; } = "";
    public Guid CategorieId { get; set; }
    public string SousCategorie { get; set; } = "";
    public Guid? ZoneId { get; set; }
    public string Description { get; set; } = "";
    public DateTime DateObjet { get; set; } = DateTime.Now;
    public string Depot { get; set; } = "";
    public bool Sensible { get; set; }
    public string Statut { get; set; } = "OPEN";
    public DateTime CreeLe { get; set; } = DateTime.Now;
    public Dictionary<string, string> Champs { get; set; } = new();
    public List<Photo> Photos { get; set; } = new();
    public List<Question> Questions { get; set; } = new();
}

public sealed class AnnonceTrouvee : Annonce
{
    public override TypeAnnonce Type => TypeAnnonce.Trouve;

    public override void Valider(Categorie categorie, DateTime maintenant)
    {
        base.Valider(categorie, maintenant);
        var choix = categorie.SousCategories.Split(new[] { ';', '\n', '\r' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (choix.Length > 0 && !choix.Contains(SousCategorie))
            throw new InvalidOperationException("Choisissez une sous-catégorie.");
        if (!ZoneId.HasValue)
            throw new InvalidOperationException("La zone est obligatoire pour un objet trouvé.");
        if (Photos.Count < 1)
            throw new InvalidOperationException("Ajoutez 1 à 3 photos.");
        if (Questions.Count is < 1 or > 3 || Questions.Any(q => string.IsNullOrWhiteSpace(q.Texte) || string.IsNullOrWhiteSpace(q.ReponseHash)))
            throw new InvalidOperationException("Renseignez 1 à 3 questions et leurs réponses.");
        if (Sensible)
            Depot = "Point de collecte";
        if (Depot is not ("Je le garde" or "Point de collecte"))
            throw new InvalidOperationException("Choisissez le lieu de dépôt.");
    }
}

public sealed class AnnoncePerdue : Annonce
{
    public override TypeAnnonce Type => TypeAnnonce.Perdu;

    public override void Valider(Categorie categorie, DateTime maintenant)
    {
        base.Valider(categorie, maintenant);
        if (Photos.Count > 1)
            throw new InvalidOperationException("Une seule photo facultative pour un objet perdu.");
        Questions.Clear();
        Depot = "";
    }
}

public sealed class Donnees
{
    public List<Utilisateur> Utilisateurs { get; set; } = new();
    public List<Categorie> Categories { get; set; } = new();
    public List<Zone> Zones { get; set; } = new();
    public List<Annonce> Annonces { get; set; } = new();
}

public sealed class Brouillon
{
    public Annonce Annonce { get; set; } = new AnnoncePerdue();
    public bool EnvoiDemande { get; set; }
}
