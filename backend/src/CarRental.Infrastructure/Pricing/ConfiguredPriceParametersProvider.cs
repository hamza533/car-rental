using CarRental.Application;
using CarRental.Domain;
using Microsoft.Extensions.Options;

namespace CarRental.Infrastructure.Pricing;

/// <summary>The "Pricing" section of the configuration (appsettings.json, environment variables, ...).</summary>
public sealed class PricingOptions
{
    public const string SectionName = "Pricing";

    public decimal BaseDailyRate { get; set; }

    public decimal BaseKmPrice { get; set; }
}

/// <summary>
/// Reads the rates from configuration on every delivery, so they can be changed
/// without a redeploy (appsettings.json is reloaded when it changes).
/// </summary>
public sealed class ConfiguredPriceParametersProvider(IOptionsMonitor<PricingOptions> options)
    : IPriceParametersProvider
{
    public PriceParameters Current()
    {
        var current = options.CurrentValue;
        return new PriceParameters(current.BaseDailyRate, current.BaseKmPrice);
    }
}
