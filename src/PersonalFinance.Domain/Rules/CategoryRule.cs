using System.Globalization;
using System.Text;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Rules;

/// <summary>
/// Quy tắc tự phân loại: nội dung giao dịch có chứa từ khóa thì xếp vào hạng mục đã chọn.
/// Ví dụ từ khóa "grab" → Đi lại, "luong" → Lương. So khớp không phân biệt hoa thường và không phân biệt dấu,
/// vì sao kê ngân hàng thường viết hoa, không dấu ("THANH TOAN GRAB", "TRA LUONG T11").
/// Quy tắc chỉ áp cho giao dịch cùng loại với hạng mục của nó: quy tắc của hạng mục chi chỉ xét khoản chi.
/// </summary>
public class CategoryRule : IEntity
{
    public const int MinKeywordLength = 2;

    public const int MaxKeywordLength = 50;

    public CategoryRule(Guid id, string keyword, Category category)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Mã quy tắc không hợp lệ.");
        }

        Id = id;
        Change(keyword, category);
    }

    public Guid Id { get; }

    /// <summary>Từ khóa như người dùng gõ (giữ nguyên dấu để hiển thị).</summary>
    public string Keyword { get; private set; } = string.Empty;

    /// <summary>Từ khóa đã bỏ dấu, chữ thường: dạng dùng để so khớp.</summary>
    public string MatchKey { get; private set; } = string.Empty;

    public Category Category { get; private set; } = null!;

    /// <summary>Loại giao dịch mà quy tắc này áp dụng (theo loại của hạng mục).</summary>
    public CategoryKind Kind => Category.Kind;

    public void Change(string keyword, Category category)
    {
        ArgumentNullException.ThrowIfNull(category);
        string trimmed = CollapseSpaces(keyword);
        if (trimmed.Length < MinKeywordLength || trimmed.Length > MaxKeywordLength)
        {
            throw new DomainException($"Từ khóa dài {MinKeywordLength}–{MaxKeywordLength} ký tự.");
        }

        Keyword = trimmed;
        MatchKey = Normalize(trimmed);
        Category = category;
    }

    /// <summary>Nội dung giao dịch có chứa từ khóa không (không phân biệt hoa thường, không phân biệt dấu).</summary>
    public bool Matches(string? text)
    {
        return !string.IsNullOrWhiteSpace(text) && Normalize(text).Contains(MatchKey, StringComparison.Ordinal);
    }

    /// <summary>
    /// Đưa chữ về dạng so khớp: bỏ dấu tiếng Việt (đ → d), chữ thường, gộp khoảng trắng.
    /// VD "Ăn  trưa Đà Lạt" → "an trua da lat".
    /// </summary>
    public static string Normalize(string? text)
    {
        string decomposed = CollapseSpaces(text).Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (char c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(c switch
            {
                'đ' or 'Đ' => 'd',
                _ => char.ToLowerInvariant(c),
            });
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private static string CollapseSpaces(string? text)
    {
        return string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
