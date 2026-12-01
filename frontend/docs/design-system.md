# Système de conception de JobTracker

Direction : **sobre et élégante**, dans l’esprit des interfaces d’Apple (apple.com, Réglages de macOS et d’iOS). Beaucoup d’espace, de grands titres serrés, **une seule couleur d’accent** (bleu système), des boutons en pilule, des cartes blanches aux coins généreux sur un fond gris très clair, des barres en verre dépoli et un mouvement doux. La couleur sert à porter une information (statut, score, alerte), jamais à décorer.

Sources :

| Fichier | Rôle |
|---|---|
| `src/styles/_tokens.scss` | Jetons : couleurs (thèmes clair et sombre), typographie, espacements, rayons, élévations, focus, mouvement |
| `src/styles/_base.scss` | Remise à zéro, typographie de base, focus visible, mouvement réduit, utilitaires (`.visuellement-masque`, `.chiffres`, `.texte-lecture`, lien d’évitement) |
| `src/styles/_components.scss` | Classes partagées : boutons, champs, puces, tableau, menus, dialogues, alertes, notifications, glisser-déposer, couleurs de statut |
| `src/app/shared/ui/` | Composants de présentation Angular (voir plus bas) |
| `scripts/verifier-contrastes.ts` | Vérification automatique des contrastes WCAG des paires de jetons |

## Jetons

Les composants n’utilisent **que** des variables CSS. Aucune couleur en dur dans les composants.

### Couleurs

- **Neutres** : échelle de 12 paliers (`--neutre-1` à `--neutre-12`), gris zinc légèrement froid. Ils couvrent environ 90 % de l’interface.
- **Accent** : bleu système `#0071E3` pour les boutons dans les deux thèmes ; texte accent `#0062C4` en clair, `#5EAEFF` en sombre (`--bleu-*`). Rôles : `--couleur-accent` (bouton principal, sélection), `--couleur-accent-texte` (liens), `--couleur-accent-discret` (fonds de puces), `--couleur-focus`.
- **Rôles sémantiques** : `--couleur-fond`, `--couleur-surface`, `--couleur-surface-discrete`, `--couleur-surface-survol`, `--couleur-surface-superposee` (menus, dialogues), `--couleur-bordure-discrete`, `--couleur-bordure`, `--couleur-bordure-forte` (contour des champs, au moins 3:1), `--couleur-texte`, `--couleur-texte-secondaire`.
- **Sémantique** : `succes`, `avertissement`, `danger`, `info`, chacune en trois jetons : `-fond` (discret), `-texte` (fort, au moins 4,5:1 sur son fond) et `-plein` (graphiques, icônes, au moins 3:1 sur la surface).
- **Statuts de candidature** : `--statut-<statut>-fond / -texte / -point`. Brouillon neutre, Postulée bleu, Entrevue violet, Offre ambre, Acceptée vert, Refusée rouge, Abandonnée gris. La classe `.statut--<statut>` expose `--fond`, `--texte` et `--point`.
- **Score** : 70 et plus = succès (élevé), 40 à 69 = avertissement (moyen), moins de 40 = danger (faible). Voir `shared/ui/niveau-score.ts`.
- **Avatars** : 8 teintes déterministes (`--avatar-n-fond / -texte`), choisies à partir du nom de l’entreprise.

### Thèmes

Le thème clair est la valeur par défaut. Le thème sombre s’applique avec `prefers-color-scheme: dark`, sauf si l’utilisateur a forcé le thème clair. L’attribut `data-theme="light"` ou `"dark"` sur `<html>` force un thème. Le choix (Système, Clair ou Sombre) se fait dans la barre latérale ou dans la palette de commandes. Il est mémorisé dans `localStorage` sous la clé `jobtracker.theme`, avec une protection `try/catch`. Un court script dans `index.html` applique la préférence avant le démarrage d’Angular, ce qui évite un flash du mauvais thème.

### Typographie

Police système d’Apple (SF Pro Text et Display) sur iPhone, iPad et Mac ; Inter Variable (`@fontsource-variable/inter`, servie par npm, sans CDN) sur Windows et Android, qui en est la plus proche. Les titres utilisent `--police-titre`.

