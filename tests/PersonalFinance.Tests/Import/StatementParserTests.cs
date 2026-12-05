using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Services.Import;

namespace PersonalFinance.Tests.Import;

/// <summary>Đọc sao kê CSV của nhiều kiểu ngân hàng khác nhau.</summary>
public class StatementParserTests
{
    [Fact]
    public void SignedAmountColumn_WithAccountInfoAboveHeader()
    {
        const string csv = "Sao kê tài khoản: Ví MoMo\nTừ 14/11/2026 đến 19/11/2026\n"
            + "Ngày,Nội dung,Số tiền\n14/11/2026,THANH TOAN GRAB CAR,-85000\n19/11/2026,HOAN TIEN SHOPEE,\"49,000\"\n";

        StatementParseResult result = StatementParser.Parse(csv);

        Assert.Equal(2, result.Lines.Count);
        StatementLine grab = result.Lines[0];
        Assert.Equal(new DateOnly(2026, 11, 14), grab.Date);
        Assert.Equal(85_000m, grab.Amount);
        Assert.Equal(TransactionKind.Expense, grab.Kind);
        Assert.Equal("THANH TOAN GRAB CAR", grab.Description);
        Assert.Equal(4, grab.LineNumber);
        Assert.Equal(TransactionKind.Income, result.Lines[1].Kind);
        Assert.Equal(49_000m, result.Lines[1].Amount);
    }

    [Fact]
    public void DebitCreditColumns_SemicolonDelimiter_DateWithTime()
    {
        const string csv = "Ngày giao dịch;Diễn giải;Ghi nợ;Ghi có;Số dư\n"
            + "05/11/2026 08:30:12;TRA LUONG T11;;18.000.000;20.000.000\n"
            + "06/11/2026 10:00:00;CHUYEN TIEN NHA;4.500.000;;15.500.000\n";

        StatementParseResult result = StatementParser.Parse(csv);

        Assert.Collection(result.Lines,
            l => { Assert.Equal(TransactionKind.Income, l.Kind); Assert.Equal(18_000_000m, l.Amount); },
            l => { Assert.Equal(TransactionKind.Expense, l.Kind); Assert.Equal(4_500_000m, l.Amount); Assert.Equal(new DateOnly(2026, 11, 6), l.Date); });
    }

    [Fact]
    public void QuotedFields_WithDelimitersAndQuotes()
    {
        const string csv = "Date,Description,Amount\n2026-11-10,\"Mua sách, vở \"\"Toán\"\"\",-120000\n";
        StatementLine line = Assert.Single(StatementParser.Parse(csv).Lines);
        Assert.Equal("Mua sách, vở \"Toán\"", line.Description);
    }

    [Fact]
    public void BadRows_AreSkippedWithReason_OthersKept()
    {
        const string csv = "Ngày,Nội dung,Số tiền\n10/11/2026,An trua,-50000\nTổng cộng,,−50000\n11/11/2026,Loi so,abc\n12/11/2026,Khong tien,0\n";
        StatementParseResult result = StatementParser.Parse(csv);

        Assert.Single(result.Lines);
        Assert.Equal(3, result.Skipped.Count);
        Assert.Contains("Dòng 3", result.Skipped[0]);
    }

    [Theory]
    [InlineData("1.250.000", 1_250_000)]
    [InlineData("1,250,000", 1_250_000)]
    [InlineData("-45000", -45_000)]
    [InlineData("(45.000)", -45_000)]
    [InlineData("1.250.000 đ", 1_250_000)]
    [InlineData("+2.000.000 VND", 2_000_000)]
    [InlineData("12,5", 12.5)]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("1,234.56", 1234.56)]
    public void TryParseAmount_VietnameseAndInternationalFormats(string text, double expected)
    {
        Assert.True(StatementParser.TryParseAmount(text, out decimal amount));
        Assert.Equal((decimal)expected, amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1-2")]
    public void TryParseAmount_Garbage_False(string text)
    {
        Assert.False(StatementParser.TryParseAmount(text, out _));
    }

    [Fact]
    public void NoHeader_ExplainsWhichColumnsAreNeeded()
    {
        var ex = Assert.Throws<DomainException>(() => StatementParser.Parse("a,b,c\n1,2,3\n"));
        Assert.Contains("Không tìm thấy dòng tiêu đề", ex.Message);
    }

    [Fact]
    public void NotUtf8_ToldHowToSaveAsCsvUtf8()
    {
        var ex = Assert.Throws<DomainException>(() => StatementParser.Parse("Ng�y,N�i dung,S� ti�n\n"));
        Assert.Contains("CSV UTF-8", ex.Message);
    }

    [Fact]
    public void MoreThanMaxLines_Rejected()
    {
        string csv = "Ngày,Nội dung,Số tiền\n" + string.Concat(Enumerable.Range(0, StatementParser.MaxLines + 1)
            .Select(i => $"10/11/2026,Dong {i},-1000\n"));
        Assert.Throws<DomainException>(() => StatementParser.Parse(csv));
    }
}
