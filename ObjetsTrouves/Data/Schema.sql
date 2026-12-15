-- Exécuter dans la base ITBS_Sprint1_Net8. Script réexécutable.
IF OBJECT_ID(N'dbo.Utilisateurs', N'U') IS NULL
CREATE TABLE dbo.Utilisateurs (
 Login nvarchar(64) NOT NULL PRIMARY KEY,
 Nom nvarchar(150) NOT NULL, Role int NOT NULL CHECK (Role IN (0,1)),
 MotDePasseHash nvarchar(200) NOT NULL
);
IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
CREATE TABLE dbo.Categories (
 Id uniqueidentifier NOT NULL PRIMARY KEY,
 NomFr nvarchar(150) NOT NULL UNIQUE, NomAr nvarchar(150) NOT NULL UNIQUE, NomEn nvarchar(150) NOT NULL UNIQUE,
 Icone nvarchar(32) NOT NULL, Sensible bit NOT NULL, Active bit NOT NULL,
 ConservationJours int NOT NULL CHECK (ConservationJours BETWEEN 1 AND 3650),
 SousCategories nvarchar(max) NOT NULL, ChampsSpecifiques nvarchar(max) NOT NULL
);
IF OBJECT_ID(N'dbo.Zones', N'U') IS NULL
CREATE TABLE dbo.Zones (
 Id uniqueidentifier NOT NULL PRIMARY KEY, Nom nvarchar(150) NOT NULL UNIQUE,
 Type nvarchar(64) NOT NULL, Active bit NOT NULL
);
IF OBJECT_ID(N'dbo.Annonces', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.Annonces (
 Id uniqueidentifier NOT NULL PRIMARY KEY,
 Type int NOT NULL CHECK (Type IN (0,1)), Auteur nvarchar(64) NOT NULL REFERENCES dbo.Utilisateurs(Login),
 CategorieId uniqueidentifier NOT NULL REFERENCES dbo.Categories(Id), SousCategorie nvarchar(300) NOT NULL,
 ZoneId uniqueidentifier NULL REFERENCES dbo.Zones(Id), Description nvarchar(1000) NOT NULL CHECK (LEN(Description)>0),
 DateObjet datetime2 NOT NULL, Depot nvarchar(64) NOT NULL, Sensible bit NOT NULL,
 Statut nvarchar(20) NOT NULL DEFAULT N'OPEN' CHECK (Statut=N'OPEN'), CreeLe datetime2 NOT NULL,
 CONSTRAINT CK_Annonce_Depot CHECK ((Type=0 AND ZoneId IS NOT NULL AND Depot IN (N'Je le garde',N'Point de collecte') AND (Sensible=0 OR Depot=N'Point de collecte')) OR (Type=1 AND Depot=N''))
 );
 CREATE INDEX IX_Annonces_Type_Date ON dbo.Annonces(Type,CreeLe DESC);
 CREATE INDEX IX_Annonces_Categorie ON dbo.Annonces(CategorieId);
END;
IF OBJECT_ID(N'dbo.Photos', N'U') IS NULL
CREATE TABLE dbo.Photos (
 AnnonceId uniqueidentifier NOT NULL REFERENCES dbo.Annonces(Id), Position int NOT NULL CHECK (Position BETWEEN 1 AND 3),
 Nom nvarchar(80) NOT NULL, Miniature nvarchar(80) NOT NULL,
 ImageJpeg varbinary(max) NOT NULL, MiniatureJpeg varbinary(max) NOT NULL,
 PRIMARY KEY (AnnonceId,Position), UNIQUE (Nom),
 CHECK (DATALENGTH(ImageJpeg) BETWEEN 1 AND 5242880), CHECK (DATALENGTH(MiniatureJpeg) BETWEEN 1 AND 5242880)
);
IF OBJECT_ID(N'dbo.Questions', N'U') IS NULL
CREATE TABLE dbo.Questions (
 AnnonceId uniqueidentifier NOT NULL REFERENCES dbo.Annonces(Id), Position int NOT NULL CHECK (Position BETWEEN 1 AND 3),
 Texte nvarchar(max) NOT NULL, ReponseHash nvarchar(200) NOT NULL, PRIMARY KEY(AnnonceId,Position)
);
IF OBJECT_ID(N'dbo.ChampsAnnonce', N'U') IS NULL
CREATE TABLE dbo.ChampsAnnonce (
 AnnonceId uniqueidentifier NOT NULL REFERENCES dbo.Annonces(Id), Nom nvarchar(200) NOT NULL,
 Valeur nvarchar(max) NOT NULL, PRIMARY KEY(AnnonceId,Nom)
);
IF OBJECT_ID(N'dbo.Brouillons', N'U') IS NULL
CREATE TABLE dbo.Brouillons (
 Auteur nvarchar(64) NOT NULL REFERENCES dbo.Utilisateurs(Login), Type int NOT NULL CHECK (Type IN (0,1)),
 Contenu xml NOT NULL, ModifieLe datetime2 NOT NULL DEFAULT SYSUTCDATETIME(), PRIMARY KEY(Auteur,Type)
);
IF OBJECT_ID(N'dbo.Initialisation', N'U') IS NULL
CREATE TABLE dbo.Initialisation (Version int NOT NULL PRIMARY KEY);
IF OBJECT_ID(N'dbo.PhotosBrouillon', N'U') IS NULL
CREATE TABLE dbo.PhotosBrouillon (
 Auteur nvarchar(64) NOT NULL, Type int NOT NULL, Position int NOT NULL CHECK(Position BETWEEN 1 AND 3),
 Nom nvarchar(80) NOT NULL, Miniature nvarchar(80) NOT NULL, ImageJpeg varbinary(max) NOT NULL, MiniatureJpeg varbinary(max) NOT NULL,
 PRIMARY KEY(Auteur,Type,Position), FOREIGN KEY(Auteur,Type) REFERENCES dbo.Brouillons(Auteur,Type) ON DELETE CASCADE,
 CHECK (DATALENGTH(ImageJpeg) BETWEEN 1 AND 5242880), CHECK (DATALENGTH(MiniatureJpeg) BETWEEN 1 AND 5242880)
);