| Jeton | Taille | Usage |
|---|---|---|
| `--texte-xs` | 12 px | Méta, compteurs, pastilles |
| `--texte-sm` | 13 px | Libellés de champs, textes secondaires |
| `--texte-base` | 14 px | Interface (corps) |
| `--texte-md` | 16 px | Lecture longue (offre, lettre, CV), titres de section |
| `--texte-lg` | 20 px | Titres de dialogue |
| `--texte-xl` | 24 px | Titres de page |
| `--texte-2xl` | 30 px | Titres de détail, chiffres clés |

Graisses : 400, 500, 600 et 700 (grands titres). Interlignes : 1,25 (titres), 1,5 (interface), 1,65 (lecture). Les nombres utilisent des chiffres tabulaires (classe `.chiffres`). Les champs passent à 16 px sous 640 px, ce qui empêche le zoom automatique d’iOS.

### Espacements, rayons, élévation

- Espacements sur une base de 4 px : `--espace-1` (4) à `--espace-16` (64).
- Rayons : `--rayon-sm` 8 px (éléments de menu), `--rayon-md` 10 px (champs, liens de navigation, cartes du Kanban), `--rayon-lg` 18 px (cartes, menus, notifications), `--rayon-xl` 22 px (dialogues). Boutons, puces et champ de recherche sont en pilule (`--rayon-plein`).
- Élévation : un filet presque invisible (`--couleur-bordure-discrete`) et des ombres larges et diffuses (`--ombre-xs` à `--ombre-md`). `--ombre-superposition` est réservée aux menus, aux dialogues et aux notifications.
- Verre dépoli : `--couleur-verre` + `backdrop-filter` pour la barre haute et le tiroir mobile ; menus et notifications le reprennent. Les boutons secondaires et le champ de recherche utilisent le remplissage gris translucide d’Apple (`--couleur-remplissage`).

### Mouvement

Durées `--duree-rapide` (120 ms), `--duree` (180 ms) et `--duree-lente` (260 ms), courbe `--courbe-sortie`. Seuls les retours à une action sont animés : ouverture d’un menu ou d’un dialogue, déplacement d’une carte, anneau de score. Avec `prefers-reduced-motion: reduce`, toutes les durées passent à 0 et le reflet des squelettes est coupé.

## Composants (`src/app/shared/ui`)

| Composant | Rôle |
|---|---|
| `button[appBouton]`, `a[appBouton]` | Bouton sur un élément natif. Variantes `primaire`, `secondaire`, `fantome`, `danger` ; tailles `sm` (28 px), `md` (32 px) et `lg` (40 px) ; icône de début ou de fin ; état `chargement` (aria-busy) ; `seuleIcone` (exige un `aria-label`) |
| `app-icone` | Icône Lucide en SVG en ligne, 14, 16 ou 20 px. Décorative par défaut (`aria-hidden`) ; nommée si `libelle` est fourni. Le jeu d’icônes est défini dans `icones.ts` |
| `app-badge` | Étiquette compacte : neutre, accent, succès, avertissement, danger ou info |
| `app-avatar` | Initiales de l’entreprise sur une teinte déterministe. Décoratif, car le nom est toujours écrit à côté |
| `app-carte` | Conteneur de section : titre, description et zone d’actions |
| `app-entete-page` | Titre de page (`h1`, qui reçoit le focus après une navigation), description et actions |
| `app-etat-vide` | État vide ou d’erreur : icône, une phrase et une action. En variante `erreur`, il porte `role="alert"` |
| `app-squelette` | Chargement : annonce « Chargement… » une seule fois (`role="status"`), barres décoratives |
| `app-anneau-score` | Anneau SVG avec le nombre en chiffres tabulaires et le libellé « Correspondance ». C’est une image nommée (« Correspondance : 78 sur 100, élevée ») |
| `app-pastille-score` | Score compact coloré selon sa plage ; nom accessible « Score 78 sur 100 » |
| `app-pastille-statut` | Point de couleur et libellé du statut |
| `app-onglets` | Motif ARIA Tabs : flèches, Début et Fin, activation automatique |
| `ServiceConfirmation` | Confirmation (`alertdialog`). Le focus initial est sur « Annuler » ; le bouton est rouge si l’action est destructive |
| `ServiceNotifications` | Notifications (MatSnackBar stylée) : succès, info, avertissement, erreur. Annoncées en `aria-live` poli |

