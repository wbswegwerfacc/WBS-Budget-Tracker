using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using BudgetTracker.Models;

namespace BudgetTracker.Services;

public class StorageException : Exception
{
    public StorageException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

public class StorageService
{
    private readonly string _dataDirectory;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public StorageService(string dataDirectory)
    {
        if (string.IsNullOrWhiteSpace(dataDirectory))
        {
            throw new ArgumentException("Das Datenverzeichnis darf nicht leer sein.", nameof(dataDirectory));
        }

        _dataDirectory = dataDirectory;
    }

    public void SaveTransaction(Transaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        string fileName = $"{transaction.Timestamp.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.json";
        string filePath = Path.Combine(_dataDirectory, fileName);

        try
        {
            Directory.CreateDirectory(_dataDirectory);

            List<Transaction> transactions = File.Exists(filePath)
                ? ReadTransactionsFromFile(filePath)
                : new List<Transaction>();

            transactions.Add(transaction);
            WriteTransactionsToFile(filePath, transactions);
        }
        catch (StorageException)
        {
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Fehler beim Speichern der Datei '{filePath}': {ex.Message}", ex);
        }
    }

    public IEnumerable<Transaction> LoadTransactions(DateOnly from, DateOnly to)
    {
        if (from > to)
        {
            throw new ArgumentException("Das Startdatum darf nicht nach dem Enddatum liegen.", nameof(from));
        }

        if (!Directory.Exists(_dataDirectory))
        {
            return Enumerable.Empty<Transaction>();
        }

        try
        {
            var matchingFiles = Directory.GetFiles(_dataDirectory, "*.json")
                .Select(file => new
                {
                    Path = file,
                    Name = Path.GetFileNameWithoutExtension(file)
                })
                .Select(entry => new
                {
                    entry.Path,
                    IsValidDate = DateOnly.TryParseExact(
                        entry.Name,
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out DateOnly day),
                    Day = day
                })
                .Where(entry => entry.IsValidDate && entry.Day >= from && entry.Day <= to)
                .OrderBy(entry => entry.Day)
                .Select(entry => entry.Path);

            return matchingFiles
                .SelectMany(ReadTransactionsFromFile)
                .ToList();
        }
        catch (StorageException)
        {
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Fehler beim Lesen des Datenverzeichnisses '{_dataDirectory}': {ex.Message}", ex);
        }
    }

    public bool RemoveTransaction(Guid id)
    {
        if (!Directory.Exists(_dataDirectory))
        {
            return false;
        }

        try
        {
            foreach (string filePath in Directory.GetFiles(_dataDirectory, "*.json"))
            {
                List<Transaction> transactions = ReadTransactionsFromFile(filePath);
                int removedCount = transactions.RemoveAll(t => t.Id == id);

                if (removedCount > 0)
                {
                    WriteTransactionsToFile(filePath, transactions);
                    return true;
                }
            }

            return false;
        }
        catch (StorageException)
        {
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Fehler beim Durchsuchen von '{_dataDirectory}': {ex.Message}", ex);
        }
    }

    private static List<Transaction> ReadTransactionsFromFile(string filePath)
    {
        try
        {
            string json = File.ReadAllText(filePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<Transaction>();
            }

            return JsonSerializer.Deserialize<List<Transaction>>(json, JsonOptions)
                ?? new List<Transaction>();
        }
        catch (JsonException ex)
        {
            throw new StorageException($"Ungültiges JSON in Datei '{filePath}': {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Datei '{filePath}' konnte nicht gelesen werden: {ex.Message}", ex);
        }
    }

    private static void WriteTransactionsToFile(string filePath, List<Transaction> transactions)
    {
        try
        {
            string json = JsonSerializer.Serialize(transactions, JsonOptions);
            File.WriteAllText(filePath, json);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Datei '{filePath}' konnte nicht geschrieben werden: {ex.Message}", ex);
        }
    }
}
