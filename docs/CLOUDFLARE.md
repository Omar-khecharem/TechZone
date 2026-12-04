# Configuration Cloudflare Workers AI

TechZoneMagic utilise Cloudflare Workers AI uniquement pour rédiger les explications des produits sélectionnés par le serveur. La sélection des produits reste déterministe et ne dépend pas du modèle.

## 1. Récupérer les informations dans Cloudflare

### Account ID

1. Connectez-vous à `https://dash.cloudflare.com`.
2. Ouvrez **Workers & Pages**.
3. L’identifiant de compte apparaît dans la vue d’ensemble ou dans l’URL du tableau de bord.
4. Copiez-le dans `CLOUDFLARE_ACCOUNT_ID`.

### API Token

1. Ouvrez votre profil Cloudflare.
2. Allez dans **API Tokens**.
3. Créez un token limité à votre compte.
4. Donnez-lui la permission **Workers AI** nécessaire en lecture.
5. Copiez la valeur dans `CLOUDFLARE_API_TOKEN`.

Le token ne doit jamais être commité, affiché dans les logs, envoyé au navigateur ou placé dans une vue.

### Modèle

1. Consultez le catalogue des modèles Workers AI : `https://developers.cloudflare.com/workers-ai/models/`.
2. Choisissez le modèle adapté à votre compte et à votre usage.
3. Copiez son identifiant exact.
4. Renseignez `CLOUDFLARE_AI_MODEL`.

Aucun modèle n’est imposé par le code. La valeur est lue depuis la configuration.

## 2. Remplir le fichier `.env`

Le fichier `.env` se trouve à la racine du projet :

```env
CLOUDFLARE_ACCOUNT_ID=
CLOUDFLARE_API_TOKEN=
CLOUDFLARE_AI_MODEL=
CLOUDFLARE_AI_BASE_URL=https://api.cloudflare.com/client/v4
```

Renseignez les trois premières valeurs. L’URL de base reste normalement inchangée.

Le fichier `.env` est ignoré par Git. Le fichier `.env.example` est versionné et ne contient que des valeurs d’exemple.

## 3. Activer Cloudflare Workers AI

L’intégration est désactivée par défaut dans `appsettings.json` :

```json
"CloudflareAi": {
  "Enabled": false,
  "BaseUrl": "https://api.cloudflare.com/client/v4",
  "TimeoutSeconds": 10
}
```

Pour l’activer, définissez `CloudflareAi__Enabled=true` dans l’environnement, ou ajoutez cette ligne dans `.env` :

```env
CloudflareAi__Enabled=true
```

Les variables d’environnement .NET classiques sont également acceptées :

```text
CloudflareAi__AccountId
CloudflareAi__ApiToken
CloudflareAi__Model
CloudflareAi__BaseUrl
CloudflareAi__TimeoutSeconds
CloudflareAi__Enabled
```

Les variables d’environnement déjà présentes ont priorité sur le fichier `.env`.

## 4. Validation au démarrage

Lorsque `CloudflareAi:Enabled` vaut `true`, l’application vérifie au démarrage :

- `AccountId` non vide ;
- `ApiToken` non vide et sans caractère de contrôle ;
- `Model` non vide et compatible avec un chemin d’URL ;
- `BaseUrl` absolue et en HTTPS ;
- `TimeoutSeconds` compris entre 1 et 120.

Si une valeur manque, l’application s’arrête avec un message de configuration explicite. Aucun secret n’est affiché.

Au démarrage, seuls des indicateurs non sensibles sont journalisés : activation, présence du compte, présence du token, modèle et URL de base.

## 5. Client HTTP

Le client centralisé appelle :

```text
POST {BaseUrl}/accounts/{AccountId}/ai/run/{Model}
```

Il construit la requête, ajoute `Authorization: Bearer`, sérialise le JSON, applique le timeout et normalise les erreurs. Les controllers ne doivent jamais appeler Cloudflare directement.

Le client accepte soit `prompt`, soit `messages`, selon le format attendu par le modèle choisi. Les formats de réponse courants sont reconnus : `result.response`, `result.text`, `result.generated_text`, `result.choices[].message.content`, `result` sous forme de chaîne et `response`. Le format exact doit être confirmé avec le modèle réellement sélectionné.

## 6. Lancer le projet

```powershell
dotnet restore
dotnet run
```

Si l’IA est désactivée, l’application démarre et TechZoneMagic pourra utiliser son fallback. Si l’IA est activée, les valeurs Cloudflare doivent être renseignées avant le démarrage.

## 7. Configuration en production

Ne déployez pas le fichier `.env`. Configurez les variables directement dans l’environnement d’hébergement :

```text
CLOUDFLARE_ACCOUNT_ID=...
CLOUDFLARE_API_TOKEN=...
CLOUDFLARE_AI_MODEL=...
CLOUDFLARE_AI_BASE_URL=https://api.cloudflare.com/client/v4
CloudflareAi__Enabled=true
```

Utilisez le gestionnaire de secrets de la plateforme d’hébergement. Redémarrez l’application après modification des variables.

## 8. Vérification

- `.env` ne doit pas apparaître dans `git status`.
- `.env.example` doit rester versionnable.
- Aucun token ne doit apparaître dans les logs, les vues, le JavaScript ou les réponses HTTP.
- En cas d’erreur de configuration, le message indique quelle clé manque sans afficher sa valeur.

Tests automatisés du client :

```powershell
dotnet test TechZone.Tests/TechZone.Tests.csproj
```
