using System.Globalization;
using BudgetTracker.Events;
using BudgetTracker.Models;

namespace BudgetTracker.Services;

public class LoggerService
{
    private readonly string _logFilePath;

    public LoggerService(TransactionService transactionService, string logsDirectory)
    {
        ArgumentNullException.ThrowIfNull(transactionService);

        if (string.IsNullOrWhiteSpace(logsDirectory))
        {
            throw new ArgumentException("Das Log-Verzeichnis darf nicht leer sein.", nameof(logsDirectory));
        }

        Directory.CreateDirectory(logsDirectory);
        _logFilePath = Path.Combine(logsDirectory, "transactions.log");
        transactionService.TransactionAdded += OnTransactionAdded;
    }

    private void OnTransactionAdded(object? sender, TransactionAddedEventArgs e)
    {
        Transaction tx = e.Transaction;
        string amountFormatted = tx.Amount.ToString("F2", CultureInfo.InvariantCulture);
        string line = $"[{tx.Timestamp:O}] ADDED | Id={tx.Id} | Type={tx.Type} | Amount={amountFormatted} | Description={tx.Description}{Environment.NewLine}";

        try
        {
            File.AppendAllText(_logFilePath, line);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Warnung: Protokolleintrag konnte nicht nach '{_logFilePath}' geschrieben werden: {ex.Message}");
        }
    }
}
