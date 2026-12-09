# BudgetTracker

Eine .NET-Konsolenanwendung zum Erfassen, Verwalten und Auswerten von Einnahmen und Ausgaben mit täglicher JSON-Speicherung und ereignisbasierter Protokollierung.

## Projektstruktur

```text
BudgetTracker/
├── BudgetTracker.csproj
├── Program.cs
├── README.md
├── Models/
│   ├── Transaction.cs
│   └── TransactionType.cs
├── Events/
│   └── TransactionAddedEventArgs.cs
├── Services/
│   ├── StorageService.cs
│   ├── TransactionService.cs
│   └── LoggerService.cs
├── data/          # Wird beim ersten Start automatisch angelegt
└── logs/          # Wird beim ersten Start automatisch angelegt
```

## Voraussetzungen

- .NET SDK 10.0 (oder kompatibles .NET SDK)

## Bauen und Ausführen

Im Ordner `BudgetTracker/` ausführen:

```bash
dotnet build
dotnet run
```

Alternativ vom übergeordneten Verzeichnis aus:

```bash
dotnet build BudgetTracker/BudgetTracker.csproj
dotnet run --project BudgetTracker
```

> **Hinweis (Windows mit benutzerlokalem SDK):** Falls `dotnet` im System-`PATH` kein SDK findet, stattdessen `& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project BudgetTracker` verwenden.

## Menüoptionen

Nach dem Start erscheint das interaktive Hauptmenü:

1. **Transaktion hinzufügen**
   - Fragt Typ (`Income` oder `Expense`, Groß-/Kleinschreibung egal), Beschreibung und positiven Betrag ab.
   - Vergibt automatisch eine eindeutige `Id` (GUID) und den aktuellen Zeitstempel (`DateTimeOffset.Now`).
   - Speichert die Transaktion in `data/yyyy-MM-dd.json` (JSON-Array) und protokolliert sie über das `TransactionAdded`-Event in `logs/transactions.log`.

2. **Transaktion entfernen**
   - Fragt eine Transaktions-ID (GUID) ab (leere Eingabe bricht ab).
   - Durchsucht alle JSON-Dateien in `data/`, entfernt die passende Transaktion und speichert die Datei neu.
   - Informiert darüber, falls keine Transaktion mit dieser ID existiert.

3. **Bericht anzeigen**
   - Fragt Startdatum und Enddatum im Format `yyyy-MM-dd` ab sowie optional einen Typ-Filter (`Income`, `Expense` oder leer für alle).
   - Lädt nur die Tagesdateien im gewählten Zeitraum, gibt alle passenden Transaktionen aus und berechnet **Gesamteinnahmen**, **Gesamtausgaben** und **Saldo**.

4. **Beenden**
   - Beendet die Anwendung sauber.

## Datenspeicherung & Logs

- **Tagesdateien:** `data/yyyy-MM-dd.json` (z. B. `data/2026-03-14.json`), Enums werden als Text (`"Income"`, `"Expense"`) gespeichert.
- **Protokolldatei:** `logs/transactions.log` – jede neu hinzugefügte Transaktion wird als eigene Zeile angehängt.
