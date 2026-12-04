# Audit TechZone — ASP.NET Core MVC

- **Projet** : TechZone (boutique e-commerce high-tech)
- **Commit audité** : `506d443` (branche `main`)
- **Date** : 27/11/2026
- **Stack** : .NET 10, ASP.NET Core MVC, EF Core 10, SQL Server/LocalDB, Identity, Razor, JS vanilla
- **Build** : `dotnet build` OK, 0 avertissement, 0 erreur

---

## 1. Verdict en 30 secondes

| Axe | Note | Commentaire |
|---|---|---|
| Architecture | 7/10 | MVC en couches propre, **pas** une Clean Architecture stricte (mono-projet). Très correct pour un projet pédagogique. |
| Qualité du code | 7/10 | Lisible, services + interfaces, `AsNoTracking`, bons ViewModels. Duplication réelle (upload, pagination, claim user). |
| Sécurité | 5/10 | Anti-forgery et Identity bien utilisés, mais **identifiants admin codés en dur**, seed de démo en prod, uploads trop permissifs. |
| Fonctionnel | 6/10 | Parcours achat complet (catalogue → panier → checkout → historique) + admin. Manque le socle e-commerce réel (paiement, e-mail, avis, promos...). |
| Tests / CI | 0/10 | **Aucun test**, aucune CI, aucun Docker. |
| Documentation | 8/10 | README très complet mais **partiellement obsolète** (il dit qu'il n'y a pas d'admin alors que l'Area Admin existe). |

**Conclusion** : base solide et démontrable en soutenance. Les priorités avant la soutenance sont : sécurité (secrets/seed), quelques bugs métier (annulation de commande, concurrence stock), et 1 à 2 fonctionnalités "wow" bien choisies.

---

## 2. Structure & architecture

### Ce qui est bien
- Séparation claire : `Controllers` → `Interfaces` → `Services` → `Data` (`ApplicationDbContext`).
- Injection de dépendances systématique dans `Program.cs:31-36`.
- ViewModels dédiés, entités jamais exposées directement aux vues.
- `AsNoTracking` sur les lectures, contraintes Fluent API et check constraints dans `ApplicationDbContext.cs:28-127`.
- Transactions sérialisables pour la commande (`OrderService.cs:20-21`).
- Admin isolé dans une Area avec `[Authorize(Roles = "Admin")]`.

### Est-ce une Clean Architecture ?
**Non, c'est du MVC en couches (N-tier).** Une Clean Architecture stricte aurait des projets séparés :

| Aujourd'hui (mono-projet) | Cible Clean Architecture |
|---|---|
| `Models/` | `Domain/` (entités + règles) |
| `Services/` + `Interfaces/` | `Application/` (use cases, DTO) |
| `Data/` | `Infrastructure/` (EF, Identity, fichiers) |
| `Controllers/` + `Views/` + `ViewModels/` | `Web/` (présentation) |

**Conseil** : ne pas sur-ingénierer pour la soutenance. Dire honnêtement « architecture MVC en couches » est plus crédible que de prétendre à une Clean Architecture. Si tu veux marquer des points, extrais au minimum `Domain` et `Infrastructure` en bibliothèques de classes.

### Ambiguïtés / violations de couches
1. **La couche Services dépend des ViewModels** (présentation) : `AdminService` retourne `AdminDashboardViewModel`, `AdminProductListViewModel`... et `HomeMediaService` utilise `AdminOperationResult`. La logique métier ne devrait pas connaître l'UI. Correctif simple : déplacer les DTO de service dans `Models/` ou `Application/Dtos/`.
2. **`AdminOperationResult` est dans `ViewModels/Admin/`** alors que c'est un résultat métier → à déplacer.
3. **Upload de fichiers dans les contrôleurs** (`ProductsController`, `CategoriesController`, `HomeMediaController`) : c'est de l'infrastructure, à extraire dans un `IFileStorageService`.
4. **Pas de repositories** : acceptable avec EF Core (DbContext = Unit of Work), ne pas ajouter des repositories juste pour "faire propre".

---

## 3. Duplication & code smells

