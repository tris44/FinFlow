using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Investments;

namespace PersonalFinance.Infrastructure.Persistence.Json;

// Các bản ghi phẳng: đúng hình dạng của từng phần tử trong file JSON.
// Liên kết tới đối tượng khác được lưu bằng mã (Guid), không lưu cả đối tượng.

internal sealed record AccountRecord
{
    public Guid Id { get; init; }

    public AccountKind Kind { get; init; }

    public string Name { get; init; } = string.Empty;

    public decimal Balance { get; init; }

    public string? BankName { get; init; }

    public decimal? CreditLimit { get; init; }
}

internal sealed record CategoryRecord
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public CategoryKind Kind { get; init; }
}

internal sealed record TransactionRecord
{
    public Guid Id { get; init; }

    public TransactionKind Kind { get; init; }

    public DateOnly Date { get; init; }

    public decimal Amount { get; init; }

    public Guid AccountId { get; init; }

    public Guid? CategoryId { get; init; }

    public Guid? ToAccountId { get; init; }

    public string Note { get; init; } = string.Empty;
}

internal sealed record BudgetRecord
{
    public Guid Id { get; init; }

    public Guid CategoryId { get; init; }

    public int Year { get; init; }

    public int Month { get; init; }

    public decimal Limit { get; init; }

    public decimal WarningThreshold { get; init; }
}

internal sealed record LotRecord
{
    public DateOnly Date { get; init; }

    public decimal Quantity { get; init; }

    public decimal UnitCost { get; init; }
}

internal sealed record HoldingRecord
{
    public Guid Id { get; init; }

    public AssetKind Kind { get; init; }

    public string Symbol { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public decimal CurrentPrice { get; init; }

    public List<LotRecord> Lots { get; init; } = [];
}

internal sealed record TradeRecord
{
    public Guid Id { get; init; }

    public DateOnly Date { get; init; }

    public TradeSide Side { get; init; }

    public Guid HoldingId { get; init; }

    public Guid AccountId { get; init; }

    public decimal Quantity { get; init; }

    public decimal UnitPrice { get; init; }

    public decimal RealizedProfit { get; init; }
}
