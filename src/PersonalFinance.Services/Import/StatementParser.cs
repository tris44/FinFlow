using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Rules;

namespace PersonalFinance.Services.Import;

/// <summary>Một dòng sao kê đã đọc được: số tiền luôn dương, chiều tiền nằm ở <see cref="Kind"/>.</summary>
/// <param name="LineNumber">Số dòng trong file (tính từ 1), để báo lỗi cho dễ tìm.</param>
public sealed record StatementLine(int LineNumber, DateOnly Date, decimal Amount, TransactionKind Kind, string Description);

/// <summary>Kết quả đọc file: các dòng đọc được và các dòng bị bỏ qua (kèm lý do).</summary>
public sealed record StatementParseResult(IReadOnlyList<StatementLine> Lines, IReadOnlyList<string> Skipped);

/// <summary>
/// Đọc sao kê ngân hàng dạng CSV (Excel: Lưu thành "CSV UTF-8"). Không phụ thuộc ngân hàng nào:
/// tự tìm dòng tiêu đề trong 20 dòng đầu (sao kê thật thường có vài dòng thông tin tài khoản ở trên),
/// tự nhận dấu phân cách (phẩy, chấm phẩy, tab) và nhận hai kiểu cột tiền:
/// một cột "Số tiền" có dấu (âm là chi), hoặc hai cột "Ghi nợ"/"Ghi có" (tiền ra, tiền vào).
/// </summary>
public static partial class StatementParser
{
    public const int MaxLines = 500;

    private const int HeaderSearchRows = 20;

    private static readonly string[] DateHeaders = ["ngay", "date", "thoi gian"];
    private static readonly string[] DescriptionHeaders =
        ["noi dung", "mo ta", "dien giai", "chi tiet", "ghi chu", "description", "details", "memo", "narrative"];
    private static readonly string[] AmountHeaders = ["so tien", "amount", "gia tri giao dich"];
    private static readonly string[] DebitHeaders = ["ghi no", "rut ra", "tien ra", "phat sinh no", "debit", "withdrawal"];
    private static readonly string[] CreditHeaders = ["ghi co", "gui vao", "tien vao", "phat sinh co", "credit", "deposit"];
    private static readonly string[] DebitExact = ["chi", "no", "so tien chi"];
    private static readonly string[] CreditExact = ["thu", "co", "so tien thu"];

    private static readonly string[] DateFormats =
    [
        "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "dd.MM.yyyy", "yyyy-MM-dd", "yyyy/MM/dd", "dd/MM/yy", "d/M/yy",
    ];

