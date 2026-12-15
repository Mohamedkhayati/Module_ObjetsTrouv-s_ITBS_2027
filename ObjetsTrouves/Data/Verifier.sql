-- Requête de lecture pour l’explorateur d’objets SQL Server de Visual Studio
USE [ITBS_Sprint1_Net8];
GO
SELECT DB_NAME() AS BaseActive, @@SERVERNAME AS InstanceSQL;
SELECT NomFr, NomAr, NomEn, Sensible, Active, ConservationJours FROM dbo.Categories ORDER BY NomFr;
SELECT Nom, Type, Active FROM dbo.Zones ORDER BY Nom;
SELECT a.Id, CASE a.Type WHEN 0 THEN N'Trouvé' ELSE N'Perdu' END AS Declaration,
       c.NomFr, COALESCE(z.Nom,N'Inconnue') AS Zone, a.Sensible, a.Depot, a.Statut, a.DateObjet,
       (SELECT COUNT(*) FROM dbo.Photos p WHERE p.AnnonceId=a.Id) AS NbPhotos,
       (SELECT COUNT(*) FROM dbo.Questions q WHERE q.AnnonceId=a.Id) AS NbQuestions
FROM dbo.Annonces a
JOIN dbo.Categories c ON c.Id=a.CategorieId
LEFT JOIN dbo.Zones z ON z.Id=a.ZoneId
ORDER BY a.CreeLe DESC;
GO
