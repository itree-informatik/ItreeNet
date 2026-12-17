# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

Interne Webanwendung der itree GmbH für Zeiterfassung, Kunden- und Mitarbeiterverwaltung. **Blazor Server** (.NET 11) mit MudBlazor/ItreeMud, PostgreSQL und Azure-AD-Login.

**Achtung — weicht vom Muster der Schwesterprojekte ab** (siehe `C:\repos\CLAUDE.md`): kein ItreeBlazor-Framework, kein Telerik, kein WASM, keine 5-Projekt-Struktur. Ein einziges Projekt (`src/ItreeNet/ItreeNet.csproj`), Solution im `.slnx`-Format (XML — keine Text-Manipulation, `dotnet sln`/`XDocument` verwenden), alles läuft serverseitig über SignalR — keine separate Web-API (einziger Controller: `LoginController`).

## Befehle

```bash
dotnet build src/ItreeNet.slnx
dotnet run --project src/ItreeNet/ItreeNet.csproj

# Docker (build-args für NuGet-Token + Lizenzkeys nötig, siehe .github/workflows/build.yml)
docker build -f src/Dockerfile -t itreenet src/
```

**Es gibt kein Testprojekt** — keine Tests in diesem Repo.

**NuGet:** `src/nuget.config` enthält nur nuget.org. Das Paket `ItreeMud` kommt vom GitHub-Packages-Feed `itree-informatik` — die CI fügt ihn per `dotnet nuget add source` hinzu; lokal muss er in der globalen NuGet-Konfiguration vorhanden sein.

**Start-Voraussetzungen:** User Secrets mit `ConnectionStrings:APP` (PostgreSQL), `AzureAd`, `Bosses`, `File:Store` und `LicenseKeys:GemBox` (für die Dokumenterzeugung im `DokumentService`). Beispielstruktur der `secrets.json` steht im README.

## Architektur

### Vertical Slice pro Feature

Alles liegt in einem Projekt; pro Feature existiert diese Kette:

```
Data/Models/DB/T{Name}.cs        EF-Entity (T-Präfix, DB-first, kein EF-Migrations)
Data/Models/{Name}.cs            Domain-Model (ohne Präfix)
Data/Extensions/Mappings.cs      handgeschriebene Mappings: ToModel()/ToEntity() je Entity (kein AutoMapper)
Data/Validators/{Name}Validator.cs   FluentValidation
Interfaces/I{Name}Service.cs  →  Services/{Name}Service.cs
Program.cs                       manuelle Scoped-Registrierung jedes Services
```

Es gibt **kein** generisches `BaseActionService`/`BaseActionController`-Muster wie in den Schwesterprojekten — Services sind handgeschrieben.

### Datenbank

- `ZeiterfassungContext` (`Data/Models/DB/zeiterfassungContext.cs`) ist DB-first gescaffoldet; Schemaänderungen erfolgen direkt in der Datenbank, es gibt keine Migrationsskripte im Repo.
- Zugriff **immer** über `IDbContextFactory<ZeiterfassungContext>`: `await using var context = await _dbFactory.CreateDbContextAsync();` — kurzlebige Kontexte pro Operation (Blazor-Server-Muster).
- **Alle über EF laufenden DB-Objekte sind kleingeschrieben**: `OnModelCreating` zieht Schema, Tabellen, Spalten, Keys und Indizes per `ToLower()` runter (`zeiterfassungContext.cs:67`). Die Entity heisst `TKunde` mit `[Table("T_Kunde")]`, in der Datenbank steht aber `dbo.t_kunde` mit den Spalten `id`, `aktiv`, `kundeid`. Handgeschriebenes SQL deshalb durchgehend klein und **ohne** doppelte Anführungszeichen schreiben — `"Aktiv"` findet die Spalte nicht.
- Serilog loggt in die Tabelle `TLog` derselben PostgreSQL-Datenbank (Schema `dbo`).

### Auth & Berechtigungen