    public static StatementParseResult Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new DomainException("File trống. Hãy chọn file sao kê dạng CSV.");
        }

        if (text.Contains('�'))
        {
            throw new DomainException(
                "File không ở dạng UTF-8 nên chữ tiếng Việt bị lỗi. Trong Excel chọn Lưu thành, kiểu \"CSV UTF-8\", rồi thử lại.");
        }

        List<(int Line, string[] Cells)> records = ReadRecords(text.TrimStart('﻿'), DetectDelimiter(text));
        (int headerIndex, Columns columns) = FindHeader(records);

        var lines = new List<StatementLine>();
        var skipped = new List<string>();
        foreach ((int lineNumber, string[] cells) in records.Skip(headerIndex + 1))
        {
            if (cells.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            string dateText = Cell(cells, columns.Date);
            if (!TryParseDate(dateText, out DateOnly date))
            {
                skipped.Add($"Dòng {lineNumber}: không đọc được ngày \"{Shorten(dateText)}\".");
                continue;
            }

            if (!TryReadMoney(cells, columns, out decimal signed, out string problem))
            {
                skipped.Add($"Dòng {lineNumber}: {problem}");
                continue;
            }

            if (signed == 0m)
            {
                skipped.Add($"Dòng {lineNumber}: số tiền bằng 0.");
                continue;
            }

            string description = CollapseSpaces(Cell(cells, columns.Description));
            lines.Add(new StatementLine(
                lineNumber,
                date,
                Math.Abs(signed),
                signed < 0m ? TransactionKind.Expense : TransactionKind.Income,
                description.Length == 0 ? "(không có nội dung)" : description));

            if (lines.Count > MaxLines)
            {
                throw new DomainException($"Mỗi lần nhập tối đa {MaxLines} dòng. Hãy tách file theo tháng rồi nhập lần lượt.");
            }
        }

        if (lines.Count == 0)
        {
            throw new DomainException("Không có dòng giao dịch nào đọc được bên dưới dòng tiêu đề.");
        }

        return new StatementParseResult(lines, skipped);
    }

    /// <summary>
    /// Đọc số tiền kiểu Việt Nam hoặc kiểu quốc tế: "1.250.000", "1,250,000", "-45000", "(45.000)", "1.250.000 đ", "12,5".
    /// </summary>
    public static bool TryParseAmount(string? text, out decimal amount)
    {
        amount = 0m;
        string value = (text ?? string.Empty).Trim();
        if (value.Length == 0)
        {
            return false;
        }

        bool negative = false;
        if (value.StartsWith('(') && value.EndsWith(')'))
        {
            negative = true;
            value = value[1..^1];
        }

        value = NotNumberPart().Replace(value, string.Empty);
        if (value.StartsWith('-'))
        {
            negative = !negative;
            value = value[1..];
        }
        else if (value.StartsWith('+'))
        {
            value = value[1..];
        }

        if (value.Length == 0 || value.Contains('-') || value.Contains('+'))
        {
            return false;
        }

        int lastDot = value.LastIndexOf('.');
        int lastComma = value.LastIndexOf(',');
        if (lastDot >= 0 && lastComma >= 0)
        {
            // Có cả hai: dấu đứng sau cùng là dấu thập phân, dấu kia là dấu nhóm nghìn.
            char group = lastDot > lastComma ? ',' : '.';
            value = value.Replace(group.ToString(), string.Empty).Replace(',', '.');
        }
        else if (lastDot >= 0 || lastComma >= 0)
        {
            char mark = lastDot >= 0 ? '.' : ',';
            bool thousands = ThousandsGroups().IsMatch(value.Replace(mark, '.'));
            value = thousands ? value.Replace(mark.ToString(), string.Empty) : value.Replace(',', '.');
        }

        if (!decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal parsed))
        {
            return false;
        }

        amount = negative ? -parsed : parsed;
        return true;
    }

    public static bool TryParseDate(string? text, out DateOnly date)
    {
        string value = (text ?? string.Empty).Trim();
        int space = value.IndexOf(' ');
        if (space > 0)
        {
            value = value[..space]; // bỏ phần giờ: "05/11/2026 08:30:12"
        }

        return DateOnly.TryParseExact(value, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static bool TryReadMoney(string[] cells, Columns columns, out decimal signed, out string problem)
    {
        signed = 0m;
        problem = string.Empty;
        if (columns.Amount is int amountColumn)
        {
            string text = Cell(cells, amountColumn);
            if (!TryParseAmount(text, out signed))
            {
                problem = $"không đọc được số tiền \"{Shorten(text)}\".";
                return false;
            }

            return true;
        }

        string debitText = Cell(cells, columns.Debit!.Value);
        string creditText = Cell(cells, columns.Credit!.Value);
        decimal debit = 0m, credit = 0m;
        bool hasDebit = debitText.Length > 0 && debitText != "-";
        bool hasCredit = creditText.Length > 0 && creditText != "-";
        if ((hasDebit && !TryParseAmount(debitText, out debit)) || (hasCredit && !TryParseAmount(creditText, out credit)))
        {
            problem = $"không đọc được số tiền \"{Shorten(hasDebit ? debitText : creditText)}\".";
            return false;
        }

        signed = Math.Abs(credit) - Math.Abs(debit);
        return true;
    }

    private static (int Index, Columns Columns) FindHeader(List<(int Line, string[] Cells)> records)
    {
        for (int i = 0; i < Math.Min(HeaderSearchRows, records.Count); i++)
        {
            string[] names = records[i].Cells.Select(CategoryRule.Normalize).ToArray();
            int? date = Find(names, DateHeaders, []);
            int? description = Find(names, DescriptionHeaders, []);
            int? amount = Find(names, AmountHeaders, []);
            int? debit = Find(names, DebitHeaders, DebitExact);
            int? credit = Find(names, CreditHeaders, CreditExact);

            if (date is null || description is null)
            {
                continue;
            }

            if (debit is not null && credit is not null)
            {
                return (i, new Columns(date.Value, description.Value, null, debit, credit));
            }

            if (amount is not null)
            {
                return (i, new Columns(date.Value, description.Value, amount, null, null));
            }
        }

        throw new DomainException(
            "Không tìm thấy dòng tiêu đề. File cần các cột Ngày, Nội dung và Số tiền (hoặc hai cột Ghi nợ, Ghi có). "
            + "Tải file mẫu để xem cách sắp xếp.");
    }

    private static int? Find(string[] names, string[] phrases, string[] exact)
    {
        for (int i = 0; i < names.Length; i++)
        {
            string name = names[i];
            if (name.Length == 0 || name.Contains("so du", StringComparison.Ordinal))
            {
                continue; // cột số dư không phải cột tiền phát sinh
            }

            if (exact.Contains(name) || phrases.Any(phrase => name == phrase || name.StartsWith(phrase + " ", StringComparison.Ordinal)
                    || name.Contains(phrase, StringComparison.Ordinal)))
            {
                return i;
            }
        }

        return null;
    }

    private static char DetectDelimiter(string text)
    {
        // Đếm trên vài dòng đầu, chọn ký tự xuất hiện nhiều nhất.
        string head = string.Join('\n', text.Split('\n').Take(HeaderSearchRows));
        char[] candidates = [',', ';', '\t'];
        return candidates.OrderByDescending(c => head.Count(x => x == c)).First();
    }

    /// <summary>Tách CSV theo chuẩn RFC 4180: ô có dấu phân cách hoặc xuống dòng thì nằm trong ngoặc kép, "" là một dấu ngoặc kép.</summary>
    private static List<(int Line, string[] Cells)> ReadRecords(string text, char delimiter)
    {
        var records = new List<(int, string[])>();
        var cells = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false;
        int line = 1, recordStart = 1;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"')
                {
                    cell.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    quoted = false;
                }
                else
                {
                    if (c == '\n')
                    {
                        line++;
                    }

                    cell.Append(c);
                }
            }
            else if (c == '"' && cell.ToString().Trim().Length == 0)
            {
                quoted = true;
                cell.Clear();
            }
            else if (c == delimiter)
            {
                cells.Add(cell.ToString().Trim());
                cell.Clear();
            }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }

                cells.Add(cell.ToString().Trim());
                cell.Clear();
                records.Add((recordStart, cells.ToArray()));
                cells.Clear();
                line++;
                recordStart = line;
            }
            else
            {
                cell.Append(c);
            }
        }

        if (cell.Length > 0 || cells.Count > 0)
        {
            cells.Add(cell.ToString().Trim());
            records.Add((recordStart, cells.ToArray()));
        }

        return records;
    }

    private static string Cell(string[] cells, int index)
    {
        return index < cells.Length ? cells[index].Trim() : string.Empty;
    }

    private static string CollapseSpaces(string text)
    {
        return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static string Shorten(string text)
    {
        return text.Length <= 30 ? text : text[..30] + "…";
    }

    [GeneratedRegex(@"[^\d.,+\-]")]
    private static partial Regex NotNumberPart();

    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")]
    private static partial Regex ThousandsGroups();

    private sealed record Columns(int Date, int Description, int? Amount, int? Debit, int? Credit);
}
