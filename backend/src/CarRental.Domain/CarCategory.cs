namespace CarRental.Domain;

/// <summary>Car categories offered for rent. <see cref="Combi"/> is the estate car category.</summary>
public enum CarCategory
{
    SmallCar,
    Combi,
    Truck,
}

public static class CarCategoryParser
{
    private static readonly Dictionary<string, CarCategory> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["smallcar"] = CarCategory.SmallCar,
        ["small"] = CarCategory.SmallCar,
        ["combi"] = CarCategory.Combi,
        ["estate"] = CarCategory.Combi,
        ["estatecar"] = CarCategory.Combi,
        ["truck"] = CarCategory.Truck,
    };

    /// <summary>Parses user input such as "SmallCar", "small car", "small_car" or "Estate car".</summary>
    public static CarCategory Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidRentalDataException("Car category is required.");
        }

        var key = new string(value.Where(char.IsLetter).ToArray());
        return Aliases.TryGetValue(key, out var category)
            ? category
            : throw new UnknownCarCategoryException($"Unknown car category '{value}'.");
    }
}
