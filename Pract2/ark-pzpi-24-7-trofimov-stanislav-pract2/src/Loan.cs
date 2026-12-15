namespace LibraryLoans;

// Незмінні дані відкритої позики. Ідентифікатор належить позиці, а не книзі.
public sealed class Loan
{
    public Loan(int id, string bookTitle, DateOnly borrowedOn, DateOnly dueOn)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(bookTitle);
        if (dueOn < borrowedOn)
        {
            throw new ArgumentException("Дата повернення передує даті видачі.", nameof(dueOn));
        }

        Id = id;
        BookTitle = bookTitle;
        BorrowedOn = borrowedOn;
        DueOn = dueOn;
    }

    public int Id { get; }
    public string BookTitle { get; }
    public DateOnly BorrowedOn { get; }
    public DateOnly DueOn { get; }
}
