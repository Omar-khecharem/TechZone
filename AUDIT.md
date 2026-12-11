# Audit technique — TechZone (ASP.NET Core MVC)

- **Projet** : TechZone — boutique e-commerce high-tech + assistant IA + back-office
- **Branche** : `main`
- **Commit audité** : `42b717a` — *feat: add newsletter, cookie consent and visitor tracking* (2026-12-05)
- **Date de l'audit** : 07/12/2026
- **Stack** : .NET 10 (`10.0.401`), ASP.NET Core MVC, EF Core `10.0.15`, SQL Server/LocalDB, Identity, Razor, JS vanilla, Cloudflare Workers AI
- **Build** : `dotnet build` **OK** (config Release — la config Debug était verrouillée par une instance en cours d'exécution)
- **Tests** : `dotnet test` → **64/64 réussis**, 0 échec, ~1 s
- **Portée** : analyse statique du code source + exécution de la suite de tests

> Ce document remplace l'audit précédent (commit `506d443`), qui ne reflétait plus l'état réel du dépôt (admin, IA, tests, newsletter, suivi visiteurs).

---

## 1. Verdict en 30 secondes

| Axe | Note | Commentaire |
|---|---|---|
| Architecture | 7,5/10 | MVC en couches propre + Area Admin. **Pas** une Clean Architecture stricte (mono-projet), mais cohérent et lisible. |
| Qualité du code | 7,5/10 | Services + interfaces, `AsNoTracking`, ViewModels dédiés, fallback IA robuste. Duplication persistante (upload, pagination, récupération du `userId`, mapping). |
| Sécurité | 5,5/10 | Anti-forgery, Identity, validation IA stricte, secrets Cloudflare via `.env`. Mais **identifiants admin codés en dur**, seed de démo en prod, uploads SVG permissifs, pas de rate limiting ni d'en-têtes de sécurité. |
| Fonctionnel | 8/10 | Parcours d'achat complet + back-office riche + assistant IA original + newsletter + consentement + analytics visites. Manque paiement réel, e-mails transactionnels, avis, promos. |
| Tests / CI | 6/10 | **64 tests unitaires** solides sur le cœur métier et l'IA. Pas encore de tests d'intégration (`WebApplicationFactory`) ni de CI. |
| Documentation | 8,5/10 | README réécrit et à jour, `docs/CLOUDFLARE.md` complet, audit détaillé. |

**Conclusion** : base solide, démontrable en soutenance, avec une vraie fonctionnalité différenciante (TechZoneMagic) et un back-office sérieux. Les priorités restantes sont la **sécurité** (secrets/seed/uploads), quelques **bugs métier** (restitution du stock à l'annulation, concurrence stock), et la **CI**.

---

## 2. Vue d'ensemble du produit

TechZone couvre :

1. **Boutique** : accueil éditorialisé (vidéo hero, deals, catégories, produits), catalogue avec recherche/filtres/tri/pagination, fiche produit, comparateur et favoris côté client.
2. **Compte** : inscription/connexion Identity, profil + photo, historique de commandes.
3. **Panier & commandes** : panier persistant, ajout groupé, checkout transactionnel, confirmation, historique.
4. **TechZoneMagic** : recommandation de produits par IA encadrée serveur, avec ajustements conversationnels et fallback déterministe.
5. **Back-office Admin** : dashboard analytique, CRUD produits/catégories, commandes, clients, médias d'accueil, abonnés, visiteurs.
6. **Acquisition & conformité** : newsletter, bandeau de consentement cookies, suivi de visites anonymisé.

---

## 3. Architecture & couches

L'application est un **monolithe MVC en couches (N-tier)** avec une Area Admin. Le patron est **Modèle-Vue-Contrôleur (MVC)** d'ASP.NET Core (Modèle dans `Models/`, Vue dans `Views/`, Contrôleur dans `Controllers/`), et l'accès aux données utilise le framework ORM **Entity Framework Core** (`ApplicationDbContext` + migrations vers SQL Server).

```text
Navigateur
   │
   ▼
Présentation : Razor Views • ViewModels • ViewComponents • Areas/Admin • wwwroot
   │
   ▼
Contrôleurs : Home • Product • Account • Cart • Order • TechZoneMagic • Newsletter • Consent • Admin/*
   │  (interfaces)
   ▼
Services : Product • Cart • Order • Account • Admin • HomeMedia • Newsletter • Visitor
           TechZoneMagic • NeedInterpreter • ProductSelector • RecommendationAssembler • CloudflareAiClient
   │  (EF Core)
   ▼
Données : ApplicationDbContext • Migrations • DbSeeder • ProductCatalogSeeder
   │
   ▼
SQL Server / LocalDB (TechZoneDb)
```

### Ce qui est bien
- Séparation claire `Controllers → Interfaces → Services → Data`.
- Injection de dépendances systématique (`Program.cs:80-92`).
- ViewModels dédiés ; entités jamais exposées directement.
- `AsNoTracking` sur les lectures ; contraintes Fluent API et `CHECK` (`Data/Context/ApplicationDbContext.cs`).
- Transaction sérialisable pour la commande (`Services/Orders/OrderService.cs:18`).
- Area Admin isolée par `[Authorize(Roles = "Admin")]`.
- **Chaîne IA défensive** : interprétation du besoin → sélection de candidats → validation stricte de la réponse IA → recalcul serveur → fallback.
- Options validées au démarrage (`CloudflareAiOptionsValidator`, `ValidateOnStart`).

### Est-ce une Clean Architecture ?
**Non — c'est du MVC en couches.** Une Clean Architecture stricte aurait des projets séparés :

| Aujourd'hui (mono-projet) | Cible Clean Architecture |
|---|---|
| `Models/` | `Domain/` |
| `Services/` + `Interfaces/` | `Application/` (use cases, DTO) |
| `Data/` + uploads | `Infrastructure/` |
| `Controllers/` + `Views/` + `ViewModels/` + `Areas/` | `Web/` |

**Conseil** : assumer « MVC en couches » est plus crédible qu'une fausse Clean Architecture. Pour marquer des points, extraire au minimum `Domain` et `Infrastructure` en bibliothèques de classes.

### Ambiguïtés / violations de couches
1. **La couche Services dépend des ViewModels** : `AdminService` retourne `AdminDashboardViewModel`, `AdminProductListViewModel`, etc. `HomeMediaService` et `VisitorService` utilisent `AdminOperationResult` / `AdminVisitorStats`. → Déplacer ces DTO dans `Models/` ou `Application/Dtos/`.
2. **`AdminOperationResult` vit dans `ViewModels/Admin/`** alors que c'est un résultat métier → à déplacer.
3. **Upload de fichiers dans les contrôleurs** (`ProductsController`, `CategoriesController`, `HomeMediaController`, `AccountController`) → extraire un `IFileStorageService`.
4. **Pas de repositories** : acceptable avec EF Core (DbContext = Unit of Work). Ne pas en ajouter « pour faire propre ».

---

## 4. Hiérarchie complète du projet

```text
TechZone-AspDotNes/
│
├── Areas/
│   └── Admin/                                  [Back-office, rôle Admin]
│       ├── Controllers/
│       │   ├── Categories/CategoriesController.cs      CRUD catégories + upload image
│       │   ├── Customers/CustomersController.cs        Liste + fiche client
│       │   ├── Dashboard/DashboardController.cs        Tableau de bord analytique
│       │   ├── HomeMedia/HomeMediaController.cs        Vidéo hero, poster, promo, deal
│       │   ├── Orders/OrdersController.cs              Liste, détail, MAJ statuts
│       │   ├── Products/ProductsController.cs          CRUD produits + upload image
│       │   ├── Subscribers/SubscribersController.cs    Liste/suppression abonnés
│       │   └── Visitors/VisitorsController.cs          Stats + journal des visites
│       └── Views/
│           ├── _ViewImports.cshtml
│           ├── _ViewStart.cshtml
│           ├── Categories/{_Form,Create,Edit,Index}.cshtml
│           ├── Customers/{Details,Index}.cshtml
│           ├── Dashboard/Index.cshtml
│           ├── HomeMedia/Index.cshtml
│           ├── Orders/{Details,Index}.cshtml
│           ├── Products/{_Form,Create,Edit,Index}.cshtml
│           ├── Shared/_AdminLayout.cshtml
│           ├── Subscribers/Index.cshtml
│           └── Visitors/Index.cshtml
│
├── Controllers/                                [HTTP public / client, par feature]
│   ├── HomeController.cs                       Index, Privacy, Cookies, Error
│   ├── Account/AccountController.cs            Register, Login, Logout, Profile, AccessDenied
│   ├── Cart/CartController.cs                  Index, Add, AddSelection, UpdateQuantity, Remove
│   ├── Consent/ConsentController.cs            Save (consentement cookies)
│   ├── Newsletter/NewsletterController.cs      Subscribe (AJAX ou formulaire)
│   ├── Orders/OrderController.cs               Checkout, History, Confirmation, Details
│   ├── Products/ProductController.cs           Index (catalogue), Details
│   └── TechZoneMagic/TechZoneMagicController.cs  Index (GET/POST), Adjust
│
├── Data/
│   ├── Context/ApplicationDbContext.cs         DbContext + Fluent API + CHECK
│   ├── Seeders/
│   │   ├── DbSeeder.cs                         Admin, images catégories, catalogue legacy, commandes démo
│   │   └── ProductCatalogSeeder.cs             Catégories + 50 produits réels
│   └── Migrations/
│       ├── 20261118100055_InitialCreate
│       ├── 20261118101101_AddFirstAndLastNameToUser
│       ├── 20261118104353_AddOrderPaymentFields
│       ├── 20261121000707_AddProfilePictureToUser
│       ├── 20261124220356_AddCategoryImage
│       ├── 20261125181704_AddHomeMedia
│       ├── 20261204161612_AddHomeSpotlightConfig
│       ├── 20261205160038_AddAudienceTracking
│       └── ApplicationDbContextModelSnapshot.cs
│
├── Infrastructure/
│   └── FeatureViewLocationExpander.cs          Résolution des vues par feature
│
├── Interfaces/                                 [14 contrats, par feature]
│   ├── Accounts/IAccountService.cs
│   ├── Admin/IAdminService.cs
│   ├── Cart/ICartService.cs
│   ├── Home/IHomeMediaService.cs
│   ├── Newsletter/INewsletterService.cs
│   ├── Orders/IOrderService.cs
│   ├── Products/IProductService.cs
│   ├── TechZoneMagic/
│   │   ├── ICloudflareAiClient.cs
│   │   ├── IMagicSessionContextStore.cs
│   │   ├── INeedInterpreter.cs
│   │   ├── IProductSelector.cs
│   │   ├── IRecommendationAssembler.cs
│   │   └── ITechZoneMagicService.cs
│   └── Visitors/IVisitorService.cs
│
├── Middleware/
│   └── VisitorTrackingMiddleware.cs            Suivi visites HTML GET + cookie tz_vid
│
├── Models/                                     [Entités et objets métier, par feature]
│   ├── Accounts/
│   │   └── ApplicationUser.cs                  IdentityUser + FirstName/LastName/ProfilePictureUrl/Cart/Orders
│   ├── Cart/                                   Cart, CartItem, AddToCartStatus, CartOperationStatus, CartBatchAddResult
│   ├── Categories/Category.cs                  Id, Name (unique), Description, ImageUrl
│   ├── Consent/CookieConsentRecord.cs          Consentement par VisitorId (unique)
│   ├── Home/HomeMedia.cs                       Hero vidéo/poster, promo, produit hero/deal, deal métadonnées
│   ├── Newsletter/NewsletterSubscriber.cs      E-mail unique, source, IP, UA, IsActive
│   ├── Orders/                                 Order, OrderItem, statuts, PlaceOrderRequest, OrderPlacementResult…
│   ├── Products/Product.cs                     Name, Description, Price, Stock, ImageUrl, SalesCount, CreatedAt
│   ├── Recommendations/
│   │   ├── AiContracts.cs                      CloudflareAiRequest/Result, AiSelectionResponse, codes d'erreur
│   │   └── MagicModels.cs                      MagicRequest, NeedProfile, ProductCandidate, RecommendationResult…
│   ├── Shared/                                 AdminDefaults, ErrorViewModel, PagedResult, OrderHistoryPage
│   └── Visitors/SiteVisit.cs                   Visite (visiteur, page, appareil, navigateur, pays…)
│
├── Options/
│   └── TechZoneMagic/
│       ├── CloudflareAiOptions.cs              Enabled, AccountId, ApiToken, Model, BaseUrl, Timeout
│       ├── CloudflareAiOptionsValidator.cs     Validation au démarrage
│       └── TechZoneMagicOptions.cs             Candidats, recommandations, dépassement, longueurs, temperature
│
├── Services/                                   [Implémentations métier, par feature]
│   ├── Accounts/                               AccountService, FrenchIdentityErrorDescriber
│   ├── Admin/AdminService.cs                   Dashboard, produits, catégories, commandes, clients
│   ├── Cart/CartService.cs                     GetCart, Add, UpdateQuantity, RemoveItem
│   ├── Home/HomeMediaService.cs                Get/Update médias accueil
│   ├── Newsletter/NewsletterService.cs         Subscribe, GetSubscribers, Delete
│   ├── Orders/OrderService.cs                  PlaceOrder (transaction sérialisable), GetOrders, GetOrder
│   ├── Products/ProductService.cs              GetProducts, GetCategories, counts, price range, GetById
│   ├── TechZoneMagic/                          CloudflareAiClient, MagicSessionContextStore, NeedInterpreter,
│   │                                           ProductSelector, RecommendationAssembler, TechZoneMagicService,
│   │                                           TextNormalizer
│   └── Visitors/VisitorService.cs              TrackVisit, SaveConsent, GetVisitors, GetStats
│
├── TechZone.Tests/                             [xUnit — 64 tests]
│   ├── Controllers/CartControllerTests.cs
│   ├── Services/                               CloudflareAiClient, MagicSessionContextStore, NeedInterpreter,
│   │                                           ProductSelector, RecommendationAssembler, TechZoneMagicService
│   ├── Support/{FakeCartService, FakeCloudflareAiClient, FakeProductService,
│   │            MagicStages, RecordingHttpMessageHandler, RecordingLogger}.cs
│   ├── ViewModels/CartViewModelTests.cs
│   └── TechZone.Tests.csproj
│
├── ViewComponents/
│   ├── CartBadgeViewComponent.cs               Compteur panier dans l'en-tête
│   ├── CategoryNavViewComponent.cs             Navigation catégories (cache requête)
│   └── UserAvatarViewComponent.cs              Avatar utilisateur
│
├── ViewModels/                                 [Modèles d'affichage, par feature]
│   ├── Accounts/                               Login, Register, Profile
│   ├── Admin/                                  AdminOperationResult + Dashboard, produits, catégories,
│   │                                           commandes, clients, médias, abonnés, visiteurs
│   ├── Cart/                                   CartViewModel, CartItemViewModel
│   ├── Categories/CategoryFilterViewModel.cs
│   ├── Home/HomeViewModel.cs
│   ├── Orders/                                 Checkout, historique, détail, confirmation, résumés, labels
│   ├── Products/                               CatalogViewModel, ProductCardViewModel, ProductDetailsViewModel
│   └── TechZoneMagic/TechZoneMagicViewModel.cs Vues de résultat et d'ajustement
│
├── Views/
│   ├── _ViewImports.cshtml / _ViewStart.cshtml
│   ├── Account/{AccessDenied,Login,Profile,Register}.cshtml
│   ├── Cart/Index.cshtml
│   ├── Home/{Cookies,Index,Privacy}.cshtml
│   ├── Orders/{Checkout,Confirmation,Details,History}.cshtml
│   ├── Products/{Index,Details,_ProductCard}.cshtml
│   ├── TechZoneMagic/Index.cshtml
│   └── Shared/
│       ├── _Layout.cshtml / _Layout.cshtml.css
│       ├── _CookieConsent.cshtml
│       ├── _ProductArtwork.cshtml
│       ├── _ValidationScriptsPartial.cshtml
│       ├── Error.cshtml
│       └── Components/{CartBadge,CategoryNav,UserAvatar}/Default.cshtml
│
├── wwwroot/
│   ├── css/{site.css, admin.css, techzone-magic.css}
│   ├── js/{site.js, techzone-magic.js}
│   ├── images/{categories, hero, logo, products, placeholder-tech.svg}
│   ├── uploads/{avatars, categories, products, home}   (gitignoré)
│   ├── lib/                                            (jQuery, validation, unobtrusive)
│   └── favicon.ico
│
├── docs/
│   └── CLOUDFLARE.md                           Guide Workers AI
│
├── Properties/launchSettings.json              Profils http (5075) / https (7111)
├── .env                                        Secrets locaux (gitignoré)
├── .env.example                                Modèle de variables
├── .gitignore
├── appsettings.json / appsettings.Development.json
├── GlobalUsings.cs                             Usings globaux
├── Program.cs                                  DI, Identity, pipeline, session, seed
├── TechZone.csproj
├── TechZone-AspDotNes.sln                      App + Tests
├── README.md
├── AUDIT.md                                    Ce document
└── Projet ASP.NET CORE FIGL2.pdf
```

---

## 5. Inventaire des modules

### Contrôleurs (8 publics + 8 admin)
| Contrôleur | Accès | Rôle |
|---|---|---|
| `Home` | Public | Accueil, Privacy, Cookies, Error |
| `Product` | Public | Catalogue, fiche |
| `Account` | Mixte | Register/Login (anon), Profile (auth), AccessDenied |
| `Cart` | Authentifié | Panier, ajout, ajout groupé, MAJ, suppression |
| `Order` | Authentifié | Checkout, historique, détail, confirmation |
| `TechZoneMagic` | Public | Recommandation IA + ajustements |
| `Newsletter` | Public | Inscription |
| `Consent` | Public | Consentement cookies |
| `Admin/*` | Rôle Admin | Dashboard, produits, catégories, commandes, clients, médias, abonnés, visiteurs |

### Services (16)
`AccountService`, `ProductService`, `CartService`, `OrderService`, `AdminService`, `HomeMediaService`, `NewsletterService`, `VisitorService`, `TechZoneMagicService`, `NeedInterpreter`, `ProductSelector`, `RecommendationAssembler`, `CloudflareAiClient`, `MagicSessionContextStore`, `FrenchIdentityErrorDescriber`, `TextNormalizer` (statique).

### Pipeline applicatif (`Program.cs`)
1. Chargement `.env` (DotNetEnv) puis mapping `CLOUDFLARE_*` → config.
2. Options Cloudflare (validation au démarrage) + HttpClient typé.
3. MVC, `HttpContextAccessor`, cache distribué, **session** (30 min, cookie `HttpOnly`/`Lax`).
4. Limite d'upload 64 Mo (FormOptions + Kestrel).
5. `DbContext` SQL Server + Identity (règles mot de passe, describer FR).
6. Enregistrement de tous les services.
7. Seed (`DbSeeder.SeedAsync`) **à chaque démarrage**.
8. Exception handler + HSTS hors dev, HTTPS redirect.
9. Fichiers statiques + `/uploads`, routing, session, auth, **VisitorTrackingMiddleware**, `MapStaticAssets`.
10. Routes : Area `{area:exists}/{controller=Dashboard}/{action=Index}/{id?}` puis default.

---

## 6. Modèle de données & migrations

- **Entités** : `ApplicationUser`, `Category`, `Product`, `Cart`, `CartItem`, `Order`, `OrderItem`, `HomeMedia`, `NewsletterSubscriber`, `SiteVisit`, `CookieConsentRecord`.
- **Index uniques** : `Category.Name`, `Cart.UserId`, `(CartItem.CartId, ProductId)`, `Order.OrderNumber`, `NewsletterSubscriber.Email`, `CookieConsentRecord.VisitorId`.
- **CHECK** : prix/stock/ventes ≥ 0, quantités > 0, montants ≥ 0.
- **Suppressions** : Restrict (produit↔catégorie, produit↔panier/commande, commande↔utilisateur), Cascade (panier→lignes, commande→lignes).
- **Enums** stockés en chaînes.
- **8 migrations** présentes ; le schéma est cohérent avec le modèle.

---

## 7. Sécurité

### Points positifs
- Anti-forgery sur tous les `POST`.
- `returnUrl` validé via `Url.IsLocalUrl` (pas d'open redirect).
- Requêtes EF paramétrées (pas d'injection SQL).
- HTTPS + HSTS hors dev.
- Secrets Cloudflare via `.env` gitignoré + variables d'environnement ; token jamais journalisé ni exposé.
- Prompt IA traité en « données non fiables » + validation stricte + total recalculé serveur.
- Contrôle `UserId` systématique sur panier/commandes.
- Session cookie `HttpOnly`, `SameSite=Lax`, `Secure` selon la requête.

### Risques identifiés

| Sévérité | Problème | Détail |
|---|---|---|
| **P0** | Identifiants admin codés en dur | `Models/Shared/AdminDefaults.cs:5-7` (`admin@techzone.fr` / `Admin1234`). À déplacer en configuration / user-secrets / variables d'env. |
| **P0** | Seed de démo exécuté à chaque démarrage, même en production | `Program.cs:104-110` + `Data/Seeders/DbSeeder.cs` (crée admin, catalogue, 5 clients, 32 commandes). Gater sur `app.Environment.IsDevelopment()`. |
| **P1** | Uploads trop permissifs | Extension + `Content-Type` déclaratif ; **SVG autorisé** (`ProductsController.cs:16-21`, `CategoriesController.cs:15-20`, `HomeMediaController.cs:23-28`) → **XSS stocké** possible. Vérifier les magic-bytes, interdire/neutraliser le SVG, stocker hors `wwwroot`. |
| **P1** | Pas de rate limiting ni CAPTCHA | Login/inscription/newsletter exposés au brute force et au spam. |
| **P1** | Pas de vérification e-mail / mot de passe oublié / 2FA | Comptes créés sans confirmation. |
| **P2** | En-têtes de sécurité absents | Pas de CSP, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`. Google Fonts externe à autoriser en CSP. |
| **P2** | Data Protection non persistée | Sessions invalidées au redémarrage / en multi-instance. |
| **P2** | Énumération de comptes | Messages Identity à l'inscription/connexion. |
| **P2** | Pas de journal d'audit admin | Aucune trace des actions sensibles (MAJ commande, suppressions). |

---

## 8. Bugs et risques métier

| Sévérité | Problème | Détail / fichier |
|---|---|---|
| **P1** | L'annulation de commande ne restitue pas le stock | `AdminService.UpdateOrderAsync` (`AdminService.cs:678-706`) change seulement les statuts. Passer en `Cancelled` devrait ré-incrémenter `Stock` et décrémenter `SalesCount` dans une transaction. |
| **P1** | Risque de survente (concurrence) | Pas de `RowVersion`/`ConcurrencyToken` sur `Product` ; transaction `Serializable` sans stratégie de retry (`Services/Orders/OrderService.cs:18`). |
| **P1** | Race condition panier | `CartService.AddAsync` read-modify-write sans transaction (`CartService.cs:47-78`). |
| **P2** | Revenu du dashboard incohérent | `AdminService.GetDashboardAsync` compte les commandes non annulées même impayées (`AdminService.cs:51-53`) alors que `PaymentStatus` existe. Décider : CA = payé ou commandé. |
| **P2** | `HomeMedia` peut avoir plusieurs lignes | `HomeMediaService.GetAsync` prend la première sans contrainte d'unicité (`HomeMediaService.cs:18-25`). Forcer une ligne unique. |
| **P2** | Pas de page 404 personnalisée | Pas de `UseStatusCodePagesWithReExecute`. |
| **P2** | Dates UTC affichées telles quelles | Décalage horaire possible à l'affichage (Tunisie). Convertir à l'affichage. |
| **P3** | Seed de démo non idempotent au niveau produit | `ProductCatalogSeeder` compare par nom (OK), mais le catalogue legacy + réel peut surprendre en démo (62 produits). Documenter. |

---

## 9. Duplication & code smells

| Problème | Où | Correctif |
|---|---|---|
| Pipeline upload dupliqué | `ProductsController`, `CategoriesController`, `HomeMediaController`, `AccountController` | Un seul `IFileStorageService` (validation magic-bytes, save, delete, quarantaine). |
| Pagination dupliquée | `ProductService`, `OrderService`, `AdminService` (×3), `NewsletterService`, `VisitorService` | Helper générique `PagedResult<T>.Create(query, page, pageSize)` + extension `IQueryable`. |
| Récupération du `userId` dupliquée | `AccountController`, `CartController`, `OrderController`, `CartBadgeViewComponent`, `UserAvatarViewComponent` | `ICurrentUserService` ou extension `User.GetUserId()`. |
| Mapping `Product → ProductCardViewModel` dupliqué | `HomeController`, `ProductController` | Factory `ProductCardViewModel.FromProduct()`. |
| `GetCategoriesAsync()` dupliqué | `ProductService` et `AdminService` | Une seule source. |
| Clés `TempData` en chaînes magiques | `"SuccessMessage"`, `"ErrorMessage"`, `"AdminSuccess"`, `"AdminError"`, `"Newsletter*"` | Constantes `TempDataKeys`. |
| Exceptions avalées | `catch (IOException) {}` (suppression d'image) | Logger au minimum. |
| Nombres magiques | seuil stock ≤ 5, tailles de page | Constantes de configuration. |
| Service dépendant des ViewModels | `AdminService`, `HomeMediaService`, `VisitorService` | DTO dans `Models/`/`Application/`. |

---

## 10. Tests & qualité

- **64 tests xUnit**, tous verts, exécutés en ~1 s.
- Bonne couverture du **cœur différenciant** : TechZoneMagic (sélection, fallback, ajustements), `NeedInterpreter`, `ProductSelector`, `RecommendationAssembler`, `CloudflareAiClient`, `MagicSessionContextStore`, `CartController`, `CartViewModel`.
- **Manque** : tests d'intégration `WebApplicationFactory` (checkout, auth, admin), tests de `OrderService`/`CartService`/`AdminService` avec EF InMemory ou SQLite, tests de l'annulation de commande.
- **Manque** : CI (build + tests à chaque push), analyse statique (analyzers, `dotnet format`).

---

## 11. Performance & observabilité

- Lectures en `AsNoTracking`, projections ciblées, `Include` maîtrisés.
- Pagination côté base (`Skip/Take`).
- Navigation catégories mise en cache par requête (`HttpContext.Items`).
- Points d'attention :
  - `AdminService.GetDashboardAsync` enchaîne de nombreuses requêtes (acceptable pour un dashboard, à surveiller).
  - `ProductSelector` recharge chaque produit via `GetProductByIdAsync` dans la boucle de résultat (`TechZoneMagicService`) — N+1 potentiel ; envisager un chargement groupé.
  - Pas de `CancellationToken` systématique dans les actions MVC (présent surtout dans la chaîne IA).
  - Pas de logs structurés centralisés ni de health checks.

---

## 12. Fonctionnalités manquantes (socle e-commerce)

| Priorité | Fonctionnalité | Pourquoi |
|---|---|---|
| P0 | Paiement réel (Stripe/PayPal sandbox) | `PaymentMethod` n'a qu'une valeur (`CashOnDelivery`). |
| P0 | Tests d'intégration + CI | Crédibilité ingénierie. |
| P1 | Vérification e-mail + mot de passe oublié + 2FA | Indispensable pour un site « réel ». |
| P1 | Gestion des adresses (carnet, défaut) | Checkout ressaisi à chaque commande. |
| P1 | Avis/notes produits modérés | Confiance + contenu. |
| P1 | Codes promo / frais de livraison / TVA | Total = somme des prix uniquement. |
| P1 | Annulation/suivi de commande côté client + timeline | Aujourd'hui seul l'admin change le statut. |
| P1 | Restauration du stock à l'annulation | Bug métier (§8). |
| P2 | Variantes produit, SKU, galerie multi-images | `Product` est mono-image. |
| P2 | Alertes stock | Utile en high-tech. |
| P2 | Wishlist/comparateur côté serveur | Actuellement `localStorage`. |
| P2 | SEO : slugs, meta, sitemap, robots, JSON-LD | URLs `/Product/Details/{id}`. |
| P2 | Pages légales (CGV, mentions) + consentement complet | `Privacy`/`Cookies` existent. |
| P2 | E-mails transactionnels | Aucun. |
| P3 | Docker Compose + CI GitHub Actions | Reproductibilité. |
| P3 | Observabilité (logs structurés, health checks) | Production. |

---

## 13. Améliorations techniques prioritaires

1. **Sécuriser les secrets et le seed** : `AdminDefaults` → configuration/user-secrets ; `DbSeeder` → `if (app.Environment.IsDevelopment())`.
2. **Restitution du stock à l'annulation** dans une transaction.
3. **Extraire un `IFileStorageService`** (magic-bytes, SVG neutralisé, stockage hors `wwwroot`) utilisé par les 3+ contrôleurs.
4. **`RowVersion` sur `Product`** + `ExecuteUpdate` conditionnel (`WHERE Stock >= qty`) ou retry EF.
5. **Helper de pagination** + `ICurrentUserService` + constantes `TempDataKeys`.
6. **Rate limiting** (`AddRateLimiter`) sur login/inscription/newsletter + en-têtes de sécurité.
7. **Tests d'intégration** (`WebApplicationFactory`) + **CI GitHub Actions**.
8. **Logging** `ILogger<T>` dans les services (échecs upload, changements de statut, erreurs IA déjà loggées).
9. **`CancellationToken`** dans les actions et services async.
10. **`UseStatusCodePagesWithReExecute("/Home/Error")`** pour une 404 propre.

---

## 14. Roadmap proposée

**Avant la soutenance (court terme)**
1. Déplacer les secrets admin en configuration et gater le seed de démo hors dev.
2. Corriger l'annulation de commande (stock + ventes) dans une transaction.
3. Extraire les constantes `TempData` et un helper de pagination.
4. Ajouter 5-10 tests d'intégration (checkout, auth, admin).
5. Finaliser la documentation (README + audit) — **fait**.

**Après la soutenance (si le projet continue)**
6. `FileStorageService` + sécurisation des uploads (magic-bytes, SVG).
7. Rate limiting + en-têtes de sécurité (CSP, etc.).
8. Paiement Stripe sandbox + e-mails transactionnels.
9. Avis produits + codes promo + frais de livraison.
10. Docker Compose + CI + observabilité.

---

## 15. Checklist soutenance

**Scénario de démo (5-7 min)**
1. Accueil (vidéo hero, deals, catégories, produits).
2. Recherche + filtres + tri + comparateur.
3. Fiche produit → ajout au panier → ajout groupé.
4. Inscription/connexion → profil (+ photo).
5. Checkout → confirmation → historique.
6. **TechZoneMagic** : besoin + budget → recommandation → ajustement (« moins cher », « nouveau budget »).
7. Admin : dashboard, CRUD produit (upload), changement de statut de commande, abonnés, visiteurs.

**Réponses à préparer pour le jury**
- « Pourquoi pas de Clean Architecture ? » → MVC en couches assumé, séparation claire, pas de sur-ingénierie.
- « Comment sécurisez-vous l'IA ? » → candidats filtrés serveur, JSON strict, validation, recalcul du total, fallback.
- « Comment gérez-vous la concurrence sur le stock ? » → transaction sérialisable aujourd'hui, `RowVersion`/update conditionnel comme évolution.
- « Où sont les tests ? » → 64 tests xUnit sur le cœur métier et l'IA ; intégration/CI à venir.
- « Le paiement est-il réel ? » → simulé (COD), intégration Stripe prévue.
- « Comment sécurisez-vous les uploads ? » → extension/type/taille aujourd'hui ; magic-bytes + SVG à durcir.

---

## 16. Quick wins (aujourd'hui, < 2 h)

- [ ] Déplacer `AdminEmail`/`AdminPassword` vers configuration/user-secrets.
- [ ] Entourer `DbSeeder.SeedAsync` d'un `if (app.Environment.IsDevelopment())`.
- [ ] Restituer le stock lors d'une annulation de commande.
- [ ] Ajouter `UseStatusCodePagesWithReExecute("/Home/Error")`.
- [ ] Extraire les clés `TempData` en constantes.
- [ ] Ajouter un helper de pagination générique.
- [ ] Ajouter `ICurrentUserService` (ou extension `GetUserId()`).
- [ ] Interdire le SVG dans les uploads (ou le servir en `Content-Disposition: attachment`).

---

*Audit réalisé sur le code source et la suite de tests. Build Release : OK. Tests : 64/64 réussis. La configuration Debug n'a pas pu être rebuildée car une instance de l'application était en cours d'exécution (fichier `TechZone.exe`/`TechZone.dll` verrouillé) — sans incidence sur la validité du code.*