| Problème | Où | Correctif |
|---|---|---|
| Pipeline upload dupliqué 3× (validation + save + delete) | `ProductsController.cs:210-283`, `CategoriesController.cs:185-258`, `HomeMediaController.cs:145-255` | Un seul `FileStorageService` (valider, sauver, supprimer, magic-bytes). |
| Pagination dupliquée 5× | `ProductService.cs:72-81`, `OrderService.cs:120-128`, `AdminService.cs:321-336`, `:584-599`, `:728-742` | Helper générique `PagedResult<T>.Create(query, page, pageSize)` + `IQueryable` extension. |
| Récupération du `userId` dupliquée 5× | `AccountController.cs:255`, `CartController.cs:95-99`, `OrderController.cs:188-192`, `UserAvatarViewComponent.cs:19`, `CartBadgeViewComponent.cs:18` | `ICurrentUserService` ou méthode d'extension `User.GetUserId()`. |
| Mapping `Product` → `ProductCardViewModel` dupliqué | `HomeController.cs:47-60` et `ProductController.cs:157-170` | Factory `ProductCardViewModel.FromProduct()`. |
| `GetCategoriesAsync()` dupliqué | `ProductService.cs:92-98` et `AdminService.cs:365-371` | Une seule source. |
| Clés TempData en chaînes magiques | `"SuccessMessage"`, `"ErrorMessage"`, `"AdminSuccess"`, `"AdminError"` partout | Constantes `TempDataKeys`. |
| Exceptions avalées silencieusement | `catch (IOException) {}` (upload) | Logger au minimum. |
| Nombres magiques | seuil stock ≤ 5 (`AdminService.cs:221,279`), tailles de page | Constantes de configuration. |
| `catch { rollback; throw; }` | `OrderService.cs:104-108` | OK, mais le contrôleur ne gère pas l'exception → 500 brut. Ajouter un message utilisateur. |

---

## 4. Bugs et risques métier concrets

| Sévérité | Problème | Détail / fichier |
|---|---|---|
| **P0** | Identifiants admin codés en dur | `AdminDefaults.cs:5-7` : `admin@techzone.fr` / `Admin1234`. À déplacer en configuration / variables d'environnement / user-secrets. |
| **P0** | Seed de démo exécuté à chaque démarrage, même en production | `Program.cs:40-46` + `DbSeeder.cs:305` crée 32 commandes et 5 clients de démo. Garder uniquement en `Development`. |
| **P1** | Annulation de commande ne restitue pas le stock | `AdminService.UpdateOrderAsync` (`:678-706`) change juste le statut. Passer une commande en `Cancelled` devrait ré-incrémenter `Stock` et décrémenter `SalesCount`. |
| **P1** | Risque de survente (concurrence) | Pas de `RowVersion`/`ConcurrencyToken` sur `Product` (`Product.cs`). Transaction `Serializable` sans stratégie de retry (`OrderService.cs:20-21`). Deux checkouts simultanés peuvent échouer ou se bloquer. |
| **P1** | Race condition panier | `CartService.AddAsync` fait un read-modify-write sans transaction (`CartService.cs:47-78`). Deux ajouts simultanés peuvent se perdre. |
| **P1** | Revenu total incohérent | `AdminService.cs:53` compte toutes les commandes non annulées, même impayées, alors que `PaymentStatus` existe. Décider : CA = payé ou commandé ? |
| **P2** | `HomeMedia` peut avoir plusieurs lignes | `HomeMediaService.GetAsync()` prend la première sans contrainte d'unicité. Forcer une ligne unique (Id fixe) ou index. |
| **P2** | Pas de page 404 personnalisée | Pas de `UseStatusCodePagesWithReExecute`. |
| **P2** | Dates en UTC affichées telles quelles | Décalage d'1h pour la Tunisie. Convertir à l'affichage ou stocker un fuseau. |
| **P2** | Newsletter factice | `site.js:1330-1363` valide l'e-mail côté client puis... rien. Aucun endpoint serveur. À retirer ou implémenter. |
| **P3** | Fichiers inutiles versionnés | `temp.txt`, `test.txt` suivis par git. À supprimer. |
| **P3** | README obsolète | `README.md:894` dit « Pas d'espace administrateur » alors que l'Admin existe. Mettre à jour la section limites. |

---

## 5. Sécurité

