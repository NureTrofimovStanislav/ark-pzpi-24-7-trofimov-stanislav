using BeforeOps = LibraryLoans.Before.LoanOperations;
using AfterOps = LibraryLoans.After.LoanOperations;

namespace LibraryLoans.Verification;

// Етапи складаються з реальних методів до/після, без чотирьох копій усієї програми.
internal static class BehaviorChecks
{
    private sealed record Variant(
        string Name,
        Func<Loan, DateOnly, decimal> Fine,
        Func<Loan, DateOnly, string> Period,
        Func<IReadOnlyList<Loan>, int, Loan?> Find);

    private static readonly Variant[] Variants =
    [
        new("0 Before", BeforeOps.CalculateFine, BeforeOps.DescribePeriod, BeforeOps.FindById),
        new("1 Replace Temp with Query", AfterOps.CalculateFine, BeforeOps.DescribePeriod, BeforeOps.FindById),
        new("2 Split Temporary Variable", AfterOps.CalculateFine, AfterOps.DescribePeriod, BeforeOps.FindById),
        new("3 Remove Control Flag", AfterOps.CalculateFine, AfterOps.DescribePeriod, AfterOps.FindById)
    ];

    private static int _expectedChecks;
    private static int _comparisonChecks;
    private static int _failures;

    public static int Run()
    {
        _expectedChecks = _comparisonChecks = _failures = 0;
        DateOnly borrowed = new(2026, 10, 1);
        DateOnly due = new(2026, 10, 15);
        var loan = new Loan(1, "Кобзар", borrowed, due);
        var second = new Loan(2, "Лісова пісня", borrowed, due);
        var third = new Loan(3, "Місто", borrowed, due);
        Loan[] loans = [loan, second, third];

        foreach (Variant variant in Variants)
        {
            (int Offset, decimal Fine)[] fineCases =
            [
                (-30, 0m), (-1, 0m), (0, 0m), (1, 2.50m), (3, 7.50m),
                (10, 25m), (39, 97.50m), (40, 100m), (41, 100m), (400, 100m)
            ];
            foreach (var item in fineCases)
            {
                Expected(variant.Fine(loan, due.AddDays(item.Offset)) == item.Fine,
                    $"{variant.Name}: fine {item.Offset}");
            }

            Expected(variant.Fine(loan, DateOnly.MinValue) == 0m, "мінімальна дата");
            Expected(variant.Fine(loan, DateOnly.MaxValue) == 100m, "максимальна дата");
            var leapLoan = new Loan(4, "Тест", new DateOnly(2024, 2, 28), new DateOnly(2024, 2, 29));
            Expected(variant.Fine(leapLoan, new DateOnly(2024, 3, 1)) == 2.50m, "високосний рік");

            Expected(variant.Period(loan, due) == "Строк позики: 14 дн. Прострочення: 0 дн.", "день повернення");
            Expected(variant.Period(loan, due.AddDays(3)) == "Строк позики: 14 дн. Прострочення: 3 дн.", "3 дні");
            Expected(variant.Period(loan, borrowed.AddDays(-1)) == "Строк позики: 14 дн. Прострочення: 0 дн.", "рання дата");
            var sameDay = new Loan(5, "Тест", due, due);
            Expected(variant.Period(sameDay, due) == "Строк позики: 0 дн. Прострочення: 0 дн.", "нульовий строк");
            Expected(variant.Period(leapLoan, new DateOnly(2024, 3, 1)) == "Строк позики: 1 дн. Прострочення: 1 дн.", "лютий");

            Expected(ReferenceEquals(variant.Find(loans, 1), loan), "перший запис");
            Expected(ReferenceEquals(variant.Find(loans, 2), second), "середній запис");
            Expected(ReferenceEquals(variant.Find(loans, 3), third), "останній запис");
            Expected(variant.Find(loans, 99) is null, "відсутній запис");
            Expected(variant.Find([], 1) is null, "порожній список");
            Loan[] repeated = [loan, new Loan(1, "Інша книга", borrowed, due)];
            Expected(ReferenceEquals(variant.Find(repeated, 1), loan), "перший збіг");

            Throws<ArgumentNullException>(() => variant.Fine(null!, due), "loan");
            Throws<ArgumentNullException>(() => variant.Period(null!, due), "loan");
            Throws<ArgumentNullException>(() => variant.Find(null!, 1), "loans");
            Throws<ArgumentOutOfRangeException>(() => variant.Find(loans, 0), "id");
            Throws<ArgumentOutOfRangeException>(() => variant.Find(loans, -1), "id");
            Throws<ArgumentNullException>(() => variant.Find(null!, 0), "loans");
            Console.WriteLine($"Перевірено етап: {variant.Name}");
        }

        CheckSharedContract(borrowed, due, loan);
        CompareEachStep(borrowed, loans);
        Console.WriteLine($"Незалежні перевірки: {_expectedChecks}");
        Console.WriteLine($"Порівняння сусідніх етапів: {_comparisonChecks}");
        Console.WriteLine($"Помилки: {_failures}");
        return _failures == 0 ? 0 : 1;
    }

