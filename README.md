# JHT Stay - Application de réservation d'hôtel

Projet de mini-projet .NET (2026-2027) : gestion des réservations d'un hôtel.

## Structure de la solution

| Projet | Rôle |
|---|---|
| `JHTStay.Data` | Entités, `DbContext` EF Core, services métier (disponibilités, prix, paiements, PDF, CSV) |
| `JHTStay.BackOffice` | Back-office desktop WPF, réservé aux employés (rôles Admin et Receptionist) |
| `JHTStay.Web` | Front-office web ASP.NET Core MVC pour les clients |

## Prérequis

- Windows 10/11
- .NET SDK (version compatible avec le projet, vérifiez avec `dotnet --version`)
- SQL Server Express avec l'instance `SQLEXPRESS`

## Configuration

La chaîne de connexion se trouve dans `JHTStay.Web\appsettings.json` et `JHTStay.BackOffice\appsettings.json` :

```json
"ConnectionStrings": {
  "Default": "Server=localhost\\SQLEXPRESS;Database=JHTStayDb;Trusted_Connection=True;TrustServerCertificate=True"
}
```

Adaptez le nom du serveur si votre instance est différente.

## Installation

Depuis la racine du dépôt :

```powershell
dotnet restore
dotnet ef database update --project JHTStay.Data --startup-project JHTStay.Web
```

La commande `database update` crée la base `JHTStayDb` à partir des migrations.

## Lancer l'application

Back-office (premier démarrage : création du compte administrateur) :

```powershell
dotnet run --project JHTStay.BackOffice
```

Site web (adresse affichée dans le terminal, par exemple http://localhost:5032) :

```powershell
dotnet run --project JHTStay.Web
```

## Fonctionnalités

**Back-office** : connexion employé, types de chambres, chambres, clients (avec import/export CSV), réservations, paiements, gestion des employés (Admin), bon de réservation PDF avec QR code, journaux dans le dossier `logs`.

**Site web** : création de compte et connexion client, recherche de chambres disponibles, réservation en ligne, « Mes réservations » avec téléchargement du bon PDF.

## Limites connues

- Envoi d'emails de confirmation : code partiel, non configuré.
- Alertes, tableaux de bord, export Excel : non réalisés.
- Une réservation simultanée sur la même chambre peut passer deux fois en cas de concurrence extrême (voir le rapport).
