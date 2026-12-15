namespace LibraryLoans;

public sealed class LoanRegister
{
    private readonly List<Loan> _loans = [];

    public IReadOnlyList<Loan> Loans => _loans.AsReadOnly();

    public void Add(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);
        foreach (Loan existing in _loans)
        {
            if (existing.Id == loan.Id)
            {
                throw new ArgumentException("Ідентифікатор позики вже існує.", nameof(loan));
            }
        }

        _loans.Add(loan);
    }
}
