using CarRental.Domain;

namespace CarRental.UnitTests.Domain;

public class CarCategoryParserTests
{
    [Theory]
    [InlineData("SmallCar", CarCategory.SmallCar)]
    [InlineData("small car", CarCategory.SmallCar)]
    [InlineData("small_car", CarCategory.SmallCar)]
    [InlineData("Small", CarCategory.SmallCar)]
    [InlineData("COMBI", CarCategory.Combi)]
    [InlineData("Estate car", CarCategory.Combi)]
    [InlineData("estate-car", CarCategory.Combi)]
    [InlineData(" truck ", CarCategory.Truck)]
    public void Accepts_common_spellings(string input, CarCategory expected)
    {
        Assert.Equal(expected, CarCategoryParser.Parse(input));
    }

    [Fact]
    public void Unknown_category_is_rejected()
    {
        Assert.Throws<UnknownCarCategoryException>(() => CarCategoryParser.Parse("Motorbike"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_category_is_rejected(string? input)
    {
        Assert.Throws<InvalidRentalDataException>(() => CarCategoryParser.Parse(input));
    }
}