**Points positifs**
- Anti-forgery sur tous les POST (`[ValidateAntiForgeryToken]`).
- `returnUrl` vérifié avec `Url.IsLocalUrl` (pas d'open redirect).
- Requêtes EF paramétrées (pas d'injection SQL).
- HTTPS + HSTS hors dev (`Program.cs:48-54`).
- Aucun secret dans `appsettings.json`.

**À corriger / ajouter**
- **P0** : secrets admin codés en dur + seed de démo en production (voir §4).
- **P1** : vérification d'e-mail, mot de passe oublié, confirmation de compte, 2FA absents.
- **P1** : pas de rate limiting ni CAPTCHA sur login/inscription → brute force.
- **P1** : uploads validés seulement par extension + `Content-Type` déclaratif. Les SVG sont autorisés → **XSS stocké** possible. Vérifier les magic-bytes, interdire le SVG (ou le servir en `Content-Disposition: attachment`), stocker hors `wwwroot`.
- **P2** : en-têtes de sécurité absents (CSP, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`).
- **P2** : clés Data Protection non persistées → sessions invalidées au redémarrage / en multi-instance.
- **P2** : configuration cookie explicite (`SecurePolicy`, `SameSite`) recommandée.
- **P2** : énumération de comptes possible via les erreurs Identity à l'inscription.
- **P3** : pas de journal d'audit des actions admin.

---

## 6. Fonctionnalités manquantes (socle e-commerce)

| Priorité | Fonctionnalité | Pourquoi |
|---|---|---|
| P0 | Paiement réel (Stripe/PayPal sandbox) ou au moins choix de méthode | Actuellement `PaymentMethod` n'a qu'une valeur (`CashOnDelivery`). |
| P0 | Tests automatisés (xUnit + `WebApplicationFactory`) | Aucun test dans le dépôt. |
| P1 | Vérification e-mail + mot de passe oublié + 2FA | Indispensable pour un site "réel". |
| P1 | Gestion des adresses (carnet, adresse par défaut) | Checkout ressaisi à chaque fois. |
| P1 | Avis / notes produits (modérés) | Confiance + contenu. |
| P1 | Codes promo / promotions / frais de livraison / TVA | Total actuellement = somme des prix, sans livraison ni remise. |
| P1 | Annulation / suivi de commande côté client + timeline | Aujourd'hui seul l'admin change le statut. |
| P1 | Restauration du stock à l'annulation | Bug métier (voir §4). |
| P2 | Variantes produit (taille/couleur), SKU, plusieurs images | Le modèle `Product` est mono-image. |
| P2 | Alertes stock ("prévenez-moi") | Utile en high-tech. |
| P2 | Wishlist et comparateur côté serveur | Actuellement `localStorage` uniquement. |
| P2 | SEO : slugs, meta, sitemap.xml, robots.txt, JSON-LD | URLs actuelles `/Product/Details/{id}`. |
| P2 | Pages légales (CGV, mentions, cookies) + consentement | `Privacy` seule existe. |
| P2 | Notifications e-mail transactionnelles | Aucune. |
| P2 | Export CSV / rapports admin, gestion des retours/remboursements | Back-office incomplet. |
| P3 | Docker Compose + CI GitHub Actions | Reproductibilité + crédibilité. |
| P3 | Observabilité (logs structurés, health checks) | Débogage production. |

---

## 7. Améliorations techniques prioritaires

1. **Extraire un `IFileStorageService`** (valider, sauver, supprimer) et l'utiliser dans les 3 contrôleurs admin. Gain : ~150 lignes supprimées, une seule politique de sécurité.
2. **Helper de pagination** générique pour supprimer les 5 duplications.
3. **`ICurrentUserService`** pour centraliser le `userId`.
4. **`RowVersion` sur `Product`** + `ExecuteUpdate` conditionnel (`WHERE Stock >= qty`) ou stratégie de retry EF.
5. **Annulation de commande** : transaction qui restitue le stock.
6. **Guider le seed** par `app.Environment.IsDevelopment()`.
7. **Configuration** : `IOptions<AdminOptions>` + user-secrets pour les identifiants.
8. **Logging** : `ILogger<T>` dans les services, surtout pour les échecs d'upload et les changements de statut.
9. **`CancellationToken`** dans les actions et services async.
10. **Tests** : au minimum `OrderService` (stock, total, annulation), `CartService`, et un test d'intégration du checkout.

---

## 8. Fonctionnalités innovantes (pour impressionner le jury)

### A. Dans la logique du site (réalistes et démontrables)

1. **Setup Builder / Configurateur de PC** — *la meilleure idée pour ce site.*
   L'utilisateur choisit CPU → cartes mères compatibles → RAM → GPU → alimentation, avec **règles de compatibilité** (socket, DDR4/DDR5, watts, format). Total en direct, avertissements, puis « ajouter tout le setup au panier ». Très impressionnant, 100 % offline, et ça exploite le catalogue existant.
2. **« Fréquemment achetés ensemble »** — recommandations par co-occurrence calculées en SQL sur `OrderItems` (pas besoin de ML). Affichage sur la fiche produit.
3. **TechZone Score** — note qualité/prix normalisée par catégorie, affichée en badge. Simple à calculer, très visuel.
4. **Suivi de commande + estimation de livraison par gouvernorat tunisien** — timeline de statuts et date estimée selon la ville.
5. **Programme de fidélité** — points par achat, paliers (Bronze/Argent/Or), parrainage.
6. **Ventes flash réelles côté serveur** — le compte à rebours actuel (`site.js:1244-1293`) est simulé « jusqu'à dimanche ». Le brancher sur une entité `Promotion` avec dates en base.
7. **Avis vérifiés + résumé automatique** — seuls les clients ayant acheté peuvent noter.
8. **Reprise / trade-in** — estimation d'un ancien produit en bon d'achat.
9. **Wishlist partageable** — lien public d'une liste de souhaits.
10. **Alertes stock** — « prévenez-moi quand disponible ».

### B. Logique externe / intégrations (à mentionner comme évolutions)

- Paiement **Stripe sandbox** (ou PayPal).
- Connexion **Google OAuth**.
- E-mails **SMTP/SendGrid**, SMS de confirmation.
- Stockage images **Cloudinary**.
- **reCAPTCHA** sur inscription/contact.
- API de livraison / calcul de frais par transporteur.
- API IA pour assistant d'achat ou génération de descriptions.

### C. Top 5 à faire pour la soutenance (impact / effort)

| # | Fonctionnalité | Impact | Effort | Pourquoi |
|---|---|---|---|---|
| 1 | **Setup Builder compatible** | Très élevé | Moyen | Unique, colle parfaitement au high-tech, démontrable en 2 min. |
| 2 | **Annulation avec restitution du stock** | Élevé | Faible | Corrige un vrai bug métier, montre la rigueur. |
| 3 | **« Fréquemment achetés ensemble »** | Élevé | Faible/Moyen | Effet "intelligence" sans ML. |
| 4 | **Suivi de commande + timeline + estimation livraison** | Élevé | Faible | Très visible côté client. |
| 5 | **Tests + Docker + CI** | Moyen (jury technique) | Moyen | Crédibilité ingénierie. |

---

## 9. Roadmap proposée

**Avant la soutenance (1 semaine)**
1. Déplacer les secrets admin en configuration et désactiver le seed de démo hors dev.
2. Corriger l'annulation de commande (stock + ventes).
3. Supprimer `temp.txt` / `test.txt`, mettre à jour le README.
4. Ajouter un projet de tests avec 5-10 tests clés.
5. Choisir **une** fonctionnalité innovante (Setup Builder recommandé) et la finir.

**Après la soutenance (si le projet continue)**
6. Extraire `FileStorageService` + helper de pagination + `ICurrentUserService`.
7. Paiement Stripe sandbox + e-mails transactionnels.
8. Avis produits + codes promo + frais de livraison.
9. Docker Compose + CI.
10. Sécurité uploads (magic-bytes, SVG interdit) + en-têtes HTTP.

---

## 10. Checklist soutenance

**Scénario de démo (5 min)**
1. Accueil (hero vidéo, catégories, produits).
2. Recherche + filtres + tri + comparateur.
3. Fiche produit → ajout au panier.
4. Inscription/connexion → profil.
5. Checkout → confirmation → historique.
6. Admin : dashboard (graphiques), gestion produit (upload), commande (changement de statut).
7. Fonctionnalité innovante (Setup Builder ou recommandations).

**À préparer comme réponses au jury**
- « Pourquoi pas de Clean Architecture ? » → MVC en couches assumé, séparation claire, pas de sur-ingénierie pour la taille du projet.
- « Comment gérez-vous la concurrence sur le stock ? » → transaction sérialisable aujourd'hui, et `RowVersion`/update conditionnel comme évolution.
- « Où sont les tests ? » → à ajouter, priorité identifiée.
- « Le paiement est-il réel ? » → simulé (COD), intégration Stripe prévue.
- « Comment sécurisez-vous les uploads ? » → validation extension/type, à renforcer (magic-bytes, SVG).

---

## 11. Quick wins (aujourd'hui, < 2 h)

- [ ] Déplacer `AdminPassword` / `AdminEmail` vers `appsettings` ou user-secrets.
- [ ] Entourer `DbSeeder.SeedAsync` d'un `if (app.Environment.IsDevelopment())`.
- [ ] Supprimer `temp.txt` et `test.txt` du dépôt.
- [ ] Corriger la section « Limites actuelles » du README (l'admin existe).
- [ ] Ajouter `UseStatusCodePagesWithReExecute("/Home/Error")`.
- [ ] Extraire les clés TempData en constantes.
- [ ] Restituer le stock lors d'une annulation de commande.

---

*Audit réalisé sur le code source, sans exécution de l'application. Build vérifié : 0 avertissement, 0 erreur.*