Page Offres suggérées (`features/offres-suggerees/`) : cartes `app-carte-offre-suggeree` (pastille de score ou badge « Non noté », titre-lien vers l’annonce d’origine avec « (ouvre un nouvel onglet) » masqué, étiquettes vertes des points forts et neutres des compétences à travailler, extrait limité à 3 lignes avec « Voir plus » en `aria-expanded`, source et actions nommées par le titre de l’offre). Le compteur de la navigation (`.compteur-nav`) reprend le fond accent discret (accent plein sur le lien actif) ; en barre repliée, il devient un point `--couleur-accent-texte` et le nombre reste dans le nom accessible (« Offres suggérées, 6 nouvelles »).

Composants applicatifs notables : la palette de commandes (`core/palette`), le champ « Entreprise » en combobox (`features/candidatures/creation/champ-entreprise.ts`) et la page Candidatures (voir plus bas).

Material n’est plus utilisé que pour MatSnackBar, dont l’apparence est réglée par les jetons. Le CDK fournit le glisser-déposer, les superpositions, les dialogues, les menus et l’accessibilité (piège à focus, `LiveAnnouncer`).

## Page Candidatures (à la manière d’Azure Boards)

Fichiers : `features/candidatures/kanban/` (page, tableau, liste, carte, filtres, paramètres) et `features/candidatures/panneau/`.

- **Barre d’outils** : titre, sélecteur de vue **Tableau | Liste** (groupe de boutons radio natifs stylé en contrôle segmenté, flèches au clavier) et « Paramètres du tableau » (dialogue CDK). Dessous, la barre de filtres en ligne (`role="search"`) : mot-clé, Entreprise, Type d’emploi et Mode de travail (boutons de divulgation `aria-expanded` ouvrant des cases à cocher natives), score minimal (50 ou 75), « Relance due » (`aria-pressed`). Un filtre actif prend le contour accent ; les filtres actifs sont repris en puces retirables (« Retirer le filtre Entreprise : Desjardins »), suivies de « Effacer les filtres » et du résumé « 2 candidatures sur 12 ». Le nombre de résultats est annoncé 600 ms après la dernière frappe.
- **Adresse** (`etat-url.ts`) : `?vue=liste&q=…&entreprise=e1,e2&score=75&relance=1&type=Contrat&mode=Hybride&detail=<id>`. Les filtres remplacent l’entrée d’historique ; la vue et le panneau en ajoutent une (le bouton Précédent ferme le panneau). La coquille ne déplace plus le focus quand seuls les paramètres changent.
- **Colonnes** : en-tête avec point de statut, nom et nombre ; avec une limite, « 2/5 », et au-delà, fond avertissement + icône + texte « Limite dépassée » (nom accessible « 6 candidatures, limite de 5 dépassée »). Une colonne repliée devient un bandeau de 44 px (bouton « Déplier la colonne … » avec `aria-expanded`, libellé pivoté) qui reste une zone de dépôt. Refusée et Abandonnée sont repliées par défaut. « Nouvelle candidature » est en tête de Brouillon.
- **Couloirs** : « À relancer » (relance due) et « Autres », chacun repliable. Le couloir est dérivé : déposer dans un autre couloir ne change que le statut. Une seule grille CSS garde les colonnes alignées entre l’en-tête et les couloirs.
- **Cartes** : barre gauche de 3 px selon la plage de score de la carte (**≥ 70 succès, 40 à 69 avertissement, < 40 danger, sans score neutre**, `plageScoreCarte`), le score étant toujours écrit ; ligne méta (numéro `#A3F2` en chasse fixe, date relative), titre (3 lignes au plus), entreprise, champs en paires libellé/valeur (Score, Relance, Mode), puis jusqu’à 3 étiquettes de compétences manquantes (suffixes « (obligatoire) » et explications retirés) et « +N ». Chaque champ s’active ou se masque dans les paramètres.
- **Panneau latéral** : CDK Dialog ancré à droite, 560 px, plein écran sous 640 px, fond assombri sans flou. En-tête : numéro, titre (`h2`, nom du dialogue), « Ouvrir en pleine page », fermer (focus initial). Le corps est `app-detail-candidature` en mode `panneau` (une colonne, sans `h1`), le même composant que la page `/candidatures/:id`. Chaque modification est répercutée sur le tableau.
- **Liste** : tableau dense triable (`aria-sort`, boutons dans les en-têtes, légende masquée qui décrit le tri) ; le titre est un lien, toute la ligne est cliquable, l’anneau de focus est dessiné sur la ligne. Sous 768 px, chaque ligne devient une carte.
- **Paramètres** (`parametres-tableau.ts`) : clé `jobtracker.tableau.parametres`, validés champ par champ à la lecture ; stockage bloqué ou JSON invalide → valeurs par défaut.

