using ObjetsTrouves.Models;
using System.Drawing.Imaging;

namespace ObjetsTrouves.Services;
internal static class SelfTests
{
    public static void Run()
    {
        string temp = Path.Combine(Path.GetTempPath(), "ObjetsTrouves-test-" + Guid.NewGuid().ToString("N"));
        var results = new List<string>();
        int failures = 0;
        string dbName = "ObjetsTrouvesTest_" + Guid.NewGuid().ToString("N"), demoName = "ObjetsTrouvesTest_" + Guid.NewGuid().ToString("N");
        SprintController? main = null, demoService = null;
        void Test(string label, Action body)
        {
            try
            {
                body();
                results.Add("PASS | " + label);
            }
            catch (Exception e)
            {
                results.Add("FAIL | " + label + " | " + e.Message);
                failures++;
            }
        }

        void Assert(bool value)
        {
            if (!value)
                throw new Exception("Assertion non satisfaite.");
        }

        void Refused(Action body)
        {
            try
            {
                body();
            }
            catch (InvalidOperationException)
            {
                return;
            }

            throw new Exception("L'opération aurait dû être refusée.");
        }

        try
        {
            var s = main = new SprintController(temp, dbName);
            Test("Construction des nouveaux contrôles WinForms", () =>
            {
                using var choice = new ObjetsTrouves.Views.ChoiceForm();
                using var card = new ObjetsTrouves.Views.AnnonceCard();
                using var dashboard = new ObjetsTrouves.Views.DashboardForm();
                Assert(choice.Controls.Count > 0 && card.Controls.Count > 0 && dashboard.Controls.Count > 0);
            });
            Test("Exemples fictifs facultatifs et idempotents", () =>
            {
                var demo = demoService = new SprintController(Path.Combine(temp, "demo"), demoName);
                Assert(demo.Login("etudiant", "Etudiant123!"));
                var assets = Path.Combine(AppContext.BaseDirectory, "Assets");
                demo.AddDemoExamples(assets);
                demo.AddDemoExamples(assets);
                Assert(demo.List(TypeAnnonce.Trouve).Count == 2 && demo.List(TypeAnnonce.Perdu).Count == 1);
                var fresh = new SprintController(Path.Combine(temp, "demo-fresh"), demoName);
                Assert(fresh.Login("etudiant", "Etudiant123!"));
                var found = fresh.List(TypeAnnonce.Trouve);
                Assert(found.Count == 2 && found.All(a => a.Photos.Count == 1 && fresh.Photos.Exists(a.Photos[0])));
            });
            Test("Schéma et catalogue SQL Server", () =>
            {
                var repo = new SqlRepository(dbName);
                using var db = repo.Open();
                var count = SqlRepository.Query(db, null, "SELECT COUNT(*) FROM dbo.Categories", r => r.GetInt32(0)).Single();
                Assert(count == 10);
            });
            Test("Identifiants incorrects", () => Assert(!s.Login("etudiant", "bad")));
            Test("Authentification étudiant", () => Assert(s.Login("etudiant", "Etudiant123!")));
            var normal = s.Categories().First(c => !c.Sensible);
            var sensitive = s.Categories().First(c => c.Sensible);
            var zone = s.Zones().First();
            Test("Formulaires étudiant et échelle DPI", () =>
            {
                using var login = new ObjetsTrouves.Views.LoginForm(s);
                using var board = new ObjetsTrouves.Views.DashboardForm(s);
                using var lost = new ObjetsTrouves.Views.DeclarationForm(s, TypeAnnonce.Perdu);
                using var found = new ObjetsTrouves.Views.DeclarationForm(s, TypeAnnonce.Trouve);
                foreach (var f in new Form[]
                {
                    login,
                    board,
                    lost,
                    found
                }

                )
                {
                    _ = f.Handle;
                    f.PerformLayout();
                    Assert(f.Controls.Count > 0);
                    results.Add($"INFO | {f.Name} | {f.DeviceDpi} DPI | {f.ClientSize}");
                }
            });
            Annonce Lost() => new AnnoncePerdue
            {
                CategorieId = normal.Id,
                Description = "Sac bleu",
                DateObjet = DateTime.Now.AddMinutes(-1)
            };
            Annonce Found() => new AnnonceTrouvee
            {
                CategorieId = normal.Id,
                SousCategorie = SprintController.Items(normal.SousCategories).First(),
                ZoneId = zone.Id,
                Description = "Objet bleu",
                Depot = SprintController.Garde,
                DateObjet = DateTime.Now.AddMinutes(-1)
            };
            Test("Étudiant ne peut pas modifier le catalogue", () => Refused(() => s.SaveCategory(normal)));
            Test("Perdu sans photo, zone inconnue et statut OPEN", () =>
            {
                s.Publish(Lost());
                Assert(s.List(TypeAnnonce.Perdu).Single().Statut == "OPEN");
            });
            Test("Description vide refusée", () =>
            {
                var a = Lost();
                a.Description = " ";
                Refused(() => s.Publish(a));
            });
            Test("Description trop longue refusée", () =>
            {
                var a = Lost();
                a.Description = new string ('x', 1001);
                Refused(() => s.Publish(a));
            });
            Test("Date future refusée", () =>
            {
                var a = Lost();
                a.DateObjet = DateTime.Now.AddDays(1);
                Refused(() => s.Publish(a));
            });
            Test("Trouvé sans photo refusé", () => Refused(() => s.Publish(Found())));
            Test("Faux type de fichier refusé", () => Refused(() => s.Photos.Import("fake jpg"u8.ToArray())));
            Test("Plus de 5 Mo refusé", () => Refused(() => s.Photos.Import(new byte[PhotoService.MaxBytes + 1])));
            Photo? photo = null;
            Test("Compression et miniature JPEG", () =>
            {
                using var bitmap = new Bitmap(1600, 800);
                using var stream = new MemoryStream();
                bitmap.Save(stream, ImageFormat.Jpeg);
                photo = s.Photos.Import(stream.ToArray());
                Assert(s.Photos.Exists(photo));
                using var preview = s.Photos.Preview(photo);
                Assert(preview.Width <= 320 && preview.Height <= 320);
                using var original = Image.FromFile(Path.Combine(temp, "photos", photo.Nom));
                Assert(original.Width == 1280 && original.Height == 640);
            });
            if (photo != null)
            {
                var p = photo;
                Test("Trouvé avec photo mais sans question refusé", () =>
                {
                    var a = Found();
                    a.Photos.Add(p);
                    Refused(() => s.Publish(a));
                });
                Test("Trouvé sensible, dépôt imposé et confidentialité", () =>
                {
                    var a = Found();
                    a.CategorieId = sensitive.Id;
                    a.SousCategorie = SprintController.Items(sensitive.SousCategories).First();
                    a.Photos.Add(p);
                    a.Questions.Add(new() { Texte = "Quel signe ?", ReponseHash = SprintController.Hash("signe unique") });
                    s.Publish(a);
                    var result = s.List(TypeAnnonce.Trouve).Single();
                    Assert(result.Depot == SprintController.PointCollecte && result.Photos.Count == 0 && result.Questions.Count == 0 && result.Auteur == "");
                    s.Publish(a);
                    Assert(s.List(TypeAnnonce.Trouve).Count == 1);
                });
            }

            Test("Photos et questions stockées dans SQL", () =>
            {
                var repo = new SqlRepository(dbName);
                using var db = repo.Open();
                Assert(SqlRepository.Query(db, null, "SELECT COUNT(*) FROM dbo.Photos WHERE DATALENGTH(ImageJpeg)>0", r => r.GetInt32(0)).Single() == 1);
                Assert(SqlRepository.Query(db, null, "SELECT COUNT(*) FROM dbo.Questions", r => r.GetInt32(0)).Single() == 1);
            });
            Test("Réponse hachée avec sel et vérifiable", () =>
            {
                var h = SprintController.Hash("test secret");
                Assert(h != SprintController.Hash("test secret") && SprintController.Check("test secret", h) && !SprintController.Check("incorrect", h));
            });
            Test("Brouillon persistant par type et reprise", () =>
            {
                var a = Lost();
                s.SaveDraft(new() { Annonce = a, EnvoiDemande = true });
                var r = s.LoadDraft(TypeAnnonce.Perdu);
                Assert(r?.Annonce.Id == a.Id && r.EnvoiDemande);
                s.ClearDraft(TypeAnnonce.Perdu);
                Assert(s.LoadDraft(TypeAnnonce.Perdu) == null);
            });
            Test("Administrateur authentifié et déclaration interdite", () =>
            {
                Assert(s.Login("admin", "Admin123!"));
                Refused(() => s.Publish(Lost()));
            });
            Test("Paramétrage administrateur", () =>
            {
                using var settings = new ObjetsTrouves.Views.SettingsForm(s);
                _ = settings.Handle;
                Assert(settings.Controls.Count > 0);
            });
            Test("Catégorie en doublon refusée", () =>
            {
                var c = new Categorie
                {
                    NomFr = normal.NomFr,
                    NomAr = "اختبار",
                    NomEn = "Test"
                };
                Refused(() => s.SaveCategory(c));
            });
            Test("Créer et modifier catégorie et zone", () =>
            {
                var c = new Categorie
                {
                    NomFr = "Test",
                    NomAr = "اختبار",
                    NomEn = "Test"
                };
                s.SaveCategory(c);
                c.NomFr = "Test modifié";
                s.SaveCategory(c);
                Assert(s.Categories(true).Any(x => x.Id == c.Id && x.NomFr == c.NomFr));
                var z = new Zone
                {
                    Nom = "Zone test",
                    Type = "Salle"
                };
                s.SaveZone(z);
                z.Nom = "Zone test 2";
                s.SaveZone(z);
                Assert(s.Zones(true).Any(x => x.Id == z.Id && x.Nom == z.Nom));
            });
            Test("Désactivation sans suppression historique", () =>
            {
                normal.Active = false;
                s.SaveCategory(normal);
                zone.Active = false;
                s.SaveZone(zone);
                Assert(!s.Categories().Any(x => x.Id == normal.Id) && !s.Zones().Any(x => x.Id == zone.Id));
                Assert(s.List(TypeAnnonce.Perdu).Count == 1 && s.CategoryName(normal.Id) == normal.NomFr);
                Assert(s.Login("etudiant", "Etudiant123!"));
                Refused(() => s.Publish(Lost()));
            });
            Test("Brouillon et photos depuis SQL, sans cache précédent", () =>
            {
                Assert(s.Login("etudiant", "Etudiant123!"));
                var a = Lost();
                a.CategorieId = s.Categories().First().Id;
                using var bitmap = new Bitmap(50, 50);
                using var stream = new MemoryStream();
                bitmap.Save(stream, ImageFormat.Jpeg);
                a.Photos.Add(s.Photos.Import(stream.ToArray()));
                a.Champs["Couleur"] = "Bleu";
                s.SaveDraft(new() { Annonce = a, EnvoiDemande = true });
                var fresh = new SprintController(Path.Combine(temp, "draft-fresh"), dbName);
                Assert(fresh.Login("etudiant", "Etudiant123!"));
                var draft = fresh.LoadDraft(TypeAnnonce.Perdu);
                Assert(draft != null && draft.Annonce.Photos.Count == 1 && fresh.Photos.Exists(draft.Annonce.Photos[0]) && draft.Annonce.Champs["Couleur"] == "Bleu");
                s.ClearDraft(TypeAnnonce.Perdu);
            });
            Test("Persistance après redémarrage", () =>
            {
                var again = new SprintController(Path.Combine(temp, "fresh"), dbName);
                Assert(again.Login("etudiant", "Etudiant123!") && again.List(TypeAnnonce.Perdu).Count == 1);
            });
        }
        catch (Exception e)
        {
            results.Add("FAIL | Initialisation | " + e);
            failures++;
        }
        finally
        {
            foreach (var pair in new[]
            {
                (main, dbName),
                (demoService, demoName)
            }

            )
                try
                {
                    if (pair.Item1 != null)
                        pair.Item1.DropTestDatabase(pair.Item2);
                    else
                        new SqlRepository(pair.Item2).DropTestDatabase(pair.Item2);
                }
                catch (Exception e)
                {
                    results.Add("FAIL | Nettoyage base test " + pair.Item2 + " | " + e.Message);
                    failures++;
                }

            try
            {
                Directory.Delete(temp, true);
            }
            catch
            {
            }
        }

        results.Add($"Bilan : {failures} échec(s). Date : {DateTime.Now:O}");
        string report = Path.Combine(AppContext.BaseDirectory, "rapport-tests.txt");
        File.WriteAllLines(report, results);
        Environment.ExitCode = failures == 0 ? 0 : 1;
    }
}
