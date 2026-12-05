using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Rules;
using PersonalFinance.Domain.Security;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Services;

/// <summary>
/// Use case "Quy tắc tự phân loại": thêm, sửa, xoá quy tắc và gợi ý hạng mục cho một nội dung giao dịch.
/// Quy tắc:
/// 1) từ khóa (đã bỏ dấu, chữ thường) không trùng trong cùng loại thu hoặc chi;
/// 2) nhiều quy tắc cùng khớp thì từ khóa DÀI nhất thắng, vì cụ thể hơn
///    ("grab food" → Ăn uống thắng "grab" → Đi lại với nội dung "GRAB FOOD 12/11");
/// 3) quy tắc chỉ áp cho giao dịch cùng loại với hạng mục của nó.
/// </summary>
public class CategoryRuleService
{
    private readonly IRepository<CategoryRule> _rules;
    private readonly IRepository<Category> _categories;
    private readonly UserSession _session;

    public CategoryRuleService(IRepository<CategoryRule> rules, IRepository<Category> categories, UserSession session)
    {
        _rules = rules;
        _categories = categories;
        _session = session;
    }

    /// <summary>Các quy tắc còn hiệu lực, xếp theo hạng mục rồi theo từ khóa.</summary>
    public IReadOnlyList<CategoryRule> GetAll()
    {
        HashSet<Guid> categoryIds = _categories.GetAll().Select(category => category.Id).ToHashSet();
        return _rules.GetAll()
            .Where(rule => categoryIds.Contains(rule.Category.Id)) // hạng mục đã bị xoá thì quy tắc hết hiệu lực
            .OrderBy(rule => rule.Kind)
            .ThenBy(rule => rule.Category.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(rule => rule.Keyword, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public CategoryRule Create(string keyword, Guid categoryId)
    {
        _session.Require(Permission.ModifyData);
        Category category = _categories.Require(categoryId, "hạng mục");
        var rule = new CategoryRule(Guid.NewGuid(), keyword, category);
        EnsureUnique(rule, exceptId: null);
        _rules.Add(rule);
        return rule;
    }

    public void Update(Guid ruleId, string keyword, Guid categoryId)
    {
        _session.Require(Permission.ModifyData);
        CategoryRule rule = _rules.Require(ruleId, "quy tắc");
        Category category = _categories.Require(categoryId, "hạng mục");
        var draft = new CategoryRule(rule.Id, keyword, category);
        EnsureUnique(draft, exceptId: rule.Id);
        rule.Change(keyword, category);
        _rules.Update(rule);
    }

    public void Delete(Guid ruleId)
    {
        _session.Require(Permission.ModifyData);
        _rules.Require(ruleId, "quy tắc");
        _rules.Remove(ruleId);
    }

    /// <summary>
    /// Hạng mục gợi ý cho một nội dung giao dịch thu hoặc chi; không quy tắc nào khớp thì null.
    /// Chỉ đọc, không cần quyền ghi.
    /// </summary>
    public Category? Suggest(string? text, CategoryKind kind)
    {
        return Pick(GetAll(), text, kind);
    }

    /// <summary>Chọn quy tắc thắng trong một danh sách có sẵn (dùng khi gợi ý cho nhiều dòng một lúc).</summary>
    public static Category? Pick(IEnumerable<CategoryRule> rules, string? text, CategoryKind kind)
    {
        return rules
            .Where(rule => rule.Kind == kind && rule.Matches(text))
            .OrderByDescending(rule => rule.MatchKey.Length)
            .ThenBy(rule => rule.MatchKey, StringComparer.Ordinal)
            .Select(rule => rule.Category)
            .FirstOrDefault();
    }

    private void EnsureUnique(CategoryRule candidate, Guid? exceptId)
    {
        CategoryRule? same = GetAll().FirstOrDefault(rule =>
            rule.Id != exceptId && rule.Kind == candidate.Kind && rule.MatchKey == candidate.MatchKey);
        if (same is not null)
        {
            throw new DomainException(
                $"Đã có quy tắc cho từ khóa \"{same.Keyword}\" (xếp vào {same.Category.Name}).");
        }
    }
}
