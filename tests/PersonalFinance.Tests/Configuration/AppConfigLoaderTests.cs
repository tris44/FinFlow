using PersonalFinance.Infrastructure.Configuration;

namespace PersonalFinance.Tests.Configuration;

public sealed class AppConfigLoaderTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "PersonalFinanceTests", Guid.NewGuid().ToString("N"));

    public AppConfigLoaderTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsDefaults()
    {
        AppConfig config = AppConfigLoader.Load(_directory);

        Assert.Equal(AppConfig.DefaultConnectionString, config.ConnectionString);
        Assert.True(config.SeedSampleData);
        Assert.Equal("VND", config.CurrencyCode);
        Assert.Equal(0.8m, config.BudgetWarningThreshold);
    }

    [Fact]
    public void Load_WhenFileValid_ReadsValues()
    {
        WriteConfig("""
            {
              // chú thích được phép
              "connectionString": "  Server=MAY-CHAM\\SQLEXPRESS;Database=TaiChinh;Integrated Security=true  ",
              "SeedSampleData": false,
              "CurrencyCode": "USD",
              "BudgetWarningThreshold": 0.5,
            }
            """);

        AppConfig config = AppConfigLoader.Load(_directory);

        Assert.Equal(@"Server=MAY-CHAM\SQLEXPRESS;Database=TaiChinh;Integrated Security=true", config.ConnectionString);
        Assert.False(config.SeedSampleData);
        Assert.Equal("USD", config.CurrencyCode);
        Assert.Equal(0.5m, config.BudgetWarningThreshold);
    }

    [Fact]
    public void Load_WhenJsonMalformed_ThrowsAppConfigException()
    {
        WriteConfig("{ \"ConnectionString\": ");

        Assert.Throws<AppConfigException>(() => AppConfigLoader.Load(_directory));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.1")]
    [InlineData("1.01")]
    public void Load_WhenThresholdOutOfRange_ThrowsAppConfigException(string threshold)
    {
        WriteConfig($$"""{ "BudgetWarningThreshold": {{threshold}} }""");

        Assert.Throws<AppConfigException>(() => AppConfigLoader.Load(_directory));
    }

    [Fact]
    public void Load_WhenConnectionStringBlank_ThrowsAppConfigException()
    {
        WriteConfig("""{ "ConnectionString": "   " }""");

        Assert.Throws<AppConfigException>(() => AppConfigLoader.Load(_directory));
    }

    [Fact]
    public void Load_ReadsCostBasisMethod_AndRejectsUnknownValue()
    {
        Assert.False(AppConfigLoader.Load(_directory).UsesFifoByDefault);

        WriteConfig("""{ "CostBasisMethod": "fifo" }""");
        Assert.True(AppConfigLoader.Load(_directory).UsesFifoByDefault);

        WriteConfig("""{ "CostBasisMethod": "Lifo" }""");
        Assert.Throws<AppConfigException>(() => AppConfigLoader.Load(_directory));
    }

    private void WriteConfig(string json)
    {
        File.WriteAllText(Path.Combine(_directory, AppConfigLoader.DefaultFileName), json);
    }
}
