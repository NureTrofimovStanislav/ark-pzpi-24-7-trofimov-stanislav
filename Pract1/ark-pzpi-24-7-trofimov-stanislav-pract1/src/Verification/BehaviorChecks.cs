using OrderPricing.After;
using OrderPricing.Before;

namespace OrderPricing.Verification;

internal static class BehaviorChecks
{
    public static int Run()
    {
        int failed = 0;
        var cases = new (string Name, decimal Price, int Quantity, bool Loyal, decimal Expected)[]
        {
            ("ordinary order", 100m, 2, false, 200m),
            ("below threshold", 100m, 9, true, 900m),
            ("at threshold", 100m, 10, true, 900m),
            ("above threshold", 100m, 11, true, 990m),
            ("no loyalty discount", 100m, 10, false, 1000m),
            ("zero price", 0m, 10, true, 0m),
            ("midpoint rounds away from zero", 19.985m, 1, false, 19.99m),
            ("discount before rounding", 0.015m, 10, true, 0.14m),
            ("decimal exact sum", 0.1m, 3, false, 0.3m)
        };

        foreach (var testCase in cases)
        {
            decimal before = OrderCalc.calc(testCase.Price, testCase.Quantity, testCase.Loyal);
            decimal after = OrderCalculator.CalculateTotal(testCase.Price, testCase.Quantity, testCase.Loyal);
            bool passed = before == testCase.Expected && after == testCase.Expected;
            if (!passed)
            {
                failed++;
            }

            Console.WriteLine($"{(passed ? "PASS" : "FAIL")}: {testCase.Name}");
        }

        var errors = new (string Name, decimal Price, int Quantity, string Parameter)[]
        {
            ("negative price", -1m, 1, "unitPrice"),
            ("zero quantity", 1m, 0, "quantity"),
            ("negative quantity", 1m, -1, "quantity"),
            ("validation order", -1m, 0, "unitPrice")
        };

        foreach (var testCase in errors)
        {
            bool passed = HasExpectedArgumentError(
                () => OrderCalc.calc(testCase.Price, testCase.Quantity, false), testCase.Parameter)
                && HasExpectedArgumentError(
                    () => OrderCalculator.CalculateTotal(testCase.Price, testCase.Quantity, false),
                    testCase.Parameter);
            if (!passed)
            {
                failed++;
            }

            Console.WriteLine($"{(passed ? "PASS" : "FAIL")}: {testCase.Name}");
        }

        bool overflowPassed = HasOverflow(() => OrderCalc.calc(decimal.MaxValue, 2, false))
            && HasOverflow(() => OrderCalculator.CalculateTotal(decimal.MaxValue, 2, false));
        if (!overflowPassed)
        {
            failed++;
        }

        Console.WriteLine($"{(overflowPassed ? "PASS" : "FAIL")}: decimal overflow");

        decimal[] prices = { 0m, 0.01m, 0.015m, 0.1m, 1m, 19.995m, 100m, 999.99m };
        int[] quantities = { 1, 2, 9, 10, 11, 100 };
        bool[] loyaltyFlags = { false, true };
        int comparisons = 0;
        int mismatches = 0;
        foreach (decimal price in prices)
        {
            foreach (int quantity in quantities)
            {
                foreach (bool isLoyalCustomer in loyaltyFlags)
                {
                    comparisons++;
                    if (OrderCalc.calc(price, quantity, isLoyalCustomer)
                        != OrderCalculator.CalculateTotal(price, quantity, isLoyalCustomer))
                    {
                        mismatches++;
                    }
                }
            }
        }

        if (mismatches != 0)
        {
            failed++;
        }

        Console.WriteLine($"Equivalence grid: {comparisons} cases, {mismatches} mismatches");
        Console.WriteLine($"Behavior checks: {cases.Length + errors.Length + 1}, failures: {failed}");
        return failed == 0 ? 0 : 1;
    }

    private static bool HasExpectedArgumentError(Func<decimal> action, string parameter)
    {
        try
        {
            action();
            return false;
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return exception.ParamName == parameter;
        }
    }

    private static bool HasOverflow(Func<decimal> action)
    {
        try
        {
            action();
            return false;
        }
        catch (OverflowException)
        {
            return true;
        }
    }
}
