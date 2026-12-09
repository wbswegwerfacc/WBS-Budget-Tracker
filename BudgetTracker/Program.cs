using System.Globalization;
using System.Text.Json;
using BudgetTracker.Models;
using BudgetTracker.Services;

const string DataDirectory = "data";
const string LogsDirectory = "logs";

Console.OutputEncoding = System.Text.Encoding.UTF8;

try
{
    Directory.CreateDirectory(DataDirectory);
    Directory.CreateDirectory(LogsDirectory);
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
    Console.WriteLine($"Fehler beim Anlegen der Verzeichnisse '{DataDirectory}'/'{LogsDirectory}': {ex.Message}");
    return;
}

var storageService = new StorageService(DataDirectory);
var transactionService = new TransactionService(storageService);
_ = new LoggerService(transactionService, LogsDirectory);

transactionService.TransactionAdded += (_, e) =>
{
    Console.WriteLine($"Transaktion gespeichert (ID: {e.Transaction.Id}).");
};

bool running = true;

while (running)
{
    PrintMenu();
    Console.Write("Auswahl: ");
    string? choice = Console.ReadLine();

    if (choice is null)
    {
        break;
    }

    Console.WriteLine();

    try
    {
        switch (choice.Trim())
        {
            case "1":
                HandleAddTransaction(transactionService);
                break;
            case "2":
                HandleRemoveTransaction(transactionService);
                break;
            case "3":
                HandleReport(transactionService);
                break;
            case "4":
                running = false;
                Console.WriteLine("Programm wird beendet. Auf Wiedersehen!");
                break;
            default:
                Console.WriteLine("Ungültige Auswahl. Bitte gib eine Zahl zwischen 1 und 4 ein.");
                break;
        }
    }
    catch (StorageException ex)
    {
        Console.WriteLine($"Speicherfehler: {ex.Message}");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"Ungültige Eingabe: {ex.Message}");
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
    {
        Console.WriteLine($"Datei-/JSON-Fehler: {ex.Message}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Ein unerwarteter Fehler ist aufgetreten: {ex.Message}");
    }

    Console.WriteLine();
}

static void PrintMenu()
{
    Console.WriteLine("=== BudgetTracker ===");
    Console.WriteLine("1. Transaktion hinzufügen");
    Console.WriteLine("2. Transaktion entfernen");
    Console.WriteLine("3. Bericht anzeigen");
    Console.WriteLine("4. Beenden");
}

static void HandleAddTransaction(TransactionService transactionService)
{
    Console.WriteLine("--- Transaktion hinzufügen ---");

    TransactionType? type = PromptTransactionType();
    if (type is null)
    {
        return;
    }

    string? description = PromptNonEmptyString("Beschreibung: ");
    if (description is null)
    {
        return;
    }

    decimal? amount = PromptPositiveDecimal("Betrag (positiv, z. B. 49.99): ");
    if (amount is null)
    {
        return;
    }

    transactionService.AddTransaction(type.Value, description, amount.Value);
}

static void HandleRemoveTransaction(TransactionService transactionService)
{
    Console.WriteLine("--- Transaktion entfernen ---");

    while (true)
    {
        Console.Write("Transaktions-ID (GUID, leer zum Abbrechen): ");
        string? input = Console.ReadLine();

        if (input is null || string.IsNullOrWhiteSpace(input))
        {
            Console.WriteLine("Vorgang abgebrochen.");
            return;
        }

        if (!Guid.TryParse(input.Trim(), out Guid id))
        {
            Console.WriteLine("Ungültige GUID. Bitte versuche es erneut.");
            continue;
        }

        bool removed = transactionService.RemoveTransaction(id);
        if (removed)
        {
            Console.WriteLine($"Transaktion '{id}' wurde erfolgreich entfernt.");
        }
        else
        {
            Console.WriteLine($"Keine Transaktion mit der ID '{id}' gefunden.");
        }

        return;
    }
}

