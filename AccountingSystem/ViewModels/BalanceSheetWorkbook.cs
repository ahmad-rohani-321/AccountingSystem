using System.Globalization;
using System.IO.Compression;
using System.Xml;

namespace AccountingSystem.ViewModels;

internal static class BalanceSheetWorkbook
{
    private const string Spreadsheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    public static byte[] Create(string currency, BalanceSheetSnapshot opening, BalanceSheetSnapshot closing)
    {
        var snapshots = opening == null ? new[] { closing } : new[] { opening, closing };
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            WritePart(archive, "[Content_Types].xml", """
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                </Types>
                """);
            WritePart(archive, "_rels/.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);
            WritePart(archive, "xl/workbook.xml", """
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <sheets><sheet name="Balance Sheet" sheetId="1" r:id="rId1"/></sheets>
                </workbook>
                """);
            WritePart(archive, "xl/_rels/workbook.xml.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                </Relationships>
                """);
            using var stream = archive.CreateEntry("xl/worksheets/sheet1.xml").Open();
            using var writer = XmlWriter.Create(stream);
            writer.WriteStartElement("worksheet", Spreadsheet);
            writer.WriteStartElement("sheetViews", Spreadsheet);
            writer.WriteStartElement("sheetView", Spreadsheet);
            writer.WriteAttributeString("workbookViewId", "0");
            writer.WriteAttributeString("rightToLeft", "1");
            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.WriteStartElement("sheetData", Spreadsheet);

            void Row(params object[] values)
            {
                writer.WriteStartElement("row", Spreadsheet);
                foreach (var value in values)
                {
                    writer.WriteStartElement("c", Spreadsheet);
                    if (value is decimal amount)
                    {
                        writer.WriteElementString("v", Spreadsheet, amount.ToString(CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        writer.WriteAttributeString("t", "inlineStr");
                        writer.WriteStartElement("is", Spreadsheet);
                        writer.WriteElementString("t", Spreadsheet, value?.ToString() ?? "");
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }

            var calendar = new PersianCalendar();
            Row("بیلانس شیټ", currency);
            foreach (var snapshot in snapshots)
            {
                var date = snapshot.Date;
                Row();
                Row(snapshot == closing ? "پای" : "پیل",
                    $"{calendar.GetYear(date):0000}-{calendar.GetMonth(date):00}-{calendar.GetDayOfMonth(date):00}",
                    date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                Row("برخه", "ډول", "کوډ", "حساب", "مقدار");
                foreach (var section in snapshot.Rows.GroupBy(x => x.Section))
                {
                    var title = section.Key switch
                    {
                        "assets" => "شتمنۍ",
                        "liabilities" => "پورونه",
                        _ => "د مالکانو حقوق"
                    };
                    foreach (var group in section.GroupBy(x => x.Group))
                    {
                        foreach (var line in group) Row(title, group.Key, line.Code, line.Name, line.Amount);
                        Row(title, group.Key, "", "فرعي مجموعه", group.Sum(x => x.Amount));
                    }
                }
                Row("شتمنۍ", "", "", "مجموعه", snapshot.Assets);
                Row("پورونه", "", "", "مجموعه", snapshot.Liabilities);
                Row("د مالکانو حقوق", "", "", "مجموعه", snapshot.Equity);
                Row("پورونه او د مالکانو حقوق", "", "", "مجموعه", snapshot.LiabilitiesAndEquity);
                Row("توپیر", "", "", "", snapshot.Difference);
                foreach (var warning in snapshot.Warnings) Row(warning);
            }
            writer.WriteEndElement();
            writer.WriteEndElement();
        }
        return output.ToArray();
    }

    private static void WritePart(ZipArchive archive, string name, string xml)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name).Open());
        writer.Write(xml);
    }
}
