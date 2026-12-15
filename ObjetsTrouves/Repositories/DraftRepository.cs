using System.Data;
using Microsoft.Data.SqlClient;
using ObjetsTrouves.Models;

namespace ObjetsTrouves.Repositories;
internal sealed partial class SqlRepository
{
    internal Brouillon? ReadDraft(string user, TypeAnnonce t, PhotoService Photos, Func<string, Brouillon> decode)
    {
        using var db = Open();
        using var tx = db.BeginTransaction(IsolationLevel.Serializable);
        var xml = SqlRepository.Query(db, tx, "SELECT CONVERT(nvarchar(max),Contenu) FROM dbo.Brouillons WHERE Auteur=@u AND Type=@type", r => r.GetString(0), ("@u", user), ("@type", (int)t)).SingleOrDefault();
        if (xml == null)
        {
            tx.Commit();
            return null;
        }

        var draft = decode(xml);
        draft.Annonce.Photos = SqlRepository.Query(db, tx, "SELECT Nom,Miniature,ImageJpeg,MiniatureJpeg FROM dbo.PhotosBrouillon WHERE Auteur=@u AND Type=@type ORDER BY Position", r =>
        {
            var p = new Photo
            {
                Nom = r.GetString(0),
                Miniature = r.GetString(1)
            };
            Photos.Restore(p, (byte[])r.GetValue(2), (byte[])r.GetValue(3));
            return p;
        }, ("@u", user), ("@type", (int)t));
        tx.Commit();
        return draft;
    }

    internal void WriteDraft(string user, Brouillon draft, string xml, PhotoService Photos)
    {
        using var db = Open();
        using var tx = db.BeginTransaction(IsolationLevel.Serializable);
        int type = (int)draft.Annonce.Type;
        SqlRepository.Exec(db, tx, "UPDATE dbo.Brouillons SET Contenu=CONVERT(xml,@xml),ModifieLe=SYSUTCDATETIME() WHERE Auteur=@u AND Type=@type; IF @@ROWCOUNT=0 INSERT dbo.Brouillons(Auteur,Type,Contenu) VALUES(@u,@type,CONVERT(xml,@xml));", ("@u", user), ("@type", type), ("@xml", xml));
        SqlRepository.Exec(db, tx, "DELETE dbo.PhotosBrouillon WHERE Auteur=@u AND Type=@type", ("@u", user), ("@type", type));
        for (int i = 0; i < draft.Annonce.Photos.Count; i++)
        {
            var p = draft.Annonce.Photos[i];
            var(image, thumb) = Photos.ReadBytes(p);
            SqlRepository.Exec(db, tx, "INSERT dbo.PhotosBrouillon(Auteur,Type,Position,Nom,Miniature,ImageJpeg,MiniatureJpeg) VALUES(@u,@type,@pos,@nom,@mini,@image,@thumb)", ("@u", user), ("@type", type), ("@pos", i + 1), ("@nom", p.Nom), ("@mini", p.Miniature), ("@image", image), ("@thumb", thumb));
        }

        tx.Commit();
    }

    internal void RemoveDraft(string user, TypeAnnonce type)
    {
        using var db = Open();
        Exec(db, null, "DELETE dbo.Brouillons WHERE Auteur=@u AND Type=@type", ("@u", user), ("@type", (int)type));
    }

    internal bool IsReferenced(string name)
    {
        using var db = Open();
        return Query(db, null, "SELECT Nom FROM dbo.Photos WHERE Nom=@nom UNION ALL SELECT Nom FROM dbo.PhotosBrouillon WHERE Nom=@nom", r => r.GetString(0), ("@nom", name)).Any();
    }
}
