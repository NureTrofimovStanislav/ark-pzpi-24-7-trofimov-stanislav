using System.Globalization;
using LibraryLoans;
using LibraryLoans.Verification;
using BeforeOps = LibraryLoans.Before.LoanOperations;
using AfterOps = LibraryLoans.After.LoanOperations;

Console.OutputEncoding = System.Text.Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

if (args is ["--check"])
{
    return BehaviorChecks.Run();
}

if (args.Length != 0)
{
    Console.Error.WriteLine("Використання: LibraryLoans [--check]");
    return 2;
}

var register = new LoanRegister();
register.Add(new Loan(1, "Кобзар", new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 15)));
register.Add(new Loan(2, "Лісова пісня", new DateOnly(2026, 10, 10), new DateOnly(2026, 10, 24)));
DateOnly asOf = new(2026, 10, 18);

Console.WriteLine($"Облік відкритих позик станом на {asOf:yyyy-MM-dd}");
foreach (Loan loan in register.Loans)
{
    Console.WriteLine($"#{loan.Id} {loan.BookTitle}");
    Console.WriteLine(AfterOps.DescribePeriod(loan, asOf));
    Console.WriteLine($"Штраф до: {BeforeOps.CalculateFine(loan, asOf):F2} грн");
    Console.WriteLine($"Штраф після: {AfterOps.CalculateFine(loan, asOf):F2} грн");
}

Console.WriteLine($"Пошук #1: {AfterOps.FindById(register.Loans, 1)?.BookTitle}");
Console.WriteLine($"Пошук #99: {AfterOps.FindById(register.Loans, 99)?.BookTitle ?? "не знайдено"}");
return 0;
