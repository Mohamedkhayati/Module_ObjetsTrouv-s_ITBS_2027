# ITBS • Objets trouvés — Sprint 1

Solution issue du [dépôt de Mohamed Khayati](https://github.com/Mohamedkhayati/Module_ObjetsTrouv-s_ITBS_2027/tree/d207b7d351abe469fff5ff53e5fbcab595cfa24d), révision d207b7d. Les conflits de fusion ont été résolus en conservant SQL Server. La cible est Windows x64 et .NET 8.

## Démarrage

1. Extraire toute l’archive, par exemple sous `C:\ITBS`. Ne pas lancer depuis l’aperçu du ZIP.
2. Dans Visual Studio Installer, ouvrir **Modifier**, cocher **Développement Desktop .NET**, puis vérifier **SDK .NET 8**, les outils de ciblage .NET 8 et **SQL Server Express LocalDB** dans les composants individuels. Pour la webcam, prévoir le redistribuable Microsoft Visual C++ 2015–2022 x64 et autoriser les applications de bureau à utiliser la caméra.
3. Dans Visual Studio 2022 avec prise en charge de .NET 8 ou Visual Studio 2026, ouvrir **ObjetsTrouves.sln**. La première restauration NuGet nécessite Internet. Compiler avec Ctrl+Maj+B, puis F5. Les formulaires se trouvent dans Views. Utiliser Maj+F7 pour ouvrir le concepteur.
4. Pour utiliser la compilation fournie, lancer **Windows-x64/ObjetsTrouves.exe** avec les DLL du dossier, le runtime Windows Desktop .NET 8 x64 et LocalDB. Les modifications du code source apparaissent dans la version lancée par F5. Pour actualiser le dossier compilé, exécuter `dotnet publish ObjetsTrouves -c Release -o Windows-x64` après fermeture de l’application.

| Profil | Champ CIN ou identifiant | Mot de passe |
|---|---|---|
| Étudiant | etudiant | Etudiant123! |
| Administration | admin | Admin123! |

Les comptes sont locaux. L’application n’envoie aucun identifiant au portail ITBS. Les exemples sont fictifs et facultatifs. Cliquer deux fois sur le chargement ne crée pas de doublons.

## Base depuis Visual Studio

Au premier F5, le programme se connecte à `(localdb)\MSSQLLocalDB` avec le compte Windows, crée **ITBS_Sprint1_Net8** si nécessaire, exécute le schéma embarqué dans `ObjetsTrouves/Data/Schema.sql`, puis initialise deux comptes, dix catégories et six zones. La base antérieure ObjetsTrouvesSprint1 reste indépendante. Les anciens fichiers XML ne sont pas importés.

Ouvrir **Affichage → Explorateur d’objets SQL Server → Ajouter SQL Server**. Saisir le serveur ci-dessus, choisir l’authentification Windows puis actualiser **Bases de données → ITBS_Sprint1_Net8 → Tables**. Ouvrir `ObjetsTrouves/Data/Verifier.sql` sur la même connexion et exécuter pour afficher les catégories, les zones et le nombre de photos et questions par annonce. Le script de vérification est en lecture seule.

## Démonstration et recette

| Référence | Manipulation | Résultat attendu |
|---|---|---|
| Tableau 2 | Se connecter avec le profil étudiant. Charger les trois exemples, puis utiliser Tous, Perdu et Trouvé. | Deux objets trouvés et un perdu dans une base neuve. Les compteurs sont calculés à partir des annonces. |
| BF-01 • Tableau 3 | Choisir Trouvé, Électronique, Téléphone, Bibliothèque. Saisir une description, sélectionner le dépôt, ajouter une photo de Assets, une question et sa réponse. | Confirmation, statut OPEN et ouverture de la fiche. Les questions, réponses et l’auteur restent privés. |
| BF-01 • Limites | Tester sans image, sans zone, sans question ou avec une date future. | Refus explicite. La description est limitée à 1 000 caractères. |
| BF-02 • Tableau 4 | Choisir Perdu, une catégorie, une description et Inconnue. Publier sans image. | Annonce OPEN, zone inconnue, sans dépôt ni question. Une photo est facultative. |
| BF-04 • Tableau 5 | Ajouter jusqu’à trois photos avant publication, changer la première, déplacer la seconde puis en supprimer une. Essayer la webcam. | L’ordre est conservé, la première image devient la couverture. Les fichiers de plus de 5 Mio ou de format non pris en charge sont refusés. |
| BF-05 | Choisir Clés, Documents et cartes ou Portefeuille et sacs. | Pour Trouvé, le dépôt est imposé et l’image requise reste privée. Pour Perdu, une invitation au point de collecte apparaît. Le groupe Portefeuille et sacs entier est sensible par défaut et reste paramétrable. |
| BF-11 • Tableau 6 | Se reconnecter avec admin. Ouvrir Paramétrage, créer une catégorie avec les trois noms, une icône, une durée et des champs séparés par des points-virgules. Créer une zone, modifier, désactiver puis réactiver. | Les doublons sont refusés. Les références inactives disparaissent de la saisie, les anciennes annonces restent liées. La suppression physique n’est pas proposée. |
| Brouillons | Fermer une saisie puis rouvrir le même type. En cas d’indisponibilité SQL après ouverture, garder le formulaire ouvert et rétablir le service. | Une sauvegarde par type et par compte. Après une tentative de publication interrompue, le formulaire réessaie toutes les 15 secondes environ, hors délai SQL. Toute modification annule l’envoi en attente. |
| Échelle 125 % | Régler Windows sur 125 %, relancer, tester à 1 920 × 1 080 puis 1 366 × 768. | Les cartes se réorganisent sur deux ou trois colonnes. Sur petit écran, utiliser les barres de défilement pour accéder aux actions des formulaires. |

## Organisation

- **Models** porte Annonce, AnnonceTrouvee et AnnoncePerdue, les catégories, zones, utilisateurs, brouillons, questions et photos. Les règles communes et propres à chaque type sont dans Valider.
- **Views** contient les sept formulaires et la carte réutilisable. Les maquettes guident la connexion, le tableau de bord et le choix du type. Les statistiques de restitution, favoris, notifications et réclamations des sprints ultérieurs sont exclus. Le champ rapide filtre les descriptions, sous-catégories et valeurs présentes à l’écran.
- **Controllers** coordonne la session, les rôles, les transactions de publication, les brouillons et le catalogue.
- **Repositories** exécute les requêtes ADO.NET paramétrées et conserve les photos en varbinary(max). La publication utilise un identifiant stable pour permettre une reprise sans doublon.
- **Services** vérifie la signature et le décodage des images, corrige l’orientation, supprime les métadonnées et génère des JPEG de 1 280 px maximum avec miniatures de 320 px. Les noms sont aléatoires. Le traitement s’effectue localement, sans serveur distant.
- **TestsMetier** contient les contrôles portables. **ObjetsTrouves/Tests** contient les essais WinForms et SQL Server.

## Vérification et dépannage

Depuis la racine extraite, exécuter `dotnet run --project TestsMetier -c Release`. Le résultat obtenu lors de la préparation est dans **Resultats_metier.txt**. Ces tests couvrent les règles métier, les brouillons XML et le traitement de photos, y compris la lecture HEIC.

Sous Windows, fermer l’application puis lancer **Tester_Windows.cmd**. Il appelle l’exécutable avec `--self-test`, crée deux bases de test aux noms aléatoires, vérifie les formulaires, le catalogue, les droits, les brouillons, la confidentialité et la persistance, puis supprime ses bases temporaires. Le rapport est écrit dans **Windows-x64/rapport-tests.txt**. La webcam et l’aspect visuel à 125 % restent à examiner manuellement. Ces tests Windows n’ont pas été exécutés dans l’environnement Linux de préparation.

- Si LocalDB est introuvable, vérifier le composant dans Visual Studio Installer. Dans le terminal de Visual Studio exécuter `sqllocaldb info`. Si MSSQLLocalDB est absente, exécuter `sqllocaldb create MSSQLLocalDB`, puis `sqllocaldb start MSSQLLocalDB`. Relancer F5.
- Si le runtime est absent, vérifier avec `dotnet --list-runtimes` que Microsoft.WindowsDesktop.App 8.x est installé en x64. Une version 10 seule ne suffit pas.
- Si le projet est déchargé ou si une erreur XML réapparaît, ouvrir la solution extraite dans un dossier neuf. La version GitHub initiale contient des marqueurs de conflit. Ne pas recopier son ancien .csproj.
- En cas de caméra indisponible, vérifier les autorisations Windows, fermer les autres applications de capture ou utiliser Galerie.

## Limites de cette version pédagogique

L’interface est en français. Les libellés de catégories sont enregistrés en français, arabe et anglais. L’authentification et le chargement initial exigent LocalDB. Les brouillons et photos sont aussi conservés dans le profil Windows sous `%LOCALAPPDATA%\ITBS\ObjetsTrouvesNet8`. Les mots de passe et les réponses sont hachés avec PBKDF2-SHA256 et sel individuel. Les questions sont privées dans l’interface. Le propriétaire du compte Windows garde accès à sa base et au cache. Utiliser des données fictives, notamment pour les pièces d’identité. Le contrôle des coordonnées ne détecte pas tous les textes possibles. L’intégration au portail réel et un stockage distant à accès cloisonné restent à prévoir avant déploiement sur le campus.
