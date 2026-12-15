namespace LibraryLoans.Before;

public static class LoanOperations
{
    private const decimal DailyFine = 2.50m;
    private const decimal MaximumFine = 100m;

    public static decimal CalculateFine(Loan loan, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(loan);
        decimal fine = Math.Max(0, asOf.DayNumber - loan.DueOn.DayNumber) * DailyFine;
        return Math.Min(fine, MaximumFine);
    }

    public static string DescribePeriod(Loan loan, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(loan);
        int days = loan.DueOn.DayNumber - loan.BorrowedOn.DayNumber;
        string period = $"Строк позики: {days} дн.";
        days = Math.Max(0, asOf.DayNumber - loan.DueOn.DayNumber);
        return $"{period} Прострочення: {days} дн.";
    }

    public static Loan? FindById(IReadOnlyList<Loan> loans, int id)
    {
        ArgumentNullException.ThrowIfNull(loans);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        Loan? result = null;
        bool found = false;
        for (int i = 0; i < loans.Count && !found; i++)
        {
            if (loans[i].Id == id)
            {
                result = loans[i];
                found = true;
            }
        }

        return result;
    }
}