static void HandleReport(TransactionService transactionService)
{
    Console.WriteLine("--- Bericht ---");

    DateOnly? from = PromptDate("Startdatum (yyyy-MM-dd): ");
    if (from is null)
    {
        return;
    }

    DateOnly? to;
    while (true)
    {
        to = PromptDate("Enddatum (yyyy-MM-dd): ");
        if (to is null)
        {
            return;
        }

        if (to.Value < from.Value)
        {
            Console.WriteLine("Das Enddatum darf nicht vor dem Startdatum liegen. Bitte erneut eingeben.");
            continue;
        }

        break;
    }

    if (!TryPromptFilterType(out TransactionType? filterType))
    {
        return;
    }

    List<Transaction> transactions = transactionService
        .GetTransactions(from.Value, to.Value, filterType)
        .ToList();

    Console.WriteLine();
    string filterLabel = filterType?.ToString() ?? "Alle";
    Console.WriteLine($"Bericht von {from.Value:yyyy-MM-dd} bis {to.Value:yyyy-MM-dd} (Filter: {filterLabel})");
    Console.WriteLine(new string('-', 95));

    if (transactions.Count == 0)
    {
        Console.WriteLine("Keine Transaktionen im ausgewählten Zeitraum gefunden.");
    }
    else
    {
        foreach (Transaction tx in transactions)
        {
            string sign = tx.Type == TransactionType.Income ? "+" : "-";
            Console.WriteLine(
                $"{tx.Timestamp:yyyy-MM-dd HH:mm} | {tx.Type,-7} | {sign}{tx.Amount,10:F2} | {tx.Description,-25} | ID: {tx.Id}");
        }
    }

    decimal totalIncome = transactions
        .Where(t => t.Type == TransactionType.Income)
        .Sum(t => t.Amount);

    decimal totalExpenses = transactions
        .Where(t => t.Type == TransactionType.Expense)
        .Sum(t => t.Amount);

    decimal balance = totalIncome - totalExpenses;

    Console.WriteLine(new string('-', 95));
    Console.WriteLine($"Gesamteinnahmen: {totalIncome:F2}");
    Console.WriteLine($"Gesamtausgaben:  {totalExpenses:F2}");
    Console.WriteLine($"Saldo:           {balance:F2}");
}

static TransactionType? PromptTransactionType()
{
    while (true)
    {
        Console.Write("Typ (Income / Expense): ");
        string? input = Console.ReadLine();

        if (input is null)
        {
            return null;
        }

        string trimmed = input.Trim();
        if (!int.TryParse(trimmed, out _)
            && Enum.TryParse<TransactionType>(trimmed, ignoreCase: true, out TransactionType parsed)
            && Enum.IsDefined(parsed))
        {
            return parsed;
        }

        Console.WriteLine("Ungültiger Typ. Bitte 'Income' oder 'Expense' eingeben.");
    }
}

static string? PromptNonEmptyString(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine();

        if (input is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(input))
        {
            return input.Trim();
        }

        Console.WriteLine("Die Eingabe darf nicht leer sein. Bitte erneut eingeben.");
    }
}

static decimal? PromptPositiveDecimal(string prompt)
{
    const NumberStyles styles =
        NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;

    while (true)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine();

        if (input is null)
        {
            return null;
        }

        string trimmed = input.Trim();
        bool parsed =
            decimal.TryParse(trimmed, styles, CultureInfo.CurrentCulture, out decimal value)
            || decimal.TryParse(trimmed, styles, CultureInfo.InvariantCulture, out value);

        if (parsed && value > 0)
        {
            return value;
        }

        Console.WriteLine("Ungültiger Betrag. Bitte eine positive Zahl größer als 0 eingeben (z. B. 12.50 oder 12,50).");
    }
}

static DateOnly? PromptDate(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine();

        if (input is null)
        {
            return null;
        }

        if (DateOnly.TryParseExact(
            input.Trim(),
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateOnly date))
        {
            return date;
        }

        Console.WriteLine("Ungültiges Datumsformat. Bitte das Format yyyy-MM-dd verwenden (z. B. 2026-03-14).");
    }
}

static bool TryPromptFilterType(out TransactionType? filterType)
{
    while (true)
    {
        Console.Write("Nach Typ filtern (Income / Expense / leer für alle): ");
        string? input = Console.ReadLine();

        if (input is null)
        {
            filterType = null;
            return false;
        }

        string trimmed = input.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Equals("All", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("Alle", StringComparison.OrdinalIgnoreCase))
        {
            filterType = null;
            return true;
        }

        if (!int.TryParse(trimmed, out _)
            && Enum.TryParse<TransactionType>(trimmed, ignoreCase: true, out TransactionType parsed)
            && Enum.IsDefined(parsed))
        {
            filterType = parsed;
            return true;
        }

        Console.WriteLine("Ungültiger Filter. Bitte 'Income', 'Expense' oder Enter (für alle) eingeben.");
    }
}
