using OnlineStore.Domain;
using OnlineStore.Domain.Enums;
using OnlineStore.Tests.Fakes;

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

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void AddItem_WithNonPositiveQuantity_ThrowsAndKeepsOrderUnchanged(int quantity)
    {
        // Arrange
        var order = new Order(TestObjects.CreateCustomer());

        // Act + Assert: перевіряємо саме тип винятку
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => order.AddItem(TestObjects.CreateMouse(), quantity));

        // Assert: параметр, через який виникла помилка, і незмінність стану
        Assert.Equal("quantity", exception.ParamName);
        Assert.Empty(order.Items);
        Assert.Equal(0m, order.Total);
        Assert.Equal(OrderStatus.Created, order.Status);
    }

    [Fact]
    public void Pay_WhenOrderIsCreated_ChangesStatusToPaid()
    {
        // Arrange
        var order = TestObjects.CreatePayableOrder();
        var payment = new FakePaymentMethod();

        // Act
        var receipt = order.Pay(payment);

        // Assert
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(order.Total, order.AmountPaid);
        Assert.Equal("fake-receipt-1", receipt);
        Assert.Equal(order.Total, Assert.Single(payment.PaidAmounts));
    }

    [Theory]
    [InlineData(1000, 900)]
    [InlineData(200, 180)]
    public void Pay_WithTenPercentDiscount_ChargesDiscountedAmount(int price, int expectedAmount)
    {
        // Arrange (int неявно перетворюється на decimal; decimal не можна передати в атрибут)
        var order = new Order(TestObjects.CreateCustomer());
        order.AddItem(new Product("Item", price), 1);
        var payment = new FakePaymentMethod();

        // Act
        order.Pay(payment, DiscountPolicies.TenPercentDiscount);

        // Assert
        Assert.Equal((decimal)expectedAmount, order.AmountPaid);
        Assert.Equal((decimal)expectedAmount, Assert.Single(payment.PaidAmounts));
        Assert.Equal(OrderStatus.Paid, order.Status);
    }
}
