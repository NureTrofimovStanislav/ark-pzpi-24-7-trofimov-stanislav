namespace OrderPricing.After;

/// <summary>Обчислює підсумкову вартість замовлення.</summary>
internal static class OrderCalculator
{
    private const int DiscountQuantityThreshold = 10;
    private const decimal DiscountMultiplier = 0.9m;
    private const int CurrencyDecimalPlaces = 2;

    /// <summary>Розраховує суму зі знижкою та округленням.</summary>
    /// <param name="unitPrice">Невід'ємна ціна одиниці.</param>
    /// <param name="quantity">Кількість одиниць, більша за нуль.</param>
    /// <param name="isLoyalCustomer">Ознака постійного клієнта.</param>
    /// <returns>Сума, округлена до двох десяткових знаків.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Ціна від'ємна або кількість не більша за нуль.
    /// </exception>
    /// <exception cref="OverflowException">
    /// Проміжний результат не вміщується в decimal.
    /// </exception>
    public static decimal CalculateTotal(
        decimal unitPrice, int quantity, bool isLoyalCustomer)
    {
        if (unitPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitPrice));
        }

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity));
        }

        decimal total = unitPrice * quantity;

        if (isLoyalCustomer && quantity >= DiscountQuantityThreshold)
        {
            total *= DiscountMultiplier;
        }

        // Округлення виконуємо один раз після застосування знижки.
        return Math.Round(
            total, CurrencyDecimalPlaces, MidpointRounding.AwayFromZero);
    }
}
