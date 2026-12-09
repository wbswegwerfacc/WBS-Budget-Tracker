using BudgetTracker.Events;
using BudgetTracker.Models;

namespace BudgetTracker.Services;

public class TransactionService
{
    private readonly StorageService _storageService;

    public event EventHandler<TransactionAddedEventArgs>? TransactionAdded;

    public TransactionService(StorageService storageService)
    {
        _storageService = storageService ?? throw new ArgumentNullException(nameof(storageService));
    }

    public Transaction AddTransaction(TransactionType type, string description, decimal amount)
    {
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentException("Ungültiger Transaktionstyp.", nameof(type));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Die Beschreibung darf nicht leer sein.", nameof(description));
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Der Betrag muss größer als 0 sein.");
        }

        var transaction = new Transaction(
            Id: Guid.NewGuid(),
            Timestamp: DateTimeOffset.Now,
            Type: type,
            Description: description.Trim(),
            Amount: amount);

        _storageService.SaveTransaction(transaction);
        TransactionAdded?.Invoke(this, new TransactionAddedEventArgs(transaction));

        return transaction;
    }

    public bool RemoveTransaction(Guid id)
    {
        return _storageService.RemoveTransaction(id);
    }

    public IEnumerable<Transaction> GetTransactions(DateOnly from, DateOnly to, TransactionType? filterType = null)
    {
        if (from > to)
        {
            throw new ArgumentException("Das Startdatum darf nicht nach dem Enddatum liegen.", nameof(from));
        }

        IEnumerable<Transaction> transactions = _storageService.LoadTransactions(from, to);

        if (filterType.HasValue)
        {
            transactions = transactions.Where(t => t.Type == filterType.Value);
        }

        return transactions.OrderBy(t => t.Timestamp);
    }
}
