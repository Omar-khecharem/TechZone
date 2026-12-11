# TechZone — Boutique e-commerce ASP.NET Core MVC (.NET 10)

> **La technologie, bien choisie.**
> Une boutique en ligne complète (catalogue, panier, favoris, commandes, compte client, back-office admin) avec un assistant d'achat intelligent **TechZoneMagic** propulsé par Cloudflare Workers AI, construite avec ASP.NET Core MVC, Entity Framework Core et SQL Server.

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspnet/core/mvc/overview)
[![EF Core](https://img.shields.io/badge/EF%20Core-10.0.15-512BD4?logo=dotnet&logoColor=white)](https://learn.microsoft.com/ef/core/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-LocalDB-CC2927?logo=microsoftsqlserver&logoColor=white)](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb)
[![Cloudflare Workers AI](https://img.shields.io/badge/Cloudflare-Workers%20AI-F38020?logo=cloudflare&logoColor=white)](https://developers.cloudflare.com/workers-ai/)
[![xUnit](https://img.shields.io/badge/tests-64%20passing-16a34a?logo=xunit&logoColor=white)](TechZone.Tests)
[![GitHub](https://img.shields.io/badge/GitHub-Omar--khecharem%2FTechZone--AspDotNes-181717?logo=github)](https://github.com/Omar-khecharem/TechZone-AspDotNes)

---

## Sommaire

- [Aperçu](#-aperçu)
- [Fonctionnalités](#-fonctionnalités)
- [TechZoneMagic (assistant IA)](#-techzonemagic-assistant-ia)
- [Stack technique](#-stack-technique)
- [Architecture](#-architecture)
- [Structure du dépôt](#-structure-du-dépôt)
- [Modèle de données](#-modèle-de-données)
- [Pages et routes](#-pages-et-routes)
- [Sécurité et règles métier](#-sécurité-et-règles-métier)
- [Démarrage rapide](#-démarrage-rapide)
- [Configuration](#-configuration)
- [Base de données et migrations](#-base-de-données-et-migrations)
- [Données de démonstration](#-données-de-démonstration)
- [Front-end et interactions](#-front-end-et-interactions)
- [Tests](#-tests)
- [Conventions de développement](#-conventions-de-développement)
- [Limites connues et feuille de route](#-limites-connues-et-feuille-de-route)
- [Auteur](#-auteur)
- [Licence](#-licence)

---

## Aperçu

**TechZone** est une application web e-commerce fonctionnelle et pédagogique, développée en **C# / ASP.NET Core MVC** sur **.NET 10**. Elle couvre l'intégralité du parcours d'achat et un back-office d'administration :

1. Exploration du catalogue avec recherche, filtres, tri et pagination.
2. Consultation d'une fiche produit détaillée.
3. Inscription / connexion sécurisées (ASP.NET Core Identity) avec photo de profil.
4. Panier persistant en base, ajout groupé et vérification du stock.
5. Favoris persistés en base et page « Mes favoris » accessible depuis le compte.
6. Validation de commande avec adresse de livraison et paiement à la livraison.
7. Historique, détail et confirmation de commande côté client.
8. **TechZoneMagic** : un assistant qui recommande une sélection de produits à partir d'un besoin exprimé en langage naturel et d'un budget.
9. **Espace administrateur** : tableau de bord analytique, gestion produits/catégories/commandes/clients, médias de l'accueil, abonnés newsletter et suivi des visiteurs.
10. Newsletter, bandeau de consentement cookies et suivi de visites anonymisé.

L'interface est **entièrement en français**, responsive, et suit une direction artistique « high-tech premium » : polices **Inter** et **Sora** (Google Fonts), palette bleu nuit / bleu électrique, logo maison et micro-interactions accessibles.

---

## Fonctionnalités

### Catalogue
- Recherche par nom de produit.
- Filtrage par catégorie avec compteur de produits.
- Filtrage par plage de prix (double curseur) et disponibilité.
- Tri : en vedette (popularité), prix croissant/décroissant, nom A–Z, nouveautés.
- Pagination conservant tous les filtres actifs.
- Bascule grille / liste mémorisée dans `localStorage`.
- **Comparateur** jusqu'à 3 produits (mémorisé côté client, modale `<dialog>` native).
- Ajout groupé au panier (jusqu'à 5 produits par requête, en AJAX ou formulaire classique).

### Compte client
- Inscription avec prénom, nom, e-mail unique et mot de passe robuste.
- Connexion / déconnexion, verrouillage en cas d'échecs répétés.
- Profil modifiable (prénom, nom, téléphone, **photo de profil** uploadée) ; l'e-mail reste en lecture seule.
- Résumé des commandes récentes sur le profil.
- Messages d'erreur Identity traduits en français (`FrenchIdentityErrorDescriber`).
- Redirection automatique des administrateurs vers l'espace admin.

### Panier
- Panier persistant en base, lié à l'utilisateur (relation 1–1).
- Ajout, ajout groupé, mise à jour de quantité, suppression.
- Vérification du stock en temps réel.
- Calcul du sous-total et du total dans le ViewModel.
- Redirection vers la page d'origine après ajout (`returnUrl` local uniquement).
- Badge de quantité dans l'en-tête (`CartBadgeViewComponent`).

### Favoris
- Liste de souhaits **persistée en base**, liée à l'utilisateur (relation 1–N).
- Cœur d'ajout/retrait sur les cartes du catalogue et la fiche produit.
- Page « Mes favoris » (`/Favorites`) réutilisant la carte produit du catalogue.
- Contrainte d'unicité `(UserId, ProductId)` : un produit ne peut être mis en favori qu'une fois par utilisateur.
- Accès réservé aux utilisateurs connectés (`[Authorize]`) ; les visiteurs sont redirigés vers la connexion avec `returnUrl`.

### Commandes
- Validation du panier et création de la commande dans une **transaction sérialisable**.
- Contrôle de stock avant validation.
- Décrémentation du stock et incrémentation du compteur de ventes.
- Vidage automatique du panier après commande.
- Numéro de commande lisible : `TZ-AAAAMMJJ-00001`.
- Historique paginé, détail et page de confirmation.
- Statuts de commande et de paiement affichés avec badges colorés.

### Back-office administrateur (`Areas/Admin`)
- **Tableau de bord** : CA total et mensuel, panier moyen, commandes, clients, stock faible, meilleures ventes, répartition par statut/paiement, ventes par catégorie, commandes récentes, top clients.
- **Produits** : CRUD complet avec upload d'image (validation extension + type + taille).
- **Catégories** : CRUD complet avec image.
- **Commandes** : liste filtrable, détail et mise à jour du statut de commande et de paiement.
- **Clients** : liste recherchable et fiche client avec historique d'achat.
- **Médias de l'accueil** : vidéo du hero, poster, image promo, produit du hero, produit « deal » et ses métadonnées.
- **Abonnés newsletter** : liste, recherche et suppression.
- **Visiteurs** : statistiques (visites, visiteurs uniques, visites du jour, consentements) et journal des visites.

### Newsletter, cookies et visiteurs
- Inscription à la newsletter (endpoint serveur réel, déduplication par e-mail).
- Bandeau de consentement cookies avec catégories (nécessaires, analytiques, marketing, préférences) et enregistrement en base.
- Middleware de suivi des visites (page, référent, appareil, navigateur, plateforme, pays) sur les requêtes HTML `GET` uniquement.

---

## TechZoneMagic (assistant IA)

TechZoneMagic transforme un besoin en langage naturel (« un portable pour les études, budget 2 500 DT ») en une sélection de produits pertinents.

**Principe de sécurité clé : le modèle IA ne choisit jamais librement.** La sélection est encadrée côté serveur :

1. **`NeedInterpreter`** : normalise le texte, détecte la catégorie (synonymes FR) et extrait le budget (regex devises / mots-clés).
2. **`ProductSelector`** : filtre le catalogue (catégorie, stock, budget + dépassement autorisé) et **score** chaque produit (catégorie, mots-clés, stock, prix, ventes).
3. **`RecommendationAssembler`** : interroge Cloudflare Workers AI avec un prompt système strict (JSON imposé) et des **candidats uniquement**. La réponse est validée : IDs connus, pas de doublon, pas de rupture de stock, pas de produit inventé.
4. **`TechZoneMagicService`** : recalcule **toujours le total côté serveur**, applique la limite de dépassement, et bascule sur une **sélection de secours déterministe** si l'IA échoue, est désactivée ou renvoie une réponse invalide.
5. **Ajustements** : l'utilisateur peut demander « moins cher », « plus performant », « remplacer un produit », « changer de catégorie », « nouveau budget » ou « moins de produits ». Le contexte est conservé en session (`MagicSessionContextStore`).

> L'IA ne sert qu'à **rédiger les justifications et la sélection** parmi des candidats déjà filtrés. Sans IA (désactivée ou en panne), l'application reste pleinement fonctionnelle grâce au fallback.

Configuration détaillée : voir [`docs/CLOUDFLARE.md`](docs/CLOUDFLARE.md).

---

## Stack technique

| Domaine | Technologie | Version / détail |
|---|---|---|
| Runtime | .NET | `net10.0` (SDK `10.0.401`) |
| Framework web | ASP.NET Core MVC — patron **Modèle-Vue-Contrôleur (MVC)** | Controllers + Razor Views + Areas |
| ORM (framework) | **Entity Framework Core** | `10.0.15` |
| Base de données | SQL Server / LocalDB | `TechZoneDb` |
| Authentification | ASP.NET Core Identity | Rôles + `ApplicationUser` personnalisé |
| IA | Cloudflare Workers AI | Via `HttpClient` typé, désactivé par défaut |
| Configuration d'env | DotNetEnv | `.env` + variables d'environnement |
| Validation | DataAnnotations + jQuery Validation Unobtrusive | Côté serveur et client |
| Front-end | HTML5, CSS3, JavaScript vanilla | Pas de bundler, pas de framework CSS |
| Icônes | SVG inline + logo PNG | Aucune bibliothèque d'icônes |
| Persistance navigateur | `localStorage` | Comparateur, préférence d'affichage |
| Favoris | SQL Server (EF Core) | Liste de souhaits persistée par utilisateur |
| Tests | xUnit + `Microsoft.NET.Test.Sdk` | 64 tests, projet `TechZone.Tests` |

### Packages NuGet

**Application (`TechZone.csproj`)**

```xml
<PackageReference Include="DotNetEnv" Version="3.2.0" />
<PackageReference Include="Microsoft.AspNetCore.Identity.EntityFrameworkCore" Version="10.0.15" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.15" />
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.15" />
<PackageReference Include="System.Security.Cryptography.Pkcs" Version="10.0.15" />
```

**Tests (`TechZone.Tests.csproj`)**

```xml
<PackageReference Include="coverlet.collector" Version="6.0.4" />
<PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
<PackageReference Include="xunit" Version="2.9.3" />
<PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
```

---

## Architecture

L'application suit une **Clean Architecture** en couches, avec une séparation claire entre le domaine métier, la logique applicative, l'infrastructure et la présentation, plus une **Area Admin** isolée.

Le patron de conception retenu est le **Modèle-Vue-Contrôleur (MVC)** d'ASP.NET Core :

- le **Domaine** (`Domain/`) regroupe les entités et les règles métier ;
- l'**Application** (`Application/`) contient les contrats de services, les services métier, les options et les DTO ;
- la **Vue** (`Views/` + `ViewModels/`) affiche les données ;
- le **Contrôleur** (`Controllers/` + `Areas/Admin/Controllers/`) orchestre les requêtes HTTP ;
- l'**Infrastructure** (`Infrastructure/`) fournit EF Core, les migrations, le seed, l'IA et Identity.

L'accès aux données repose sur le framework ORM **Entity Framework Core**, via `ApplicationDbContext` : il mappe les entités vers SQL Server et gère les migrations.

```text
┌──────────────────────────────────────────────────────────────┐
│                          Navigateur                          │
└───────────────────────────────┬──────────────────────────────┘
                                │ HTTP
┌───────────────────────────────▼──────────────────────────────┐
│  Présentation                                                 │
│  Razor Views • ViewModels • ViewComponents • Areas/Admin      │
│  wwwroot (CSS/JS/images) • Middleware de suivi des visites    │
└───────────────────────────────┬──────────────────────────────┘
                                │
┌───────────────────────────────▼──────────────────────────────┐
│  Contrôleurs                                                  │
│  Home • Product • Account • Cart • Order • TechZoneMagic      │
│  Newsletter • Consent • Areas/Admin/*                         │
└───────────────────────────────┬──────────────────────────────┘
                                │ Interfaces
┌───────────────────────────────▼──────────────────────────────┐
│  Application                                                  │
│  Abstractions • Services • Dtos • Options                     │
│  Product • Cart • Order • Account • Admin • HomeMedia         │
│  Favorites • Newsletter • Visitor • TechZoneMagic             │
└───────────────────────────────┬──────────────────────────────┘
                                │ EF Core
┌───────────────────────────────▼──────────────────────────────┐
│  Infrastructure                                               │
│  Persistence (DbContext, Migrations, Seed) • Ai • Identity    │
└───────────────────────────────┬──────────────────────────────┘
                                │
┌───────────────────────────────▼──────────────────────────────┐
│  SQL Server / LocalDB — base TechZoneDb                       │
└──────────────────────────────────────────────────────────────┘
```

### Rôle des couches

| Couche | Dossier | Responsabilité |
|---|---|---|
| Domaine | `Domain/` | Entités EF Core, énumérations, résultats métier, pagination, contrats IA |
| Application — contrats | `Application/Abstractions/` | Interfaces des services injectés |
| Application — services | `Application/Services/` | Règles métier, requêtes EF Core, transactions, orchestration IA |
| Application — DTO | `Application/Dtos/` | DTO et ViewModels du back-office |
| Application — options | `Application/Options/` | Options fortement typées (TechZoneMagic) |
| Infrastructure — données | `Infrastructure/Persistence/` | `DbContext`, configuration Fluent API, migrations, seed |
| Infrastructure — IA | `Infrastructure/Ai/` | Client Cloudflare, options et validation |
| Infrastructure — Identity | `Infrastructure/Identity/` | Traduction des erreurs Identity |
| Infrastructure — vues | `Infrastructure/` | `FeatureViewLocationExpander` — résolution des vues par feature |
| Middleware | `Middleware/` | Suivi des visites (`VisitorTrackingMiddleware`) |
| Présentation | `Controllers/` + `Areas/Admin/Controllers/` | Orchestration HTTP, validation, redirections, messages flash |
| ViewModels | `ViewModels/` | Modèles d'affichage, mapping depuis les entités, libellés |
| Vues | `Views/` + `Areas/Admin/Views/` | Razor, partials, layouts, composants |
| Composants | `ViewComponents/` | Panier, avatar utilisateur, navigation par catégories |
| Assets | `wwwroot/` | CSS, JavaScript, images, uploads, bibliothèques clientes |

### Flux d'une requête

1. Le navigateur appelle une route MVC.
2. Le contrôleur valide les entrées et récupère l'utilisateur courant via `ClaimTypes.NameIdentifier`.
3. Le contrôleur appelle un service métier via son interface.
4. Le service interroge `ApplicationDbContext` avec EF Core (`AsNoTracking` en lecture).
5. Les entités sont projetées en ViewModels.
6. La vue Razor est rendue avec le layout approprié (`_Layout` ou `_AdminLayout`).
7. Les messages de succès/erreur transitent par `TempData`.

### Flux d'une commande

```mermaid
sequenceDiagram
    actor Client
    participant Cart as CartController
    participant Order as OrderController
    participant Service as OrderService
    participant Db as ApplicationDbContext
    participant SQL as SQL Server

    Client->>Cart: POST /Cart/Add
    Cart->>Service: AddAsync(userId, productId, 1)
    Service->>Db: Vérifie produit et stock
    Service->>Db: Ajoute / met à jour CartItem

    Client->>Order: GET /Order/Checkout
    Order->>Service: GetCartAsync(userId)
    Order-->>Client: CheckoutViewModel

    Client->>Order: POST /Order/Checkout
    Order->>Service: PlaceOrderAsync(userId, request)
    Service->>SQL: BEGIN TRANSACTION (Serializable)
    Service->>Db: Valide panier + stocks
    Service->>Db: Crée Order + OrderItem (snapshot)
    Service->>Db: Stock -= qté, SalesCount += qté
    Service->>Db: Supprime panier
    Service->>SQL: COMMIT
    Service-->>Order: OrderPlacementResult.Success
    Order-->>Client: 302 → /Order/Confirmation/{id}
```

### Flux TechZoneMagic

```mermaid
flowchart TD
    A[Besoin + budget] --> B[NeedInterpreter<br/>normalisation, catégorie, budget]
    B --> C[ProductSelector<br/>filtre + score des candidats]
    C --> D{Cloudflare AI activée ?}
    D -- oui --> E[RecommendationAssembler<br/>prompt JSON strict sur candidats]
    E --> F{Réponse valide ?}
    F -- oui --> G[BuildAiResult<br/>total recalculé serveur]
    F -- non --> H[BuildFallback<br/>sélection déterministe]
    D -- non --> H
    G --> I[RecommendationResult]
    H --> I
```

### Conventions d'architecture

- **Contrôleurs fins** : pas de requête EF Core directe dans les contrôleurs (hors upload de fichiers).
- **Interfaces systématiques** pour les services, injectées via DI dans `Program.cs`.
- **ViewModels dédiés** : les entités ne sont jamais exposées directement à la vue.
- **AsNoTracking** sur toutes les lectures.
- **Clés étrangères explicites** et comportements de suppression définis dans `OnModelCreating`.
- **Options validées au démarrage** (`CloudflareAiOptions` via `ValidateOnStart`).
- **Fallback systématique** de l'IA vers le catalogue déterministe.

---

## Structure du dépôt

```text
TechZone-AspDotNes/
│
├── Areas/
│   └── Admin/                          # Back-office protégé (rôle Admin)
│       ├── Controllers/
│       │   ├── Categories/CategoriesController.cs
│       │   ├── Customers/CustomersController.cs
│       │   ├── Dashboard/DashboardController.cs
│       │   ├── HomeMedia/HomeMediaController.cs
│       │   ├── Orders/OrdersController.cs
│       │   ├── Products/ProductsController.cs
│       │   ├── Subscribers/SubscribersController.cs
│       │   └── Visitors/VisitorsController.cs
│       └── Views/
│           ├── _ViewImports.cshtml
│           ├── _ViewStart.cshtml
│           ├── Categories/             # _Form, Create, Edit, Index
│           ├── Customers/              # Details, Index
│           ├── Dashboard/Index.cshtml
│           ├── HomeMedia/Index.cshtml
│           ├── Orders/                 # Details, Index
│           ├── Products/               # _Form, Create, Edit, Index
│           ├── Shared/_AdminLayout.cshtml
│           ├── Subscribers/Index.cshtml
│           └── Visitors/Index.cshtml
│
├── Controllers/                        # Points d'entrée HTTP, organisés par feature
│   ├── HomeController.cs               # Accueil, confidentialité, cookies, erreur
│   ├── Account/AccountController.cs    # Inscription, connexion, profil, access denied
│   ├── Cart/CartController.cs          # Panier, ajout groupé
│   ├── Consent/ConsentController.cs    # Enregistrement du consentement cookies
│   ├── Favorites/FavoritesController.cs # Liste de souhaits + ajout/retrait
│   ├── Newsletter/NewsletterController.cs
│   ├── Orders/OrderController.cs       # Checkout, historique, détail, confirmation
│   ├── Products/ProductController.cs   # Catalogue et fiche produit
│   └── TechZoneMagic/TechZoneMagicController.cs  # Assistant IA + ajustements
│
├── Application/                        # Couche applicative
│   ├── Abstractions/                   # 15 contrats de services (par feature)
│   │   ├── Accounts/IAccountService.cs
│   │   ├── Admin/IAdminService.cs
│   │   ├── Cart/ICartService.cs
│   │   ├── Favorites/IFavoriteService.cs
│   │   ├── Home/IHomeMediaService.cs
│   │   ├── Newsletter/INewsletterService.cs
│   │   ├── Orders/IOrderService.cs
│   │   ├── Products/IProductService.cs
│   │   ├── TechZoneMagic/
│   │   │   ├── ICloudflareAiClient.cs
│   │   │   ├── IMagicSessionContextStore.cs
│   │   │   ├── INeedInterpreter.cs
│   │   │   ├── IProductSelector.cs
│   │   │   ├── IRecommendationAssembler.cs
│   │   │   └── ITechZoneMagicService.cs
│   │   └── Visitors/IVisitorService.cs
│   ├── Dtos/Admin/                     # AdminOperationResult + Dashboard, Produits, Catégories,
│   │                                   # Commandes, Clients, Médias, Abonnés, Visiteurs
│   ├── Options/TechZoneMagicOptions.cs
│   └── Services/                       # Implémentations métier (par feature)
│       ├── Accounts/AccountService.cs
│       ├── Admin/AdminService.cs
│       ├── Cart/CartService.cs
│       ├── Favorites/FavoriteService.cs
│       ├── Home/HomeMediaService.cs
│       ├── Newsletter/NewsletterService.cs
│       ├── Orders/OrderService.cs
│       ├── Products/ProductService.cs
│       ├── TechZoneMagic/              # MagicSessionContextStore, NeedInterpreter, ProductSelector,
│       │                               # RecommendationAssembler, TechZoneMagicService, TextNormalizer
│       └── Visitors/VisitorService.cs
│
├── Domain/                             # Entités et objets métier (par feature)
│   ├── Accounts/ApplicationUser.cs
│   ├── Cart/                           # Cart, CartItem, *Status, CartBatchAddResult
│   ├── Categories/Category.cs
│   ├── Consent/CookieConsentRecord.cs
│   ├── Favorites/                      # Favorite, FavoriteOperationStatus
│   ├── Home/HomeMedia.cs
│   ├── Newsletter/NewsletterSubscriber.cs
│   ├── Orders/                         # Order, OrderItem, statuts, PlaceOrderRequest, ...
│   ├── Products/Product.cs
│   ├── Recommendations/                # AiContracts.cs, MagicModels.cs
│   ├── Shared/                         # AdminDefaults, ErrorViewModel, PagedResult
│   └── Visitors/SiteVisit.cs
│
├── Infrastructure/                     # Adaptateurs techniques
│   ├── Ai/                             # CloudflareAiClient, CloudflareAiOptions + validator
│   ├── FeatureViewLocationExpander.cs  # Résolution des vues par feature
│   ├── Identity/FrenchIdentityErrorDescriber.cs
│   └── Persistence/
│       ├── ApplicationDbContext.cs     # DbContext + Fluent API + contraintes
│       ├── Migrations/                 # 9 migrations + snapshot
│       └── Seeders/
│           ├── DbSeeder.cs             # Admin, catégories, catalogue legacy, commandes démo
│           └── ProductCatalogSeeder.cs # Catalogue réel (catégories + produits)
│
├── Middleware/
│   └── VisitorTrackingMiddleware.cs    # Suivi des visites HTML GET
│
├── TechZone.Tests/                     # Projet de tests xUnit
│   ├── Controllers/CartControllerTests.cs
│   ├── Services/                       # CloudflareAiClient, MagicSessionContextStore, NeedInterpreter,
│   │                                   # ProductSelector, RecommendationAssembler, TechZoneMagicService
│   ├── Support/                        # Fakes, stubs, handlers, logger
│   ├── ViewModels/CartViewModelTests.cs
│   └── TechZone.Tests.csproj
│
├── ViewComponents/
│   ├── CartBadgeViewComponent.cs
│   ├── CategoryNavViewComponent.cs
│   └── UserAvatarViewComponent.cs
│
├── ViewModels/                         # Modèles d'affichage (par feature)
│   ├── Accounts/                       # Login, Register, Profile
│   ├── Cart/                           # CartViewModel, CartItemViewModel
│   ├── Categories/CategoryFilterViewModel.cs
│   ├── Favorites/FavoritesViewModel.cs
│   ├── Home/HomeViewModel.cs
│   ├── Orders/                         # Checkout, historique, détail, confirmation, résumés
│   ├── Products/                       # Catalog, ProductCard, ProductDetails
│   └── TechZoneMagic/TechZoneMagicViewModel.cs
│
├── Views/
│   ├── _ViewImports.cshtml
│   ├── _ViewStart.cshtml
│   ├── Account/                        # AccessDenied, Login, Profile, Register
│   ├── Cart/Index.cshtml
│   ├── Favorites/Index.cshtml
│   ├── Home/                           # Cookies, Index, Privacy
│   ├── Orders/                         # Checkout, Confirmation, Details, History
│   ├── Products/                       # Index, Details, _ProductCard
│   ├── TechZoneMagic/Index.cshtml
│   └── Shared/
│       ├── _Layout.cshtml
│       ├── _Layout.cshtml.css
│       ├── _CookieConsent.cshtml
│       ├── _ProductArtwork.cshtml
│       ├── _ValidationScriptsPartial.cshtml
│       ├── Error.cshtml
│       └── Components/                 # CartBadge, CategoryNav, UserAvatar
│
├── wwwroot/
│   ├── css/                            # site.css, admin.css, techzone-magic.css
│   ├── js/                             # site.js, techzone-magic.js
│   ├── images/                         # categories, hero, logo, products, placeholder
│   ├── uploads/                        # avatars, categories, products, home (gitignoré)
│   ├── lib/                            # jQuery, validation, unobtrusive
│   └── favicon.ico
│
├── docs/
│   └── CLOUDFLARE.md                   # Guide de configuration Workers AI
│
├── Properties/launchSettings.json      # Profils http / https
├── .env                                # Secrets locaux (gitignoré)
├── .env.example                        # Modèle de variables d'environnement
├── .gitignore
├── appsettings.json                    # Chaîne de connexion + options
├── appsettings.Development.json
├── GlobalUsings.cs                     # Usings globaux
├── Program.cs                          # DI, Identity, pipeline, seed
├── TechZone.csproj                     # net10.0 + packages
├── TechZone-AspDotNes.sln              # Solution (app + tests)
├── README.md                           # Ce fichier
├── AUDIT.md                            # Audit technique détaillé + hiérarchie
└── Projet ASP.NET CORE FIGL2.pdf       # Cahier du projet
```

---

## Modèle de données

### Diagramme entité-relation

```mermaid
erDiagram
    ApplicationUser ||--o| Cart : "possède"
    ApplicationUser ||--o{ Order : "passe"
    ApplicationUser ||--o{ Favorite : "met en favori"
    Cart ||--o{ CartItem : "contient"
    Product ||--o{ CartItem : "est ajouté"
    Product ||--o{ Favorite : "est favori"
    Category ||--o{ Product : "regroupe"
    Order ||--o{ OrderItem : "contient"
    Product ||--o{ OrderItem : "est référencé"

    ApplicationUser {
        string Id PK
        string FirstName
        string LastName
        string Email
        string PhoneNumber
        string ProfilePictureUrl
    }
    Category {
        int Id PK
        string Name UK
        string Description
        string ImageUrl
    }
    Product {
        int Id PK
        string Name
        string Description
        decimal Price
        int Stock
        string ImageUrl
        int SalesCount
        datetime CreatedAt
        int CategoryId FK
    }
    Cart {
        int Id PK
        string UserId FK,UK
    }
    CartItem {
        int Id PK
        int CartId FK
        int ProductId FK
        int Quantity
    }
    Favorite {
        int Id PK
        string UserId FK
        int ProductId FK
        datetime CreatedAt
    }
    Order {
        int Id PK
        string OrderNumber UK
        string UserId FK
        datetime OrderDate
        decimal TotalAmount
        OrderStatus Status
        PaymentMethod PaymentMethod
        PaymentStatus PaymentStatus
        string ShippingFullName
        string ShippingPhone
        string ShippingAddress
        string ShippingCity
        string ShippingPostalCode
        string ShippingCountry
    }
    OrderItem {
        int Id PK
        int OrderId FK
        int ProductId FK
        string ProductName
        decimal UnitPrice
        int Quantity
    }
    HomeMedia {
        int Id PK
        string HeroVideoUrl
        string HeroPosterUrl
        string PromoImageUrl
        int HeroProductId
        int DealProductId
        string DealTitle
        string DealText
        int DealDiscountPercent
        datetime DealEndsAt
        datetime UpdatedAt
    }
    NewsletterSubscriber {
        int Id PK
        string Email UK
        string Source
        string IpAddress
        string UserAgent
        bool IsActive
        datetime CreatedAt
    }
    SiteVisit {
        long Id PK
        string VisitorId
        string IpAddress
        string Path
        string DeviceType
        string Browser
        string Platform
        string Country
        string UserId
        datetime VisitedAt
    }
    CookieConsentRecord {
        int Id PK
        string VisitorId UK
        bool Necessary
        bool Analytics
        bool Marketing
        bool Preferences
        string Version
    }
```

### Entités

| Entité | Rôle | Points clés |
|---|---|---|
| `ApplicationUser` | Utilisateur Identity étendu | `FirstName`, `LastName`, `ProfilePictureUrl`, `Cart` (1–1), `Orders` (1–N), `Favorites` (1–N) |
| `Category` | Univers produit | Nom unique, description, image |
| `Product` | Article du catalogue | Prix, stock, ventes, visuel, date de création |
| `Cart` | Panier d'un utilisateur | Relation 1–1 avec `ApplicationUser` |
| `CartItem` | Ligne de panier | Unique par couple `(CartId, ProductId)`, quantité > 0 |
| `Favorite` | Produit favori d'un utilisateur | Unique par couple `(UserId, ProductId)`, date d'ajout |
| `Order` | Commande validée | Snapshot de l'adresse, total, statuts, numéro unique |
| `OrderItem` | Ligne de commande | **Snapshot** du nom et du prix unitaire |
| `HomeMedia` | Contenu média de l'accueil | Vidéo hero, poster, promo, produit vedette, deal |
| `NewsletterSubscriber` | Abonné newsletter | E-mail unique, source, IP, user-agent |
| `SiteVisit` | Visite enregistrée | ID visiteur, page, appareil, navigateur, pays |
| `CookieConsentRecord` | Consentement cookies | Une ligne par `VisitorId` (unique) |

### Énumérations

| Énumération | Valeurs | Libellés FR |
|---|---|---|
| `OrderStatus` | `Confirmed`, `Shipped`, `Delivered`, `Cancelled` | Confirmée, Expédiée, Livrée, Annulée |
| `PaymentMethod` | `CashOnDelivery` | Paiement à la livraison |
| `PaymentStatus` | `Pending`, `Paid`, `Failed` | En attente, Payé, Échoué |
| `AddToCartStatus` | `Added`, `ProductNotFound`, `OutOfStock`, `InsufficientStock` | Résultat d'ajout au panier |
| `CartOperationStatus` | `Success`, `ItemNotFound`, `InvalidQuantity`, `InsufficientStock` | Résultat d'opération panier |
| `FavoriteOperationStatus` | `Added`, `Removed`, `ProductNotFound` | Résultat d'ajout/retrait d'un favori |
| `RecommendationMode` | `None`, `Ai`, `Fallback` | Origine de la recommandation |
| `MagicAdjustmentKind` | `Cheaper`, `MorePowerful`, `ReplaceProduct`, `ChangeCategory`, `NewBudget`, `FewerProducts` | Types d'ajustement |

Les énumérations de commande sont **stockées en chaînes** en base (`HasConversion<string>()`).

### Contraintes et invariants

- `Category.Name` : index unique.
- `Cart.UserId` : index unique (un panier par utilisateur).
- `CartItem (CartId, ProductId)` : index unique.
- `Favorite (UserId, ProductId)` : index unique (un favori par produit et par utilisateur).
- `Order.OrderNumber` : index unique.
- `NewsletterSubscriber.Email` : index unique.
- `CookieConsentRecord.VisitorId` : index unique.
- `SiteVisit` : index sur `VisitorId` et `VisitedAt`.
- Contraintes `CHECK` : `Price >= 0`, `Stock >= 0`, `SalesCount >= 0`, `CartItem.Quantity > 0`, `Order.TotalAmount >= 0`, `OrderItem.UnitPrice >= 0`, `OrderItem.Quantity > 0`.
- Montants décimaux : `decimal(18,2)`.
- Suppressions :
  - `Category → Product` : `Restrict`.
  - `Cart → CartItem` : `Cascade`.
  - `CartItem → Product` : `Restrict`.
  - `Favorite → User` : `Cascade`.
  - `Favorite → Product` : `Restrict`.
  - `Order → OrderItem` : `Cascade`.
  - `Order → User` : `Restrict`.
  - `OrderItem → Product` : `Restrict`.

### Numérotation des commandes

```text
TZ-20261207-00001
│  │        │
│  │        └── Identifiant de commande sur 5 chiffres
│  └─────────── Date UTC de la commande (yyyyMMdd)
└────────────── Préfixe TechZone
```

Un numéro temporaire basé sur un GUID est généré pour satisfaire la contrainte `NOT NULL`, puis remplacé par le numéro définitif après insertion et obtention de l'`Id`.

---

## Pages et routes

### Boutique et compte

| Méthode | Route | Contrôleur | Accès | Description |
|---|---|---|---|---|
| GET | `/` | `Home` | Public | Page d'accueil |
| GET | `/Home/Privacy` | `Home` | Public | Confidentialité |
| GET | `/Home/Cookies` | `Home` | Public | Politique cookies |
| GET | `/Home/Error` | `Home` | Public | Page d'erreur |
| GET | `/Product` | `Product` | Public | Catalogue (`q`, `categoryId`, `minPrice`, `maxPrice`, `inStock`, `sort`, `page`) |
| GET | `/Product/Details/{id}` | `Product` | Public | Fiche produit |
| GET/POST | `/Account/Register` | `Account` | Public | Inscription + connexion auto |
| GET/POST | `/Account/Login` | `Account` | Public | Connexion |
| POST | `/Account/Logout` | `Account` | Authentifié | Déconnexion |
| GET | `/Account/AccessDenied` | `Account` | Public | Accès refusé |
| GET/POST | `/Account/Profile` | `Account` | Authentifié | Profil + photo + commandes récentes |
| GET | `/Cart` | `Cart` | Authentifié | Panier |
| POST | `/Cart/Add` | `Cart` | Authentifié | Ajout d'un produit |
| POST | `/Cart/AddSelection` | `Cart` | Authentifié | Ajout groupé (max. 5) |
| POST | `/Cart/UpdateQuantity` | `Cart` | Authentifié | Modification de quantité |
| POST | `/Cart/Remove` | `Cart` | Authentifié | Suppression d'une ligne |
| GET | `/Favorites` | `Favorites` | Authentifié | Mes favoris |
| POST | `/Favorites/Toggle` | `Favorites` | Authentifié | Ajout/retrait d'un favori |
| GET/POST | `/Order/Checkout` | `Order` | Authentifié | Formulaire et validation de commande |
| GET | `/Order/Confirmation/{id}` | `Order` | Authentifié | Confirmation |
| GET | `/Order/History?page=n` | `Order` | Authentifié | Historique paginé |
| GET | `/Order/Details/{id}` | `Order` | Authentifié | Détail d'une commande |
| GET/POST | `/TechZoneMagic` | `TechZoneMagic` | Public | Assistant IA (recherche) |
| POST | `/TechZoneMagic/Adjust` | `TechZoneMagic` | Public | Ajustement d'une sélection |
| POST | `/Newsletter/Subscribe` | `Newsletter` | Public | Inscription newsletter |
| POST | `/Consent/Save` | `Consent` | Public | Enregistrement du consentement cookies |

### Espace administrateur (`/Admin/...`, rôle `Admin` requis)

| Méthode | Route | Description |
|---|---|---|
| GET | `/Admin/Dashboard` | Tableau de bord analytique |
| GET | `/Admin/Products` | Liste des produits |
| GET/POST | `/Admin/Products/Create` | Création |
| GET/POST | `/Admin/Products/Edit/{id}` | Modification |
| POST | `/Admin/Products/Delete/{id}` | Suppression |
| GET | `/Admin/Categories` | Liste des catégories |
| GET/POST | `/Admin/Categories/Create` | Création |
| GET/POST | `/Admin/Categories/Edit/{id}` | Modification |
| POST | `/Admin/Categories/Delete/{id}` | Suppression |
| GET | `/Admin/Orders` | Liste des commandes |
| GET | `/Admin/Orders/Details/{id}` | Détail |
| POST | `/Admin/Orders/Update/{id}` | Mise à jour statut commande/paiement |
| GET | `/Admin/Customers` | Liste des clients |
| GET | `/Admin/Customers/Details/{id}` | Fiche client |
| GET/POST | `/Admin/HomeMedia` | Médias de l'accueil |
| GET | `/Admin/Subscribers` | Abonnés newsletter |
| POST | `/Admin/Subscribers/Delete/{id}` | Suppression d'un abonné |
| GET | `/Admin/Visitors` | Visiteurs et statistiques |

Tous les `POST` sont protégés par `[ValidateAntiForgeryToken]`.

---

## Sécurité et règles métier

### Authentification et autorisation
- ASP.NET Core Identity avec `ApplicationUser` et rôles (`Admin`).
- `[Authorize]` sur `AccountController`, `CartController`, `FavoritesController`, `OrderController`.
- `[Authorize(Roles = "Admin")]` sur toute l'Area Admin.
- `[AllowAnonymous]` sur `Register`, `Login`, `AccessDenied`.
- Contrôle systématique de l'utilisateur courant via `ClaimTypes.NameIdentifier`.
- Toutes les requêtes panier/commande/favoris sont filtrées par `UserId`.

### Protection des entrées
- Validation serveur via DataAnnotations, validation client via jQuery Validation Unobtrusive.
- Anti-forgery sur tous les formulaires `POST`.
- `Url.IsLocalUrl(returnUrl)` pour empêcher les redirections ouvertes.
- Liste blanche des tris autorisés (`featured`, `price-asc`, `price-desc`, `name-asc`, `newest`).
- Bornage des pages et tailles de page (`Math.Clamp`, `Math.Max`).
- Normalisation des prix et budgets (`,` → `.`, espaces insécables supprimés).
- Troncature et nettoyage des textes envoyés à l'IA (`TextNormalizer`).
- Validation des uploads : extension autorisée + préfixe `Content-Type` + taille maximale.

### Intégrité métier
- Transaction `Serializable` lors de la validation d'une commande.
- Vérification du stock avant création de la commande.
- Snapshot du nom et du prix dans `OrderItem`.
- Décrémentation du stock + incrémentation des ventes dans la même transaction.
- Suppression du panier après commande réussie.
- Contraintes `CHECK` en base pour montants, stocks et quantités.

### IA et prompt
- Le modèle ne reçoit que des **candidats filtrés**.
- Le prompt système impose un JSON strict et traite le besoin/descriptions comme **données non fiables** (anti-injection).
- La réponse IA est **revalidée** côté serveur (IDs, doublons, stock) et le total est **recalculé**.
- Le token Cloudflare n'est jamais exposé au navigateur ni journalisé.

### Transport et configuration
- `UseHttpsRedirection()` activé, HSTS hors développement.
- Secrets via `.env` / variables d'environnement / `user-secrets` (le `.env` est gitignoré).
- Validation des options Cloudflare au démarrage (`ValidateOnStart`).

> Voir la section « Risques » de [`AUDIT.md`](AUDIT.md) pour les points à durcir avant une mise en production (identifiants admin codés en dur, seed de démo, uploads SVG, rate limiting, en-têtes de sécurité, etc.).

---

## Démarrage rapide

### Prérequis

- **.NET 10 SDK** (`10.0.401` utilisé pour le développement).
- **SQL Server LocalDB** (installé avec Visual Studio ou les outils SQL Server).
- **EF Core CLI** pour appliquer les migrations :
  ```powershell
  dotnet tool install --global dotnet-ef
  ```
- Windows recommandé pour LocalDB ; sur macOS/Linux, adapter la chaîne de connexion.

### Installation

```powershell
git clone https://github.com/Omar-khecharem/TechZone-AspDotNes.git
cd TechZone-AspDotNes

# (optionnel) configurer l'IA Cloudflare
Copy-Item .env.example .env
# puis renseigner CLOUDFLARE_ACCOUNT_ID, CLOUDFLARE_API_TOKEN, CLOUDFLARE_AI_MODEL

dotnet restore
dotnet ef database update
dotnet run
```

### URLs de développement

| Profil | URL |
|---|---|
| HTTP | `http://localhost:5075` |
| HTTPS | `https://localhost:7111` |

Les profils sont définis dans `Properties/launchSettings.json`.

### Premier lancement

1. La base `TechZoneDb` est créée/mise à jour via `dotnet ef database update`.
2. Au démarrage, `DbSeeder.SeedAsync` vérifie et complète les données :
   - crée le rôle `Admin` et le compte administrateur ;
   - insère le catalogue de démonstration s'il est vide ;
   - ajoute des clients et commandes de démonstration si aucune commande n'existe.
3. Connectez-vous avec le compte admin (voir [Données de démonstration](#-données-de-démonstration)) ou créez un compte via `/Account/Register`.

> **Important :** l'application applique le seed mais **n'exécute pas automatiquement les migrations**. Lancez `dotnet ef database update` avant le premier démarrage.

### Dépannage

| Problème | Cause probable | Solution |
|---|---|---|
| `Cannot open database "TechZoneDb"` | Migrations non appliquées | `dotnet ef database update` |
| LocalDB introuvable | LocalDB non installé | Installer SQL Server Express LocalDB |
| Erreur de certificat HTTPS | Certificat de développement absent | `dotnet dev-certs https --trust` |
| Erreur de configuration Cloudflare au démarrage | Options incomplètes avec `Enabled=true` | Renseigner `.env` ou désactiver l'IA |
| Build bloqué « fichier verrouillé » | L'application tourne déjà | Arrêter l'instance (`TechZone.exe`) |
| Images manquantes | Fichier absent | Le fallback `placeholder-tech.svg` s'applique |

---

## Configuration

### `appsettings.json` (extrait)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=TechZoneDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  },
  "CloudflareAi": {
    "Enabled": false,
    "BaseUrl": "https://api.cloudflare.com/client/v4",
    "TimeoutSeconds": 10
  },
  "TechZoneMagic": {
    "MaxCandidates": 30,
    "MaxRecommendations": 3,
    "MaxBudgetOverrunPercent": 15,
    "MaxNeedLength": 500,
    "MaxDescriptionLength": 300,
    "MaxJustificationLength": 400,
    "Temperature": 0.2,
    "MaxTokens": 700
  }
}
```

### Variables d'environnement / `.env`

```env
CLOUDFLARE_AI_ENABLED=true
CLOUDFLARE_ACCOUNT_ID=your_cloudflare_account_id
CLOUDFLARE_API_TOKEN=your_cloudflare_api_token
CLOUDFLARE_AI_MODEL=your_cloudflare_ai_model_id
CLOUDFLARE_AI_BASE_URL=https://api.cloudflare.com/client/v4
```

Le fichier `.env` est chargé au démarrage (sans écraser les variables déjà définies), puis mappé vers la configuration `CloudflareAi:*`. Il est **gitignoré** ; seul `.env.example` est versionné. Voir [`docs/CLOUDFLARE.md`](docs/CLOUDFLARE.md) pour la procédure complète.

### Options TechZoneMagic

| Option | Défaut | Effet |
|---|---|---|
| `MaxCandidates` | 30 | Nombre max de produits envoyés à l'IA |
| `MaxRecommendations` | 3 | Nombre max de produits recommandés |
| `MaxBudgetOverrunPercent` | 15 | Dépassement de budget autorisé (%) |
| `MaxNeedLength` | 500 | Longueur max du besoin |
| `MaxDescriptionLength` | 300 | Troncature des descriptions |
| `MaxJustificationLength` | 400 | Troncature des justifications |
| `Temperature` | 0.2 | Créativité du modèle |
| `MaxTokens` | 700 | Limite de génération |

---

## Base de données et migrations

### Migrations présentes

| Migration | Objet |
|---|---|
| `20261118100055_InitialCreate` | Schéma initial |
| `20261118101101_AddFirstAndLastNameToUser` | `FirstName` / `LastName` |
| `20261118104353_AddOrderPaymentFields` | Champs de paiement |
| `20261121000707_AddProfilePictureToUser` | Photo de profil |
| `20261124220356_AddCategoryImage` | Image de catégorie |
| `20261125181704_AddHomeMedia` | Médias de l'accueil |
| `20261204161612_AddHomeSpotlightConfig` | Produit hero / deal de l'accueil |
| `20261205160038_AddAudienceTracking` | Visites + consentement cookies |
| `20261211094448_AddFavorites` | Table `Favorites` + index unique `(UserId, ProductId)` |

Le snapshot courant est `Infrastructure/Persistence/Migrations/ApplicationDbContextModelSnapshot.cs`.

### Commandes utiles

```powershell
# Appliquer les migrations
dotnet ef database update

# Créer une nouvelle migration
dotnet ef migrations add NomDeLaMigration

# Supprimer la dernière migration non appliquée
dotnet ef migrations remove

# Lister les migrations
dotnet ef migrations list

# Supprimer la base (attention : destructif)
dotnet ef database drop
```

### Stratégie de seed

- **Idempotent** : chaque étape vérifie l'existence avant insertion.
- Le catalogue legacy (12 produits / 4 catégories) n'est inséré que si `Products` est vide.
- `ProductCatalogSeeder` ajoute ensuite 3 catégories et 50 produits réels, sans doublon (comparaison par nom).
- Les 5 clients et 32 commandes de démonstration ne sont créés que si `Orders` est vide.
- Le rôle et le compte admin sont créés s'ils n'existent pas.

---

## Données de démonstration

### Catégories (7)

| Catégorie |
|---|
| Ordinateurs portables |
| Smartphones |
| Accessoires |
| Écrans |
| Claviers & souris |
| Composants PC |
| Réseau & périphériques |

### Catalogue

Environ **62 produits** au total (12 de démonstration legacy + 50 produits réels : portables, smartphones, écrans, accessoires, claviers/souris, composants PC, réseau). Les visuels sont des fichiers JPG/WEBP/SVG dans `wwwroot/images/products/`.

### Comptes de démonstration

| Rôle | E-mail | Mot de passe |
|---|---|---|
| Admin | `admin@techzone.fr` | `Admin1234` |
| Client démo | `amine.bensalah@example.com` (et 4 autres) | `Client1234` |

> ⚠️ Ces identifiants sont **codés en dur** (`Domain/Shared/AdminDefaults.cs`) à des fins de démonstration. À déplacer en configuration / secrets avant tout déploiement réel.

---

## Front-end et interactions

`wwwroot/js/site.js` et `wwwroot/js/techzone-magic.js` sont découpés en modules autonomes (IIFE), sans framework.

### Modules principaux
- Fallback d'images vers `placeholder-tech.svg`.
- Barre d'annonce (rotation, pause au survol/focus).
- En-tête (ombre au scroll), menu mobile avec piège de focus et `Échap`.
- Dropdowns `<details>`, accordéon FAQ accessible.
- Filtres catalogue (double range de prix, auto-submit, tri).
- Vue grille/liste mémorisée, comparateur (`<dialog>`).
- Boutons afficher/masquer le mot de passe.
- Ajout groupé au panier en AJAX.
- Interactions TechZoneMagic (ajustements, résultats).

### Styles
- `site.css` : design system de la boutique.
- `admin.css` : design system du back-office.
- `techzone-magic.css` : styles de l'assistant IA.
- Polices **Inter** et **Sora** via Google Fonts ; logo maison.
- Aucun framework CSS, aucun bundler : les fichiers sont servis par ASP.NET Core (`MapStaticAssets`).

---

## Tests

Le projet `TechZone.Tests` (xUnit) contient **64 tests** couvrant :

- **`TechZoneMagicService`** : sélection IA, total serveur, refus des produits inventés, fallback, dépassement de budget, ajustements (moins cher, nouveau budget, remplacement, catégorie, réduction).
- **`NeedInterpreter`** : détection de catégorie et de budget.
- **`ProductSelector`** : filtres, scoring, dépassement autorisé.
- **`RecommendationAssembler`** : validation des réponses IA.
- **`CloudflareAiClient`** : URL, en-têtes, corps, gestion des erreurs/timeouts.
- **`MagicSessionContextStore`** : sérialisation et validation du contexte de session.
- **`CartController`** : ajout groupé, prix courant.
- **`CartViewModel`** : calculs de ligne et de total.

```powershell
# Lancer tous les tests
dotnet test

# Lancer uniquement le projet de tests
dotnet test TechZone.Tests/TechZone.Tests.csproj
```

> État vérifié : **build Release OK, 64/64 tests réussis**.

---

## Conventions de développement

### C#
- Namespaces alignés sur les dossiers (`TechZone.Controllers`, `TechZone.Services`, etc.).
- Nullable et implicit usings activés.
- Champs privés préfixés par `_`, services injectés par constructeur.
- `async/await` avec suffixes `Async`, `CancellationToken` dans les services IA.
- Résultats métier typés plutôt que `bool` / exceptions pour les cas attendus.

### Razor
- `_ViewImports.cshtml` importe les namespaces et Tag Helpers.
- Layouts global et admin séparés.
- Partials réutilisables (`_ProductCard`, `_ProductArtwork`, `_CookieConsent`).
- ViewComponents `CategoryNav`, `CartBadge`, `UserAvatar`.

### CSS / JS
- CSS custom properties, pas de `!important` sauf nécessité.
- JS vanilla, hooks `data-*`, code défensif.
- Respect de `prefers-reduced-motion`.

---

## Limites connues et feuille de route

### Limites actuelles
- Paiement **simulé** : seul le paiement à la livraison est disponible.
- **Identifiants admin codés en dur** et seed de démo exécuté à chaque démarrage (non limité au développement).
- Pas de vérification d'e-mail, de réinitialisation de mot de passe ni de 2FA.
- Pas de rate limiting / CAPTCHA sur login et inscription.
- Uploads validés par extension + `Content-Type` déclaratif (SVG autorisé → risque XSS stocké).
- Pas d'en-têtes de sécurité (CSP, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`).
- Pas de `RowVersion`/verrou optimiste sur `Product` (risque de survente sous forte concurrence).
- L'annulation d'une commande par l'admin ne restitue pas le stock.
- Comparateur uniquement côté navigateur ; les favoris nécessitent un compte.
- Visuels produits hétérogènes (mix SVG/JPG/WEBP), pas de galerie multi-images.
- LocalDB orienté Windows.

### Pistes d'amélioration
- [ ] Déplacer les secrets admin en configuration / user-secrets et gater le seed sur `IsDevelopment()`.
- [ ] Restituer le stock lors d'une annulation de commande (transaction).
- [ ] Ajouter `RowVersion` + update conditionnel (`WHERE Stock >= qty`) ou stratégie de retry.
- [ ] Extraire un `IFileStorageService` (valider magic-bytes, interdire/neutraliser le SVG).
- [ ] Ajouter vérification e-mail, mot de passe oublié, 2FA.
- [ ] Intégrer un vrai fournisseur de paiement (Stripe / PayPal sandbox).
- [ ] Ajouter des en-têtes de sécurité et un rate limiting.
- [ ] Ajouter tests d'intégration `WebApplicationFactory` et CI GitHub Actions.
- [ ] Docker Compose avec SQL Server pour un démarrage reproductible.
- [ ] Avis produits, codes promo, frais de livraison, SEO (slugs, sitemap, JSON-LD).

---

## Auteur

**Omar Khecharem**

- GitHub : [@Omar-khecharem](https://github.com/Omar-khecharem)
- Dépôt : [TechZone-AspDotNes](https://github.com/Omar-khecharem/TechZone-AspDotNes)

Projet réalisé dans un cadre pédagogique (FIGL2) et conçu comme une base solide pour une boutique e-commerce ASP.NET Core.

---

## Licence

Ce projet est publié à des fins **pédagogiques et de démonstration**. Aucune licence open source explicite n'est fournie dans le dépôt. Pour un usage commercial ou une redistribution, ajoutez une licence adaptée (MIT, Apache 2.0, etc.) et vérifiez les droits sur les visuels et contenus.

---

<p align="center">
  <strong>TechZone</strong> — La technologie, bien choisie.
</p>
