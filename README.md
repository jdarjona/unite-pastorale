# Unidad Pastoral

Site web pour une unité pastorale composée de cinq paroisses : photos, actualités, événements, documents et calendrier par paroisse.

## Architecture

- **React + Vite** (`src/web`) : site public et panneau `/admin`.
- **ASP.NET Core 9** (`src/UnidadPastoral.Api`) : API REST, authentification JWT et fichiers envoyés.
- **PostgreSQL sur Neon** : base de données de l’API, utilisée en développement comme en production.

Le résumé des choix techniques et fonctionnels est dans [DECISIONES.md](./DECISIONES.md).

Les paroisses d’exemple sont chargées dans `src/UnidadPastoral.Api/Data/DbSeeder.cs`. C’est l’emplacement idéal pour les premières modifications : noms réels, adresses et horaires des messes.

## Exécution du projet

Vous devez disposer du [.NET 9 SDK](https://dotnet.microsoft.com/download) et de [Node.js LTS](https://nodejs.org/).

### Démarrage en un clic dans VS Code

Après la configuration initiale ci-dessous, ouvrez la palette de commandes (`Ctrl+Shift+P`), choisissez **Tasks: Run Task**, puis sélectionnez l’une de ces tâches :

- **Unidad Pastoral: Back-end** — démarre l’API sur `http://localhost:5214`.
- **Unidad Pastoral: Front-end** — démarre le site sur `http://localhost:5173`.
- **Unidad Pastoral: Back-end + front-end** — démarre les deux en parallèle.

Les tâches ouvrent les terminaux intégrés de VS Code et restent actifs jusqu’à leur arrêt (`Ctrl+C`). Une tâche ne configure pas les services à votre place : effectuez une seule fois les étapes de configuration de Neon, des User Secrets et de `src/web/.env.local` ci-dessous. Pour le front-end, installez aussi les dépendances une fois avec `npm install` dans `src/web`.

Terminal 1 — API, depuis la racine du dépôt :

```powershell
& "$env:APPDATA\npm\neon.cmd" checkout development --no-env-pull
& "$env:APPDATA\npm\neon.cmd" env pull --service postgres --service object-storage --file .env.development.local
dotnet user-secrets set "NEON_BRANCH" "development" --project src/UnidadPastoral.Api
dotnet user-secrets set "DATABASE_URL" "<valeur DATABASE_URL de .env.development.local>" --project src/UnidadPastoral.Api
dotnet user-secrets set "DATABASE_URL_UNPOOLED" "<valeur DATABASE_URL_UNPOOLED de .env.development.local>" --project src/UnidadPastoral.Api
dotnet user-secrets set "AWS_ACCESS_KEY_ID" "<valeur AWS_ACCESS_KEY_ID de .env.development.local>" --project src/UnidadPastoral.Api
dotnet user-secrets set "AWS_SECRET_ACCESS_KEY" "<valeur AWS_SECRET_ACCESS_KEY de .env.development.local>" --project src/UnidadPastoral.Api
dotnet user-secrets set "AWS_ENDPOINT_URL_S3" "<valeur AWS_ENDPOINT_URL_S3 de .env.development.local>" --project src/UnidadPastoral.Api
dotnet user-secrets set "AWS_REGION" "<valeur AWS_REGION de .env.development.local>" --project src/UnidadPastoral.Api
dotnet user-secrets set "Auth0:Domain" "<valeur VITE_AUTH0_DOMAIN de src/web/.env.local>" --project src/UnidadPastoral.Api
dotnet user-secrets set "Auth0:Audience" "<valeur VITE_AUTH0_AUDIENCE de src/web/.env.local>" --project src/UnidadPastoral.Api
Remove-Item -LiteralPath .env.development.local
dotnet run --project src/UnidadPastoral.Api --launch-profile http
```

La branche Neon `development` est une branche isolée de `production` : les migrations, modifications de données et fichiers envoyés depuis l’ordinateur restent sur `development`. Le fichier `.env.development.local`, ignoré par Git, reçoit uniquement les connexions et les identifiants de cette branche. L’API prend les paramètres Auth0 dans les User Secrets. Elle ne lit pas le `.env.local` à la racine, qui peut contenir des identifiants d’une autre branche.

Le projet est déjà configuré pour les User Secrets .NET. Exécutez `neon env pull` et les commandes `dotnet user-secrets set` une seule fois, puis répétez-les si les identifiants changent. Supprimez le fichier d’environnement temporaire après la copie. Les secrets restent sur cet ordinateur et ne sont pas ajoutés à Git. L’API refuse de démarrer en environnement `Development` si `NEON_BRANCH` est absent ou vaut `production`. Elle applique les migrations au démarrage avec `DATABASE_URL_UNPOOLED`. Ne définissez pas `Demo__ImportSnapshot=true` sur cette branche déjà peuplée.

L’API est accessible à l’adresse `http://localhost:5214`.

Terminal 2 — site web :

```powershell
cd src/web
npm install
npm run dev
```

Ouvrez `http://localhost:5173`.

Panneau de publication : `/admin`. Auth0 vérifie l’identité et attribue le rôle global SuperAdmin ; Neon conserve l’état des comptes éditeurs et les paroisses autorisées aux gestionnaires. L’onglet « Utilisateurs », visible uniquement pour les SuperAdmins, permet de rechercher les comptes, approuver ou suspendre les gestionnaires et leur attribuer une ou plusieurs paroisses. Après sa première connexion, un nouvel utilisateur sans permission SuperAdmin apparaît avec l’état « en attente ». Les gestionnaires ne voient et ne modifient que le contenu de leurs paroisses ; l’API vérifie également ces droits côté serveur.

Pour attribuer le premier rôle SuperAdmin, configurez l’API Auth0 comme décrit dans la section d’authentification ci-dessous, puis attribuez le rôle Auth0 `SuperAdmin` au compte Google choisi. Déconnectez-vous puis reconnectez-vous à `/admin` pour obtenir un nouveau jeton d’accès. L’application reconnaît la permission signée par Auth0 et active automatiquement le compte. Pour retirer l’accès global, retirez ce rôle dans Auth0 ; les rôles globaux ne sont pas modifiables depuis l’interface de l’application.

Pour la première configuration, copiez `src/web/.env.example` vers `src/web/.env.local`, puis renseignez `VITE_AUTH0_DOMAIN`, `VITE_AUTH0_CLIENT_ID` et `VITE_AUTH0_AUDIENCE`. Dans le Dashboard Auth0, autorisez `http://localhost:5173` dans **Allowed Callback URLs**, **Allowed Logout URLs** et **Allowed Web Origins**. L’identifiant d’API doit correspondre à `VITE_AUTH0_AUDIENCE` et `Auth0__Audience`. Le fichier `.env.local` est ignoré par Git ; ne publiez jamais de secrets ni d’URL de connexion.

Vite redirige `/api` et `/uploads` vers l’API, afin que les photos et les documents soient visibles depuis la même origine.

## Publier une démonstration gratuitement

Le site peut être hébergé sur Vercel et l’API sur Render. Il n’est pas nécessaire d’acheter un domaine : les deux plateformes fournissent une URL publique.

### Base de données sur Neon

1. Créez un projet PostgreSQL dans la [console Neon](https://console.neon.tech/). La base de données et son rôle sont créés avec le projet.
2. Dans le tableau de bord du projet, ouvrez **Connect** et récupérez les deux chaînes de connexion :
   - La chaîne **pooled** (hôte contenant `-pooler`) pour `DATABASE_URL`, utilisée par l’API pour ses requêtes.
   - La chaîne **directe** (hôte sans `-pooler`) pour `DATABASE_URL_UNPOOLED`, utilisée pour les migrations.
3. Dans Render, ajoutez ces deux valeurs comme variables d’environnement. Ne publiez pas les chaînes de connexion dans le dépôt : elles contiennent les identifiants de la base.

Au démarrage, l’API applique automatiquement les migrations PostgreSQL en attente avec la connexion directe, puis crée les données initiales si nécessaire. Aucune commande SQL manuelle n’est requise pour initialiser le schéma.

### Authentification Auth0 pour la publication

Le site public reste accessible sans connexion. Auth0 protège le panneau de publication et les opérations d’écriture de l’API.

1. Dans le [Dashboard Auth0](https://manage.auth0.com/), créez une application **Single Page Application** et une API. Choisissez un identifiant d’API, par exemple `https://unidad-pastoral-api`, avec l’algorithme de signature `RS256`.
2. Dans les paramètres de l’API, activez **Enable RBAC** et **Add Permissions in the Access Token**. Ajoutez la permission `manage:publisher-accounts`.
3. Créez le rôle Auth0 `SuperAdmin`, accordez-lui la permission `manage:publisher-accounts`, puis attribuez ce rôle uniquement aux comptes qui doivent avoir les droits globaux. L’API reconnaît le SuperAdmin à partir de la permission présente dans le jeton d’accès signé par Auth0. Les gestionnaires de paroisse ne nécessitent pas de rôle Auth0 : ils sont approuvés et affectés à des paroisses dans l’application.
4. Autorisez l’application SPA à accéder à l’API. Si **Within user-delegated access** est réglé sur **Per-app authorization**, ajoutez la SPA aux applications autorisées ; sinon Auth0 peut renvoyer `Client is not authorized to access resource server`.
5. Dans les paramètres de l’application Auth0, autorisez les URL de retour `http://localhost:5173` et `https://<domaine-vercel>` (sans chemin). Ajoutez ces mêmes origines dans **Allowed Logout URLs** et **Allowed Web Origins**. Le SDK revient à la racine du site puis restaure `/admin`.
6. Configurez les variables ci-dessous dans Vercel et Render. Le **Domain** est le domaine du tenant Auth0 ; l’**Audience** est l’identifiant de l’API. Le Client ID est public. Aucun client secret Auth0 ne doit être ajouté au site web.

### Photos et documents envoyés

En production, les photos et documents envoyés depuis le panneau d’administration sont stockés dans **Neon Object Storage**, dans un bucket nommé `assets`. Ce stockage doit être configuré sur la même branche Neon que la base de données :

1. Dans la console Neon, ouvrez le projet et la branche utilisés par l’API, puis créez le bucket `assets`.
2. Créez des identifiants de stockage avec les autorisations de lecture et d’écriture. Récupérez le point de terminaison S3 et la région de cette branche.
3. Dans les variables d’environnement Render, renseignez `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY`, `AWS_ENDPOINT_URL_S3` et `AWS_REGION` avec ces valeurs. Elles figurent dans le tableau de la section suivante. Gardez ces identifiants secrets et ne les ajoutez pas au dépôt.
4. Configurez le stockage avant le premier déploiement ou avant l’importation initiale avec `Demo__ImportSnapshot=true` : les fichiers de l’instantané sont alors copiés dans le bucket `assets`.

L’API enregistre les fichiers dans le bucket et les sert via les chemins `/uploads/...` ; le navigateur n’accède pas directement au bucket. En développement local, si les variables S3 ne sont pas définies, les fichiers sont enregistrés dans le dossier local `uploads/`. Ne vous fiez pas à ce stockage local pour les fichiers de production.

### API sur Render

1. Ouvrez le [tableau de bord Render](https://dashboard.render.com/) et créez un **Web Service** connecté au dépôt `jdarjona/unidad-pastoral`.
2. Sélectionnez **Docker** comme environnement et choisissez le plan **Free**. Le `Dockerfile` se trouve à la racine du dépôt.
3. Avant le déploiement, ajoutez les variables suivantes dans **Environment** :

| Variable | Valeur |
| --- | --- |
| `Auth0__Domain` | Domaine du tenant Auth0, par exemple `mon-tenant.eu.auth0.com` |
| `Auth0__Audience` | Identifiant de l’API Auth0, par exemple `https://unidad-pastoral-api` |
| `Cors__AllowedOrigins` | URL Vercel, par exemple `https://unidad-pastoral.vercel.app` |
| `DATABASE_URL` | Chaîne de connexion Neon avec pool pour les requêtes de l’API |
| `DATABASE_URL_UNPOOLED` | Chaîne de connexion directe Neon pour appliquer les migrations |
| `AWS_ACCESS_KEY_ID` | Identifiant de stockage d’objets généré par Neon |
| `AWS_SECRET_ACCESS_KEY` | Secret de stockage d’objets généré par Neon |
| `AWS_ENDPOINT_URL_S3` | Point d’accès S3 généré par Neon |
| `AWS_REGION` | Région du projet Neon, par exemple `eu-central-1` |
| `Demo__ImportSnapshot` | Définissez `true` pour la première importation, puis `false` après avoir vérifié les données |

4. Lancez le déploiement, puis copiez l’URL attribuée par Render à l’API, par exemple `https://unidad-pastoral-api.onrender.com`.

Au démarrage, l’API applique `InitialPostgres`. Avec `Demo__ImportSnapshot=true`, si la base PostgreSQL est vide, elle importe les paroisses, publications, événements, albums, photos et activités pastorales, puis copie les fichiers dans le bucket `assets`. Les utilisateurs et les hachages ne sont pas importés : l’identité et le rôle SuperAdmin sont gérés dans Auth0 ; l’état des comptes et les affectations aux paroisses sont conservés dans Neon. Vérifiez le site, puis désactivez l’option.

### Site web sur Vercel

1. Ouvrez [Vercel](https://vercel.com/new) et importez le même dépôt.
2. Configurez **Root Directory** sur `src/web`. La commande de compilation est `npm run build` et le dossier de sortie est `dist`.
3. Ajoutez cette variable d’environnement :

| Variable | Valeur |
| --- | --- |
| `VITE_API_URL` | URL de l’API sur Render, sans barre oblique finale |
| `VITE_AUTH0_DOMAIN` | Domaine du tenant Auth0 |
| `VITE_AUTH0_CLIENT_ID` | Client ID de l’application Single Page Application |
| `VITE_AUTH0_AUDIENCE` | Identifiant de l’API Auth0 |

4. Lancez le déploiement. Si Vercel attribue une URL différente de celle indiquée dans `Cors__AllowedOrigins`, mettez cette variable à jour dans Render puis redémarrez l’API.

### Limites de la démonstration gratuite

- Render peut suspendre l’API après 15 minutes sans visite ; la première requête suivante peut prendre environ une minute.
- `Demo__ImportSnapshot=true` importe `src/UnidadPastoral.Api/demo-data/snapshot.json` et les fichiers associés une seule fois, uniquement si la base Neon est vide. Après vérification, remettez l’option à `false`. Les données restent dans Neon après le redémarrage de Render.
- L’instantané ne remplace pas une base déjà remplie. Pour changer le contenu initial, modifiez les données depuis le panneau ou utilisez une nouvelle branche Neon vide avant l’importation.
- Le plan Hobby de Vercel est destiné aux projets personnels et non commerciaux. Consultez ses conditions pour un site institutionnel ; vous pouvez aussi héberger le site statique sur Render.

## GitHub

Dépôt GitHub : [jdarjona/unidad-pastoral](https://github.com/jdarjona/unidad-pastoral).

La configuration distante `origin` pointe déjà vers ce dépôt. Pour envoyer les modifications ultérieures vers la branche `master` :

```powershell
cd C:\Users\jdarj\source\repos\unidad-pastoral
git add .
git commit -m "Description de la modification"
git push origin master
```
