using Xunit;
using TargetApi.Services;

namespace TargetApi.Tests;

public class ServiceTests
{
    private readonly IOrderService _orderService = new OrderService();
    private readonly IUserService _userService = new UserService();
    private readonly IReportService _reportService = new ReportService();

    [Fact]
    public void OrderService_CalculateDiscount_ThrowsDivideByZeroException()
    {
        Assert.Throws<DivideByZeroException>(() => _orderService.CalculateDiscount(100m, 0));
    }

    [Fact]
    public void OrderService_CalculateDiscount_ReturnsExpected()
    {
        var result = _orderService.CalculateDiscount(100m, 4);
        Assert.Equal(25m, result);
    }

    [Fact]
    public void UserService_GetProfile_ThrowsNullReferenceException_WhenNameNull()
    {
        Assert.Throws<NullReferenceException>(() => _userService.GetProfile(null));
    }

    [Fact]
    public void UserService_GetProfile_ReturnsProfile_WhenNameValid()
    {
        var result = _userService.GetProfile("Alice");
        Assert.NotNull(result);
    }

    [Fact]
    public void ReportService_ParseReport_ThrowsFormatException_WhenInvalidDate()
    {
        Assert.Throws<FormatException>(() => _reportService.ParseReport("invalid-date"));
    }

    [Fact]
    public void ReportService_ParseReport_ReturnsDateTime_WhenValidDate()
    {
        var result = _reportService.ParseReport("2023-01-01");
        Assert.Equal(new DateTime(2023, 1, 1), result);
    }
}
