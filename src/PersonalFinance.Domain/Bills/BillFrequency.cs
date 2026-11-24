namespace PersonalFinance.Domain.Bills;

/// <summary>Chu kỳ lặp của hóa đơn định kỳ.</summary>
public enum BillFrequency
{
    /// <summary>Hằng tháng (tiền nhà, điện, internet...).</summary>
    Monthly,

    /// <summary>Hằng quý (3 tháng một lần).</summary>
    Quarterly,

    /// <summary>Hằng năm (bảo hiểm, tên miền...).</summary>
    Yearly,
}