    private static void CheckSharedContract(DateOnly borrowed, DateOnly due, Loan loan)
    {
        Throws<ArgumentOutOfRangeException>(() => new Loan(0, "Тест", borrowed, due), "id");
        Throws<ArgumentOutOfRangeException>(() => new Loan(-1, "Тест", borrowed, due), "id");
        Throws<ArgumentNullException>(() => new Loan(1, null!, borrowed, due), "bookTitle");
        Throws<ArgumentException>(() => new Loan(1, "", borrowed, due), "bookTitle");
        Throws<ArgumentException>(() => new Loan(1, "  ", borrowed, due), "bookTitle");
        Throws<ArgumentException>(() => new Loan(1, "Тест", due, borrowed), "dueOn");

        var register = new LoanRegister();
        Expected(register.Loans.Count == 0, "новий реєстр");
        register.Add(loan);
        Expected(register.Loans.Count == 1 && ReferenceEquals(register.Loans[0], loan), "реєстрація");
        Throws<ArgumentNullException>(() => register.Add(null!), "loan");
        Throws<ArgumentException>(() => register.Add(new Loan(1, "Інша", borrowed, due)), "loan");
        Expected(register.Loans.Count == 1, "відхилення дубля не змінює реєстр");
    }

    private static void CompareEachStep(DateOnly borrowed, Loan[] loans)
    {
        int[] durations = [0, 1, 14, 30];
        int[] offsets = [-30, -1, 0, 1, 3, 10, 39, 40, 41, 100, 400];
        for (int stage = 1; stage < Variants.Length; stage++)
        {
            Variant previous = Variants[stage - 1];
            Variant current = Variants[stage];
            foreach (int duration in durations)
            {
                var loan = new Loan(10, "Тест", borrowed, borrowed.AddDays(duration));
                foreach (int offset in offsets)
                {
                    DateOnly asOf = loan.DueOn.AddDays(offset);
                    Compare(previous.Fine(loan, asOf) == current.Fine(loan, asOf), "штраф");
                    Compare(previous.Period(loan, asOf) == current.Period(loan, asOf), "опис");
                }
            }

            foreach (int id in new[] { 1, 2, 3, 4, 99 })
            {
                Compare(ReferenceEquals(previous.Find(loans, id), current.Find(loans, id)), "пошук");
            }
            Compare(ReferenceEquals(previous.Find([], 1), current.Find([], 1)), "порожній список");
            Compare(ExceptionKey(() => previous.Find(loans, 0)) == ExceptionKey(() => current.Find(loans, 0)), "виняток id");
            Compare(ExceptionKey(() => previous.Find(null!, 0)) == ExceptionKey(() => current.Find(null!, 0)), "пріоритет винятків");
            Compare(ExceptionKey(() => previous.Fine(null!, borrowed)) == ExceptionKey(() => current.Fine(null!, borrowed)), "виняток штрафу");
            Compare(ExceptionKey(() => previous.Period(null!, borrowed)) == ExceptionKey(() => current.Period(null!, borrowed)), "виняток опису");
        }
    }

    private static string ExceptionKey(Action action)
    {
        try
        {
            action();
            return "немає винятку";
        }
        catch (ArgumentException exception)
        {
            return $"{exception.GetType().Name}:{exception.ParamName}";
        }
    }

    private static void Throws<T>(Action action, string parameter) where T : ArgumentException
    {
        Expected(ExceptionKey(action) == $"{typeof(T).Name}:{parameter}", $"виняток {typeof(T).Name}:{parameter}");
    }

    private static void Expected(bool condition, string name)
    {
        _expectedChecks++;
        Check(condition, name);
    }

    private static void Compare(bool condition, string name)
    {
        _comparisonChecks++;
        Check(condition, name);
    }

    private static void Check(bool condition, string name)
    {
        if (!condition)
        {
            _failures++;
            Console.Error.WriteLine($"FAIL: {name}");
        }
    }
}