Note : les seuils de la barre des cartes (70/40) sont les mêmes que ceux de l’anneau et des pastilles de score (`niveau-score.ts`), pour qu’un score ait toujours la même couleur partout.

## Règles d’accessibilité (WCAG 2.2 AA)

1. **Contraste** : au moins 4,5:1 pour le texte et au moins 3:1 pour les composants et les graphiques, dans les deux thèmes. Toute nouvelle paire de jetons s’ajoute à `scripts/verifier-contrastes.ts` (`npm run check:contrast`, exécuté par `npm run test:ci`).
2. **Focus visible partout** : contour de 2 px couleur accent, décalé de 2 px (`:focus-visible`). Il n’est jamais retiré sans être remplacé. Pour un lien étendu, l’anneau est dessiné sur la carte ou la ligne entière.
3. **Jamais la couleur seule** : un statut a toujours un libellé, un score son nombre, une alerte une icône et un texte.
4. **Cibles d’au moins 24 × 24 px** : les boutons font 28 px ou plus, les boutons-icônes au moins 24 px.
5. **Tout contrôle a un nom** : `<label for>` visible ou masqué, sinon `aria-label` sur les boutons-icônes.
6. **Erreurs de formulaire** : message sous le champ, relié par `aria-describedby`, avec `aria-invalid="true"`. À l’envoi, le focus va au premier champ invalide et le nombre d’erreurs est annoncé.
7. **Dialogues** : focus piégé, `Échap` ferme, et le focus revient à l’élément d’origine (CDK Dialog).
8. **Alternatives au glisser-déposer** (2.5.7) : chaque carte du tableau a un menu « Déplacer vers… ». Chaque déplacement est annoncé.
9. **Mises à jour annoncées** : notifications, progression de la création, résultats de recherche et déplacements, en `aria-live="polite"`.
10. **Structure** : `lang="fr-CA"`, lien « Aller au contenu », repères (`header`, `nav`, `main`), un seul `h1` par page, titre de document par route (« Tableau de bord · JobTracker »).
11. **Focus non masqué** (2.4.11) : `scroll-padding` compense la barre haute collante et la barre d’enregistrement.
12. **Mouvement réduit respecté** ; aucun contenu ne clignote.

Contrôles automatisés : `src/app/a11y/axe.spec.ts` exécute axe-core (règles WCAG A et AA) sur la coquille, la page Candidatures (page entière, barre de filtres, carte avec étiquettes, couloirs et colonne repliée, vue Liste, panneau latéral), la connexion, l’anneau de score et l’état vide. Les règles `color-contrast` et `target-size` sont désactivées dans jsdom, qui ne calcule ni rendu ni mise en page ; le contraste est vérifié par le script sur les jetons.

## Rédaction

L’interface est en français du Québec, en casse de phrase. Les verbes sont clairs et une action garde le même nom tout au long du parcours (« Créer et analyser », puis « Candidature créée »). Un message d’erreur dit ce qui s’est passé et comment corriger. Un état vide propose toujours une action.
