namespace CarRental.Domain;

/// <summary>The two inputs to every pricing formula that can vary over time or between customers.</summary>
public sealed record PriceParameters
{
    public PriceParameters(decimal baseDailyRate, decimal baseKmPrice)
    {
        if (baseDailyRate < 0)
        {
            throw new InvalidPriceParametersException("Base daily rate cannot be negative.");
        }

        if (baseKmPrice < 0)
        {
            throw new InvalidPriceParametersException("Base km price cannot be negative.");
        }

        BaseDailyRate = baseDailyRate;
        BaseKmPrice = baseKmPrice;
    }

    public decimal BaseDailyRate { get; }

    public decimal BaseKmPrice { get; }
}

/// <summary>The price formula for one car category. Returns the unrounded price.</summary>
public interface IPricingFormula
{
    CarCategory Category { get; }

    string FormulaDescription => Category.ToString();

    decimal Calculate(int days, int km, PriceParameters parameters);
}

/// <summary>Small car: baseDailyRate * days.</summary>
public sealed class SmallCarPricing : IPricingFormula
{
    public CarCategory Category => CarCategory.SmallCar;

    public string FormulaDescription => "baseDailyRate × days";

    public decimal Calculate(int days, int km, PriceParameters parameters) =>
        parameters.BaseDailyRate * days;
}

/// <summary>Combi: baseDailyRate * days * 1.3 + baseKmPrice * km.</summary>
public sealed class CombiPricing : IPricingFormula
{
    public const decimal DailyFactor = 1.3m;

    public CarCategory Category => CarCategory.Combi;

    public string FormulaDescription => "baseDailyRate × days × 1.3 + baseKmPrice × km";

    public decimal Calculate(int days, int km, PriceParameters parameters) =>
        (parameters.BaseDailyRate * days * DailyFactor) + (parameters.BaseKmPrice * km);
}

/// <summary>Truck: baseDailyRate * days * 1.5 + baseKmPrice * km * 1.5.</summary>
public sealed class TruckPricing : IPricingFormula
{
    public const decimal DailyFactor = 1.5m;
    public const decimal KmFactor = 1.5m;

    public CarCategory Category => CarCategory.Truck;

    public string FormulaDescription => "baseDailyRate × days × 1.5 + baseKmPrice × km × 1.5";

    public decimal Calculate(int days, int km, PriceParameters parameters) =>
        (parameters.BaseDailyRate * days * DailyFactor) + (parameters.BaseKmPrice * km * KmFactor);
}

/// <summary>
/// Picks the formula for a category and rounds the result to whole cents.
/// A new category is added by writing one more <see cref="IPricingFormula"/>
/// and registering it; nothing else needs to change.
/// </summary>
public sealed class PriceCalculator
{
    private readonly Dictionary<CarCategory, IPricingFormula> _formulas;
    private readonly IReadOnlyList<IPricingFormula> _orderedFormulas;

    public PriceCalculator(IEnumerable<IPricingFormula> formulas)
    {
        ArgumentNullException.ThrowIfNull(formulas);
        _formulas = formulas.ToDictionary(f => f.Category);
        _orderedFormulas = _formulas.Values.OrderBy(f => f.Category).ToArray();
    }

    /// <summary>A calculator with the formulas from the specification.</summary>
    public static PriceCalculator Default { get; } =
        new([new SmallCarPricing(), new CombiPricing(), new TruckPricing()]);

    public IReadOnlyList<IPricingFormula> Formulas => _orderedFormulas;

    public bool Supports(CarCategory category) => _formulas.ContainsKey(category);

    public decimal Calculate(CarCategory category, int days, int km, PriceParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(km);

        if (!_formulas.TryGetValue(category, out var formula))
        {
            throw new UnknownCarCategoryException($"No pricing formula for category '{category}'.");
        }

        return Math.Round(formula.Calculate(days, km, parameters), 2, MidpointRounding.AwayFromZero);
    }
}
