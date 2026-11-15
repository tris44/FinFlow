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
    public void Load_WhenFileMissing_ReturnsDefaultsWithAbsoluteDataDirectory()
    {
        AppConfig config = AppConfigLoader.Load(_directory);

        Assert.Equal(Path.Combine(_directory, "data"), config.DataDirectory);
        Assert.Equal("VND", config.CurrencyCode);
        Assert.Equal(0.8m, config.BudgetWarningThreshold);
    }

    [Fact]
    public void Load_WhenFileValid_ReadsValuesAndResolvesRelativePath()
    {
        WriteConfig("""
            {
              // chú thích được phép
              "dataDirectory": "my-data",
              "CurrencyCode": "USD",
              "BudgetWarningThreshold": 0.5,
            }
            """);

        AppConfig config = AppConfigLoader.Load(_directory);

        Assert.Equal(Path.Combine(_directory, "my-data"), config.DataDirectory);
        Assert.Equal("USD", config.CurrencyCode);
        Assert.Equal(0.5m, config.BudgetWarningThreshold);
    }

    [Fact]
    public void Load_WhenDataDirectoryAbsolute_KeepsIt()
    {
        string absolute = Path.Combine(_directory, "elsewhere");
        WriteConfig($$"""{ "DataDirectory": {{System.Text.Json.JsonSerializer.Serialize(absolute)}} }""");

        AppConfig config = AppConfigLoader.Load(_directory);

        Assert.Equal(absolute, config.DataDirectory);
    }

    [Fact]
    public void Load_WhenJsonMalformed_ThrowsAppConfigException()
    {
        WriteConfig("{ \"DataDirectory\": ");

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
    public void Load_ReadsCostBasisMethod_AndRejectsUnknownValue()
    {
        Assert.False(AppConfigLoader.Load(_directory).UsesFifoByDefault);

        WriteConfig("""{ "CostBasisMethod": "fifo" }""");
        Assert.True(AppConfigLoader.Load(_directory).UsesFifoByDefault);

        WriteConfig("""{ "CostBasisMethod": "Lifo" }""");
        Assert.Throws<AppConfigException>(() => AppConfigLoader.Load(_directory));
    }

    [Fact]
    public void Load_WhenDataDirectoryBlank_ThrowsAppConfigException()
    {
        WriteConfig("""{ "DataDirectory": "   " }""");

        Assert.Throws<AppConfigException>(() => AppConfigLoader.Load(_directory));
    }

    private void WriteConfig(string json)
    {
        File.WriteAllText(Path.Combine(_directory, AppConfigLoader.DefaultFileName), json);
    }
}
