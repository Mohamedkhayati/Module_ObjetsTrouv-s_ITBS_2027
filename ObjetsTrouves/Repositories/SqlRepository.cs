using System.Data;
using Microsoft.Data.SqlClient;
using ObjetsTrouves.Models;

namespace ObjetsTrouves.Repositories;
// ADO.NET: chaque écriture métier est atomique. Aucune base fichier JSON.
internal sealed partial class SqlRepository
{
    internal string ConnectionString { get; }

    internal SqlRepository(string? testDatabase = null)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SqlServer.config");
        var configured = File.ReadAllText(path).Trim();
        var builder = new SqlConnectionStringBuilder(configured);
        if (testDatabase != null)
            builder.InitialCatalog = testDatabase;
        if (string.IsNullOrWhiteSpace(builder.InitialCatalog))
            throw new InvalidOperationException("Indiquez Database dans SqlServer.config.");
        if (new[]
        {
            "master",
            "model",
            "msdb",
            "tempdb"
        }.Contains(builder.InitialCatalog, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Choisissez une base dédiée au projet.");
        ConnectionString = builder.ConnectionString;
    }

    internal SqlConnection Open()
    {
        var c = new SqlConnection(ConnectionString);
        try
        {
            c.Open();
            return c;
        }
        catch
        {
            c.Dispose();
            throw;
        }
    }

    internal void Initialize(Func<Donnees> seed)
    {
        // Interroger master directement évite la mise en cache d’un échec sur une base absente.
        {
            var b = new SqlConnectionStringBuilder(ConnectionString);
            var db = b.InitialCatalog;
            b.InitialCatalog = "master";
            using var master = new SqlConnection(b.ConnectionString);
            master.Open();
            if (!Query(master, null, "SELECT DB_ID(@db)", r => !r.IsDBNull(0), ("@db", db)).Single())
                Exec(master, null, "CREATE DATABASE [" + db.Replace("]", "]]") + "]");
        }

        using var c = Open();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        Exec(c, tx, "DECLARE @r int; EXEC @r=sp_getapplock @Resource=N'ITBS-Schema-v1', @LockMode=N'Exclusive', @LockOwner=N'Transaction', @LockTimeout=15000; IF @r<0 THROW 51000, 'Initialisation verrouillee', 1;");
        using var stream = typeof(SqlRepository).Assembly.GetManifestResourceStream("ObjetsTrouves.Schema.sql") ?? throw new InvalidOperationException("Schéma SQL absent.");
        using var reader = new StreamReader(stream);
        Exec(c, tx, reader.ReadToEnd());
        if (!Query(c, tx, "SELECT Version FROM dbo.Initialisation WHERE Version=1", r => r.GetInt32(0)).Any())
        {
            var data = seed();
            foreach (var u in data.Utilisateurs)
                Exec(c, tx, "INSERT dbo.Utilisateurs(Login,Nom,Role,MotDePasseHash) VALUES(@login,@nom,@role,@hash)", ("@login", u.Login), ("@nom", u.Nom), ("@role", (int)u.Role), ("@hash", u.MotDePasseHash));
            foreach (var cat in data.Categories)
                PutCategory(c, tx, cat);
            foreach (var z in data.Zones)
                PutZone(c, tx, z);
            Exec(c, tx, "INSERT dbo.Initialisation(Version) VALUES(1)");
        }

        tx.Commit();
    }

    internal static SqlCommand Command(SqlConnection c, SqlTransaction? tx, string sql, params (string Name, object? Value)[] args)
    {
        var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.CommandTimeout = 20;
        foreach (var(name, value)in args)
        {
            var p = value switch
            {
                Guid _ => new SqlParameter(name, SqlDbType.UniqueIdentifier),
                int _ => new SqlParameter(name, SqlDbType.Int),
                bool _ => new SqlParameter(name, SqlDbType.Bit),
                DateTime _ => new SqlParameter(name, SqlDbType.DateTime2),
                byte[] _ => new SqlParameter(name, SqlDbType.VarBinary, -1),
                null when name == "@zone" => new SqlParameter(name, SqlDbType.UniqueIdentifier),
                _ => new SqlParameter(name, SqlDbType.NVarChar, -1)};
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }

        return cmd;
    }

    internal static void Exec(SqlConnection c, SqlTransaction? tx, string sql, params (string Name, object? Value)[] args)
    {
        using var cmd = Command(c, tx, sql, args);
        cmd.ExecuteNonQuery();
    }

    internal static List<T> Query<T>(SqlConnection c, SqlTransaction? tx, string sql, Func<SqlDataReader, T> map, params (string Name, object? Value)[] args)
    {
        using var cmd = Command(c, tx, sql, args);
        using var r = cmd.ExecuteReader();
        var rows = new List<T>();
        while (r.Read())
            rows.Add(map(r));
        return rows;
    }

    internal static List<Categorie> Categories(SqlConnection c, SqlTransaction? t = null) => Query(c, t, "SELECT Id,NomFr,NomAr,NomEn,Icone,Sensible,Active,ConservationJours,SousCategories,ChampsSpecifiques FROM dbo.Categories ORDER BY NomFr", r => new Categorie { Id = r.GetGuid(0), NomFr = r.GetString(1), NomAr = r.GetString(2), NomEn = r.GetString(3), Icone = r.GetString(4), Sensible = r.GetBoolean(5), Active = r.GetBoolean(6), ConservationJours = r.GetInt32(7), SousCategories = r.GetString(8), ChampsSpecifiques = r.GetString(9) });
    internal static List<Zone> Zones(SqlConnection c, SqlTransaction? t = null) => Query(c, t, "SELECT Id,Nom,Type,Active FROM dbo.Zones ORDER BY Nom", r => new Zone { Id = r.GetGuid(0), Nom = r.GetString(1), Type = r.GetString(2), Active = r.GetBoolean(3) });
    internal static Utilisateur? User(SqlConnection c, string login) => Query(c, null, "SELECT Login,Nom,Role,MotDePasseHash FROM dbo.Utilisateurs WHERE Login=@login", r => new Utilisateur { Login = r.GetString(0), Nom = r.GetString(1), Role = (Role)r.GetInt32(2), MotDePasseHash = r.GetString(3) }, ("@login", login)).SingleOrDefault();
    internal static void PutCategory(SqlConnection c, SqlTransaction t, Categorie x) => Exec(c, t, @"UPDATE dbo.Categories SET NomFr=@fr,NomAr=@ar,NomEn=@en,Icone=@icon,Sensible=@s,Active=@active,ConservationJours=@days,SousCategories=@sub,ChampsSpecifiques=@fields WHERE Id=@id;
IF @@ROWCOUNT=0 INSERT dbo.Categories(Id,NomFr,NomAr,NomEn,Icone,Sensible,Active,ConservationJours,SousCategories,ChampsSpecifiques) VALUES(@id,@fr,@ar,@en,@icon,@s,@active,@days,@sub,@fields);", ("@id", x.Id), ("@fr", x.NomFr), ("@ar", x.NomAr), ("@en", x.NomEn), ("@icon", x.Icone), ("@s", x.Sensible), ("@active", x.Active), ("@days", x.ConservationJours), ("@sub", x.SousCategories), ("@fields", x.ChampsSpecifiques));
    internal static void PutZone(SqlConnection c, SqlTransaction t, Zone z) => Exec(c, t, @"UPDATE dbo.Zones SET Nom=@nom,Type=@type,Active=@active WHERE Id=@id;
IF @@ROWCOUNT=0 INSERT dbo.Zones(Id,Nom,Type,Active) VALUES(@id,@nom,@type,@active);", ("@id", z.Id), ("@nom", z.Nom), ("@type", z.Type), ("@active", z.Active));
    internal static List<Annonce> List(SqlConnection c, TypeAnnonce type, PhotoService photos)
    {
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        var rows = Query(c, tx, "SELECT Id,Type,CategorieId,SousCategorie,ZoneId,Description,DateObjet,Depot,Sensible,Statut,CreeLe FROM dbo.Annonces WHERE Type=@type ORDER BY CreeLe DESC", r =>
        {
            var a = Annonce.Create((TypeAnnonce)r.GetInt32(1));
            a.Id = r.GetGuid(0);
            a.CategorieId = r.GetGuid(2);
            a.SousCategorie = r.GetString(3);
            a.ZoneId = r.IsDBNull(4) ? null : r.GetGuid(4);
            a.Description = r.GetString(5);
            a.DateObjet = r.GetDateTime(6);
            a.Depot = r.GetString(7);
            a.Sensible = r.GetBoolean(8);
            a.Statut = r.GetString(9);
            a.CreeLe = r.GetDateTime(10);
            return a;
        }, ("@type", (int)type));
        foreach (var a in rows.Where(a => !a.Sensible))
        {
            a.Photos = Query(c, tx, "SELECT Nom,Miniature,ImageJpeg,MiniatureJpeg FROM dbo.Photos WHERE AnnonceId=@id ORDER BY Position", r =>
            {
                var p = new Photo
                {
                    Nom = r.GetString(0),
                    Miniature = r.GetString(1)
                };
                photos.Restore(p, (byte[])r.GetValue(2), (byte[])r.GetValue(3));
                return p;
            }, ("@id", a.Id));
            foreach (var pair in Query(c, tx, "SELECT Nom,Valeur FROM dbo.ChampsAnnonce WHERE AnnonceId=@id", r => new KeyValuePair<string, string>(r.GetString(0), r.GetString(1)), ("@id", a.Id)))
                a.Champs.Add(pair.Key, pair.Value);
        }

        tx.Commit();
        return rows;
    }

    internal static string? Author(SqlConnection c, SqlTransaction? t, Guid id) => Query(c, t, "SELECT Auteur FROM dbo.Annonces WHERE Id=@id", r => r.GetString(0), ("@id", id)).SingleOrDefault();
    internal static void InsertAnnonce(SqlConnection c, SqlTransaction t, Annonce a, PhotoService photos)
    {
        Exec(c, t, @"INSERT dbo.Annonces(Id,Type,Auteur,CategorieId,SousCategorie,ZoneId,Description,DateObjet,Depot,Sensible,Statut,CreeLe) VALUES(@id,@type,@auteur,@cat,@sub,@zone,@description,@date,@depot,@s,@statut,@created)", ("@id", a.Id), ("@type", (int)a.Type), ("@auteur", a.Auteur), ("@cat", a.CategorieId), ("@sub", a.SousCategorie), ("@zone", a.ZoneId), ("@description", a.Description), ("@date", a.DateObjet), ("@depot", a.Depot), ("@s", a.Sensible), ("@statut", a.Statut), ("@created", a.CreeLe));
        for (int i = 0; i < a.Photos.Count; i++)
        {
            var p = a.Photos[i];
            var(image, thumb) = photos.ReadBytes(p);
            Exec(c, t, "INSERT dbo.Photos(AnnonceId,Position,Nom,Miniature,ImageJpeg,MiniatureJpeg) VALUES(@id,@pos,@nom,@mini,@image,@thumb)", ("@id", a.Id), ("@pos", i + 1), ("@nom", p.Nom), ("@mini", p.Miniature), ("@image", image), ("@thumb", thumb));
        }

        for (int i = 0; i < a.Questions.Count; i++)
        {
            var q = a.Questions[i];
            Exec(c, t, "INSERT dbo.Questions(AnnonceId,Position,Texte,ReponseHash) VALUES(@id,@pos,@texte,@hash)", ("@id", a.Id), ("@pos", i + 1), ("@texte", q.Texte), ("@hash", q.ReponseHash));
        }

        foreach (var f in a.Champs)
            Exec(c, t, "INSERT dbo.ChampsAnnonce(AnnonceId,Nom,Valeur) VALUES(@id,@nom,@val)", ("@id", a.Id), ("@nom", f.Key), ("@val", f.Value));
    }

    internal static void ProtectHistory(SqlConnection db, SqlTransaction tx, Categorie c, string PointCollecte)
    {
        if (c.Sensible)
            SqlRepository.Exec(db, tx, "UPDATE dbo.Annonces SET Sensible=1, Depot=CASE WHEN Type=0 THEN @depot ELSE Depot END WHERE CategorieId=@id", ("@depot", PointCollecte), ("@id", c.Id));
    }

    internal void DropTestDatabase(string name)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(name, @"^ObjetsTrouvesTest_[0-9a-f]{32}$") || name != new SqlConnectionStringBuilder(ConnectionString).InitialCatalog)
            throw new InvalidOperationException("Base de test invalide.");
        SqlConnection.ClearAllPools();
        var b = new SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = "master"
        };
        using var c = new SqlConnection(b.ConnectionString);
        c.Open();
        Exec(c, null, "IF DB_ID(@name) IS NOT NULL BEGIN ALTER DATABASE [" + name + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" + name + "]; END", ("@name", name));
    }
}
