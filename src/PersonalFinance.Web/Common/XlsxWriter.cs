using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace PersonalFinance.Web.Common;

/// <summary>
/// Ghi tệp Excel (.xlsx) tối giản, không cần thư viện ngoài. Tệp .xlsx thực chất là một tệp nén (zip)
/// chứa vài tệp XML theo chuẩn Office Open XML; lớp này viết đúng các tệp tối thiểu Excel cần để mở được.
/// Hỗ trợ: nhiều trang tính, dòng tiêu đề in đậm, số có dấu phân cách hàng nghìn, ngày dd/mm/yyyy, độ rộng cột.
/// </summary>
public sealed class XlsxWriter
{
    private readonly List<Sheet> _sheets = [];

    /// <summary>Thêm một trang tính. Ô có thể là string, decimal, int, DateOnly hoặc null (ô trống).</summary>
    public XlsxWriter AddSheet(string name, IReadOnlyList<string> headers, IEnumerable<object?[]> rows, double[]? columnWidths = null)
    {
        _sheets.Add(new Sheet(name, headers, rows.ToList(), columnWidths));
        return this;
    }

    public byte[] ToBytes()
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(zip, "[Content_Types].xml", ContentTypes());
            Write(zip, "_rels/.rels",
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
                + "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>"
                + "</Relationships>");
            Write(zip, "xl/workbook.xml", Workbook());
            Write(zip, "xl/_rels/workbook.xml.rels", WorkbookRels());
            Write(zip, "xl/styles.xml", Styles);
            for (int i = 0; i < _sheets.Count; i++)
            {
                Write(zip, $"xl/worksheets/sheet{i + 1}.xml", SheetXml(_sheets[i]));
            }
        }

        return buffer.ToArray();
    }

    // Kiểu ô (thứ tự khớp với cellXfs trong Styles): 0 thường, 1 tiêu đề đậm, 2 số #,##0, 3 ngày dd/mm/yyyy.
    private const string Styles =
        "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">"
        + "<numFmts count=\"1\"><numFmt numFmtId=\"164\" formatCode=\"dd/mm/yyyy\"/></numFmts>"
        + "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>"
        + "<fills count=\"3\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill>"
        + "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFDCE9FF\"/><bgColor indexed=\"64\"/></patternFill></fill></fills>"
        + "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>"
        + "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>"
        + "<cellXfs count=\"4\">"
        + "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>"
        + "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/>"
        + "<xf numFmtId=\"3\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>"
        + "<xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>"
        + "</cellXfs><cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles></styleSheet>";

    private static void Write(ZipArchive zip, string path, string xml)
    {
        ZipArchiveEntry entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        writer.Write(xml);
    }

    private string ContentTypes()
    {
        var sb = new StringBuilder("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">"
            + "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>"
            + "<Default Extension=\"xml\" ContentType=\"application/xml\"/>"
            + "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>"
            + "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
        for (int i = 1; i <= _sheets.Count; i++)
        {
            sb.Append($"<Override PartName=\"/xl/worksheets/sheet{i}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
        }

        return sb.Append("</Types>").ToString();
    }

    private string Workbook()
    {
        var sb = new StringBuilder("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" "
            + "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>");
        for (int i = 0; i < _sheets.Count; i++)
        {
            sb.Append($"<sheet name=\"{Escape(SafeSheetName(_sheets[i].Name))}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>");
        }

        return sb.Append("</sheets></workbook>").ToString();
    }

    private string WorkbookRels()
    {
        var sb = new StringBuilder("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
        for (int i = 0; i < _sheets.Count; i++)
        {
            sb.Append($"<Relationship Id=\"rId{i + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>");
        }

        sb.Append($"<Relationship Id=\"rId{_sheets.Count + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>");
        return sb.Append("</Relationships>").ToString();
    }

    private static string SheetXml(Sheet sheet)
    {
        var sb = new StringBuilder("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
        // Cố định dòng tiêu đề khi cuộn.
        sb.Append("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews>");
        if (sheet.ColumnWidths is { Length: > 0 } widths)
        {
            sb.Append("<cols>");
            for (int c = 0; c < widths.Length; c++)
            {
                sb.Append(CultureInfo.InvariantCulture, $"<col min=\"{c + 1}\" max=\"{c + 1}\" width=\"{widths[c]}\" customWidth=\"1\"/>");
            }

            sb.Append("</cols>");
        }

        sb.Append("<sheetData>");
        AppendRow(sb, 1, sheet.Headers.Cast<object?>().ToArray(), header: true);
        for (int r = 0; r < sheet.Rows.Count; r++)
        {
            AppendRow(sb, r + 2, sheet.Rows[r], header: false);
        }

        return sb.Append("</sheetData></worksheet>").ToString();
    }

    private static void AppendRow(StringBuilder sb, int rowNumber, object?[] cells, bool header)
    {
        sb.Append($"<row r=\"{rowNumber}\">");
        for (int c = 0; c < cells.Length; c++)
        {
            string reference = ColumnName(c) + rowNumber;
            switch (cells[c])
            {
                case null:
                    break;
                case decimal or int or long or double:
                    string number = Convert.ToDecimal(cells[c], CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                    sb.Append($"<c r=\"{reference}\" s=\"2\"><v>{number}</v></c>");
                    break;
                case DateOnly date:
                    // Excel lưu ngày là số ngày tính từ 30/12/1899.
                    int serial = date.DayNumber - new DateOnly(1899, 12, 30).DayNumber;
                    sb.Append($"<c r=\"{reference}\" s=\"3\"><v>{serial}</v></c>");
                    break;
                default:
                    sb.Append($"<c r=\"{reference}\" t=\"inlineStr\"{(header ? " s=\"1\"" : string.Empty)}><is><t xml:space=\"preserve\">{Escape(cells[c]!.ToString()!)}</t></is></c>");
                    break;
            }
        }

        sb.Append("</row>");
    }

    /// <summary>0 → A, 25 → Z, 26 → AA.</summary>
    private static string ColumnName(int index)
    {
        string name = string.Empty;
        for (int n = index + 1; n > 0; n = (n - 1) / 26)
        {
            name = (char)('A' + ((n - 1) % 26)) + name;
        }

        return name;
    }

    private static string SafeSheetName(string name)
    {
        string cleaned = new(name.Where(ch => !"[]:*?/\\".Contains(ch)).ToArray());
        return cleaned.Length > 31 ? cleaned[..31] : cleaned;
    }

    private static string Escape(string text)
    {
        // Bỏ ký tự điều khiển mà XML không cho phép, rồi thoát &, <, >, ".
        string clean = new(text.Where(ch => ch == '\t' || ch == '\n' || ch == '\r' || ch >= ' ').ToArray());
        return SecurityElement.Escape(clean);
    }

    private sealed record Sheet(string Name, IReadOnlyList<string> Headers, List<object?[]> Rows, double[]? ColumnWidths);
}