- Azure AD via Microsoft.Identity.Web (OIDC) + Microsoft Graph.
- `Middleware/UserInfoClaims.cs` (`IClaimsTransformation`) mappt die Azure-`uid` auf `TMitarbeiter.AzureId` und setzt den `IsIntern`-Claim; darauf basiert die Policy `internPolicy`.
- Alle internen Seiten liegen unter der Route `/intern/...`. Dashboard und Zeiterfassung tragen bewusst nur `[Authorize]` — externe Mitarbeitende (Intern=false) erfassen dort ihre Zeiten. Stammdaten/Reports/Settings tragen zusätzlich `Policy = "internPolicy"`. Firmenweite Daten auf gemischt zugänglichen Seiten serverseitig via `UserService.CurrentUser.IsIntern` prüfen (Muster: `EnsureIntern()` im DashboardService).
- Feingranulare Checks passieren **in den Services** über `UserService.CurrentUser` (`Benutzer` mit `IsAdmin`, `IsIntern`, `MitarbeiterId`). Admin = Azure-ID in `Globals.BossList` (aus Config-Sektion `Bosses`).
- Statischer globaler Zustand in `Data/Extensions/Globals.cs` (`BossList`, `FileStorePath`, `Tagesarbeitszeiten`).
- **Tagesarbeitszeit** (Stunden pro Arbeitstag bei 100 %) kommt aus der Liste `Tagesarbeitszeit` in `appsettings.json` (`GueltigAb` = Monatserster, `Stunden`), abgefragt über `Globals.GetTagesarbeitszeit(datum)`. Die frühere Tabelle `t_arbeitszeit` wird nicht mehr verwendet.

### UI & Übersetzungen

- MudBlazor plus hauseigenes NuGet-Paket **ItreeMud** (`ItreeFormWindow`, `ItreeButtonGroup`, `ItreeFormDropdown`, `ITranslationProvider`, `LanguageService`, …). Formulare/Dialoge werden bevorzugt mit diesen Itree*-Komponenten gebaut.
- Übersetzungen sind **hartkodiert** im Dictionary in `Data/Extensions/ItreeNetTranslationProvider.cs` (SCREAMING_SNAKE_CASE-Keys, nur Deutsch) — nicht datenbankgetrieben wie in den Schwesterprojekten. Neue UI-Texte dort ergänzen.

### Hintergrundarbeit

`IBackgroundTaskQueue` + `BackgroundQueueHostedService` für asynchrone Jobs (z. B. Azure-DevOps-Pipeline-Statusabfragen über die `Pipelines`-Konfiguration mit PAT).

## Fachliche Invarianten (sehen wie Bugs aus, sind gewollt)

- **Monatsabschluss** (`BuchungsService.CreateMonatsAbschluss`): rechnet ab dem gewählten Monat immer bis zum Vormonat durch — Salden werden lückenlos fortgeschrieben, die UI dokumentiert das.
- **Pensumswechsel** (`TFerienArbeitspensum.GueltigAb`): erfolgen organisatorisch immer zum Monatsersten; die Monatsberechnung lädt das Pensum deshalb bewusst nur am Monatsanfang.
- **`TVorgang.AnzahlStunden`** = geschätztes Stundenbudget. Projekte ohne jedes Budget fehlen absichtlich in der Dashboard-Auslastung; Positionen ohne Schätzung fließen aber in die Prozentrechnung ein.
- **Deaktivierung kaskadiert nach unten** (`KundenService`/`ProjektService`, Save- **und** Delete-Pfad): Kunde inaktiv → alle Projekte und Aktivitäten inaktiv; Projekt inaktiv → alle Aktivitäten inaktiv. Ausgelöst wird das nur beim Übergang aktiv → inaktiv, nie in der Gegenrichtung — ein reaktivierter Kunde lässt seine Projekte bewusst inaktiv. **Der interne Kunde (`TKunde.Intern`) ist ausgenommen**, an ihm hängen die Ferien- und Gleitzeit-Aktivitäten (`TVorgang.Ferien`/`.Gleitzeit`), die bebuchbar bleiben müssen.
- **PostgreSQL nutzt bewusst das Schema `dbo`** (`HasDefaultSchema("dbo")` im Context, Serilog loggt nach `dbo.T_Log`) — kein SQL-Server-Relikt.

## CI/CD

`.github/workflows/build.yml`, vier Stufen: Versioning (`MAJOR`/`MINOR` in `build.yml`, aktuell 1.2; Patch aus `release-1.2.*`-Git-Tags) → Build → Publish (nur main: Docker → Azure Container Registry, SBOM via CycloneDX/syft → Dependency-Track, Release-Tag) → Deploy (Neustart der Azure Web App `itree-website`).
