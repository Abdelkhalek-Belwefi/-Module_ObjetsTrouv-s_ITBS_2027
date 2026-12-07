# Recette fonctionnelle — Sprint 1 (29 points)

Statut de cette fiche : scénarios à exécuter sur Windows ; pas de résultat d'exécution certifié.

| ID | Exigence / source | Résultat attendu | Vérification |
|---|---|---|---|
| BF-11 | Sprint p. 7–8, séquence paramétrer | Admin seul : création, modification, désactivation catégorie et zone ; noms FR/AR/EN, icône, sensible, conservation, sous-catégories, champs spécifiques | Comptes et CRUD, doublon, désactivation historique ; tests auto + manuels |
| BF-01 | Sprint p. 4–5, séquence trouvé | 1–3 photos, catégorie/sous-catégorie, description max 1000, zone, date non future, dépôt, 1–3 questions/réponses, OPEN | Déclaration valide, zéro photo, zéro question, futur, catégorie désactivée ; auto + manuel |
| BF-02 | Sprint p. 5–6, séquence perdu | Catégorie et description obligatoires, zone inconnue autorisée, date non future, photo facultative (max 1) | Publier sans photo, vérifier OPEN ; tester date et champs absents |
| BF-05 | Cahier des charges p. 1 | Dix catégories initiales, association par identifiant, sensible → dépôt obligatoire pour trouvé ; invitation pour perdu | Catégorie Clés, photo publique absente, catégorie renommée/désactivée |
| BF-04 | Sprint p. 6–7, séquence photos | Galerie/caméra, aperçu, remplacer/supprimer/réordonner ; JPEG PNG WebP HEIC ; limite 5 Mo ; 1280 px, miniature, nom aléatoire, GPS supprimé | Photos JPEG, PNG, WebP, HEIC réelles ; fausse extension ; fichier >5 Mo ; vérifier EXIF ; webcam réelle |
| Précondition | Sprint p. 2 | Connexion et rôle adéquat | Mot de passe incorrect, boutons étudiant/admin distincts |
| Alternative locale | Sprint p. 3 et 7 | Brouillon restauré et tentative locale reprise ; aucun serveur distant disponible | Fermer/réouvrir ; test d'interruption d'écriture local ; restauration |

## Tests manuels complémentaires

- Déplacer une photo de la 3e position à la 1re, vérifier l'ordre sur la fiche.
- Remplacer une photo puis annuler le sélecteur ; vérifier que la photo d'origine n'a pas changé.
- Ajouter une quatrième photo trouvée et une deuxième photo perdue : impossible.
- Vérifier que les réponses ne figurent pas en clair dans `database.json` ni dans `draft-*.json`.
- Tester création d'une catégorie avec doublon (majuscule/minuscule et espaces), durée, zone modifiée, réactivation.
- Tester l'ouverture de tous les formulaires avec Maj+F7 dans Visual Studio.
- Tester l'application sur un écran 1366×768 et avec mise à l'échelle Windows 125 %.
- Tester fermeture/réouverture et affichage des objets sans photo et sensibles.

## Décisions de réalisation

Le cahier des charges mentionne une application intégrée et les diagrammes corrigés distinguent interface, API, base et stockage. Pour fournir une solution autonome sans serveur ITBS, les services et la persistance sont dans le processus desktop. Une migration future vers API/SQL et stockage serveur est nécessaire. Le point de collecte est un libellé unique, les zones et sous-catégories initiales sont des données de démonstration à valider avec ITBS. Pas de suppression physique d'une catégorie ou zone par l'interface : désactivation uniquement. La règle « aucune photo publique » V1 prévaut sur le floutage V2.

## Recette visuelle — édition Figma

- Vérifier la sidebar, le bandeau, les cartes, le violet et les onglets Tous / Perdu / Trouvé par rapport aux trois captures de `Sources/Figma`.
- Ouvrir la fenêtre « Que souhaitez-vous déclarer ? », annuler, puis tester chacune des deux options.
- Vérifier l’accueil vide, charger les exemples facultatifs deux fois (3 annonces sans doublon), vérifier les compteurs, les onglets et l’ouverture de la fiche.
- Redimensionner la fenêtre : les cartes passent de 3 à 2 puis 1 colonne selon la largeur disponible. Vérifier le défilement et le menu de déconnexion.
- Ouvrir `ChoiceForm` et `AnnonceCard` dans le Designer de Visual Studio.
- Vérifier que les fonctions hors Sprint 1 restent désactivées, et que l’administrateur accède uniquement au paramétrage et à la consultation.
