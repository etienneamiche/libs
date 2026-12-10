# MarbleStudio.Migrator

Exécutable de migration commun des apps de l'écosystème services. Il applique sur une base PostgreSQL, dans l'ordre, les scripts SQL d'un dossier, avec [DbUp](https://dbup.readthedocs.io/). Il est publié en image : `ghcr.io/etienneamiche/marblestudio-migrator:<version>`.

## Scripts

- Un fichier par migration, **`NNNN.<issue>.<slug>.sql`** : numéro sur 4 chiffres, numéro d'issue, slug en kebab-case minuscule. Par exemple `0042.123.add-invoice-status.sql`.
- Les scripts s'appliquent dans l'ordre des numéros, **chacun dans sa propre transaction** : un script qui échoue n'est pas appliqué à moitié, et les suivants ne s'appliquent pas. Conséquence : pas de `CREATE INDEX CONCURRENTLY`.
- Un script appliqué est noté dans la table `public.schema_versions` et ne s'applique plus jamais : une correction est un nouveau script.
- Les variables de DbUp sont désactivées : un script s'exécute tel qu'il est écrit, `$...$` compris.
- Le dossier est vérifié avant toute connexion : un nom hors convention, un numéro en double, un script vide ou qui n'est pas en UTF-8 arrête tout. Les fichiers qui ne finissent pas par `.sql` sont ignorés.

## Configuration

| Variable | Rôle |
|---|---|
| `MIGRATOR_CONNECTION_STRING` | Chaîne de connexion Npgsql. Obligatoire, jamais affichée. |
| `MIGRATOR_SCRIPTS` | Dossier des scripts. `/migrations` dans l'image. |
| `MIGRATOR_ENSURE_DATABASE` | `true` crée la base si elle n'existe pas : pour la base locale seulement. `false` par défaut. |

La chaîne de connexion est lue comme Npgsql la lira avant toute connexion : une chaîne mal formée arrête tout, sans être citée.

Codes de sortie : `0` base à jour, `1` migration échouée (connexion ou script), `2` configuration ou scripts invalides (dossier illisible compris).

Le journal s'écrit sur la sortie standard, un objet JSON par ligne : `{"level": "info", "message": "..."}`. Une erreur s'y réduit à son message (sa première ligne), sans trace .NET.

## Image d'une app

L'image de migration d'une app part de cette image et y copie ses scripts :

```dockerfile
FROM ghcr.io/etienneamiche/marblestudio-migrator:0.1.0
COPY backend/db/migrations/ /migrations/
```

L'image tourne sans droits root.

## Tests

`dotnet test --solution MarbleStudio.slnx`, dans `dotnet/`. Les tests qui migrent une vraie base demandent un PostgreSQL local, donné par `MIGRATOR_TEST_CONNECTION_STRING` (un utilisateur qui peut créer des bases) ; sans cette variable, ils sont ignorés. Chaque test crée sa base jetable et la supprime.

```powershell
docker run --detach --name migrator-test --publish 127.0.0.1:55432:5432 --env POSTGRES_HOST_AUTH_METHOD=trust postgres:18-alpine
$env:MIGRATOR_TEST_CONNECTION_STRING = 'Host=127.0.0.1;Port=55432;Username=postgres'
dotnet test --solution MarbleStudio.slnx
docker rm --force migrator-test
```
