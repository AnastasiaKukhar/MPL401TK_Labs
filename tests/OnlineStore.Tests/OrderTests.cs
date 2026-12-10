using OnlineStore.Domain;
using OnlineStore.Domain.Enums;

namespace OnlineStore.Tests;

public class OrderTests
{
    [Fact]
    public void Total_WithTwoProducts_ReturnsSumOfLineTotals()
    {
        // Arrange
        var order = new Order(TestObjects.CreateCustomer());
        order.AddItem(TestObjects.CreateLaptop(), 1);   // 25000 x 1
        order.AddItem(TestObjects.CreateMouse(), 2);    //   500 x 2

        // Act
        var total = order.Total;

        // Assert
        Assert.Equal(26000m, total);
    }
}
