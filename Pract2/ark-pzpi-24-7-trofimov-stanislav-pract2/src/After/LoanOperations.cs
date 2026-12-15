namespace LibraryLoans.After;

public static class LoanOperations
{
    private const decimal DailyFine = 2.50m;
    private const decimal MaximumFine = 100m;

    public static decimal CalculateFine(Loan loan, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(loan);
        return Math.Min(UncappedFine(loan, asOf), MaximumFine);
    }

    private static decimal UncappedFine(Loan loan, DateOnly asOf)
    {
        return Math.Max(0, asOf.DayNumber - loan.DueOn.DayNumber) * DailyFine;
    }

    public static string DescribePeriod(Loan loan, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(loan);
        int loanDays = loan.DueOn.DayNumber - loan.BorrowedOn.DayNumber;
        string period = $"Строк позики: {loanDays} дн.";
        int overdueDays = Math.Max(0, asOf.DayNumber - loan.DueOn.DayNumber);
        return $"{period} Прострочення: {overdueDays} дн.";
    }

    public static Loan? FindById(IReadOnlyList<Loan> loans, int id)
    {
        ArgumentNullException.ThrowIfNull(loans);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        for (int i = 0; i < loans.Count; i++)
        {
            if (loans[i].Id == id)
            {
                return loans[i];
            }
        }

        return null;
    }
}
