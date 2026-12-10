using OnlineStore.Domain;

namespace OnlineStore.Tests;

public class ProductTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Constructor_WithNonPositivePrice_ThrowsArgumentOutOfRange(int price)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new Product("Mouse", price));

        Assert.Equal("newPrice", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithBlankName_ThrowsArgumentException(string name)
    {
        var exception = Assert.Throws<ArgumentException>(() => new Product(name, 100m));

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void ChangePrice_WithInvalidValue_KeepsPreviousPrice()
    {
        var product = new Product("Mouse", 500m);

        Assert.Throws<ArgumentOutOfRangeException>(() => product.ChangePrice(-1m));

        Assert.Equal(500m, product.Price);
    }
}
