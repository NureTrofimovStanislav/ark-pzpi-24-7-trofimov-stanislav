using System.Globalization;
using OrderPricing.After;
using OrderPricing.Before;
using OrderPricing.Verification;

namespace OrderPricing;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--self-test")
        {
            return BehaviorChecks.Run();
        }

        if (args.Length != 0)
        {
            Console.Error.WriteLine("Usage: OrderPricing [--self-test]");
            return 2;
        }

        decimal before = OrderCalc.calc(100m, 10, true);
        decimal after = OrderCalculator.CalculateTotal(100m, 10, true);
        Console.WriteLine($"Before: {before.ToString("F2", CultureInfo.InvariantCulture)} UAH");
        Console.WriteLine($"After:  {after.ToString("F2", CultureInfo.InvariantCulture)} UAH");
        Console.WriteLine($"Same result: {before == after}");
        return 0;
    }
}
