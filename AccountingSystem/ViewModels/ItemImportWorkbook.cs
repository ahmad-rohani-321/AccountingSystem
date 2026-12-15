using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace AccountingSystem.ViewModels;

internal static class ItemImportWorkbook
{
    internal const int MaxRows = 500;
    internal const int MaxConversions = 5;
    internal const int MaxFileSize = 5 * 1024 * 1024;
    private const int MaxXmlSize = 20 * 1024 * 1024;
    private static readonly XNamespace Spreadsheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly string[] Headers =
        ["جنس نوم", "دوهم نوم", "جنس کوډ", "سیریل نمبر", "تشریح", "د کمښت خبرتیا", "کټیګوري", "عمومي واحد"];
    private static readonly string[] PreviousHeaders =
        ["نوم", .. Headers.Skip(1),
            .. Enumerable.Range(1, MaxConversions).SelectMany(x => new[]
            {
                $"فرعي واحد {x}", $"عمومي اندازه {x}", $"فرعي اندازه {x}", $"ملاحظات {x}"
            })];

    internal static byte[] Create(IEnumerable<(int Id, string Name)> categories, IEnumerable<(int Id, string Name)> units)
    {
        var categoryOptions = GetOptions(categories);
        var unitOptions = GetOptions(units);
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            WritePart(archive, "[Content_Types].xml", """
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                  <Override PartName="/xl/worksheets/sheet2.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                  <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
                </Types>
                """);
            WritePart(archive, "_rels/.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);
            WritePart(archive, "xl/workbook.xml", $"""
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <bookViews><workbookView activeTab="0"/></bookViews>
                  <sheets>
                    <sheet name="اجناس" sheetId="1" r:id="rId1"/>
                    <sheet name="Lists" sheetId="2" state="hidden" r:id="rId3"/>
                  </sheets>
                  <definedNames>
                    <definedName name="ItemCategories">Lists!$A$1:$A${Math.Max(categoryOptions.Length, 1)}</definedName>
                    <definedName name="ItemUnits">Lists!$B$1:$B${Math.Max(unitOptions.Length, 1)}</definedName>
                  </definedNames>
                </workbook>
                """);
            WritePart(archive, "xl/_rels/workbook.xml.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
                  <Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet2.xml"/>
                </Relationships>
                """);
            WritePart(archive, "xl/styles.xml", """
                <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                  <fonts count="2">
                    <font><sz val="11"/><color rgb="FF21372D"/><name val="Calibri"/></font>
                    <font><b/><sz val="11"/><color rgb="FFFFFEF8"/><name val="Calibri"/></font>
                  </fonts>
                  <fills count="5">
                    <fill><patternFill patternType="none"/></fill>
                    <fill><patternFill patternType="gray125"/></fill>
                    <fill><patternFill patternType="solid"><fgColor rgb="FF145744"/><bgColor indexed="64"/></patternFill></fill>
                    <fill><patternFill patternType="solid"><fgColor rgb="FFFFFEF8"/><bgColor indexed="64"/></patternFill></fill>
                    <fill><patternFill patternType="solid"><fgColor rgb="FFEEEEE2"/><bgColor indexed="64"/></patternFill></fill>
                  </fills>
                  <borders count="2">
                    <border/>
                    <border><bottom style="thin"><color rgb="FFCDD9CE"/></bottom></border>
                  </borders>
                  <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
                  <cellXfs count="6">
                    <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
                    <xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
                    <xf numFmtId="0" fontId="0" fillId="3" borderId="1" xfId="0" applyFill="1" applyBorder="1" applyAlignment="1"><alignment vertical="center"/></xf>
                    <xf numFmtId="0" fontId="0" fillId="4" borderId="1" xfId="0" applyFill="1" applyBorder="1" applyAlignment="1"><alignment vertical="center"/></xf>
                    <xf numFmtId="49" fontId="0" fillId="3" borderId="1" xfId="0" applyNumberFormat="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment vertical="center"/></xf>
                    <xf numFmtId="49" fontId="0" fillId="4" borderId="1" xfId="0" applyNumberFormat="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment vertical="center"/></xf>
                  </cellXfs>
                  <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
                </styleSheet>
                """);
            var sheetData = new XElement(Spreadsheet + "sheetData", new XElement(Spreadsheet + "row",
                new XAttribute("r", 1), new XAttribute("ht", 30), new XAttribute("customHeight", 1),
                Headers.Select((value, column) => TextCell($"{(char)('A' + column)}1", value, 1))));
            for (var row = 2; row <= MaxRows + 1; row++)
            {
                sheetData.Add(new XElement(Spreadsheet + "row", new XAttribute("r", row),
                    new XAttribute("ht", 21), new XAttribute("customHeight", 1),
                    Enumerable.Range(0, Headers.Length).Select(column => new XElement(Spreadsheet + "c",
                        new XAttribute("r", $"{(char)('A' + column)}{row}"),
                        new XAttribute("s", (column is 2 or 3 ? 4 : 2) + row % 2)))));
            }

            var sheet = new XElement(Spreadsheet + "worksheet",
                new XElement(Spreadsheet + "sheetViews", new XElement(Spreadsheet + "sheetView",
                    new XAttribute("workbookViewId", 0), new XAttribute("rightToLeft", 1), new XAttribute("showGridLines", 0),
                    new XElement(Spreadsheet + "pane", new XAttribute("ySplit", 1), new XAttribute("topLeftCell", "A2"),
                        new XAttribute("activePane", "bottomLeft"), new XAttribute("state", "frozen")))),
                new XElement(Spreadsheet + "cols",
                    new[] { 25, 25, 20, 20, 35, 20, 25, 25 }.Select((width, index) => new XElement(Spreadsheet + "col",
                        new XAttribute("min", index + 1), new XAttribute("max", index + 1),
                        new XAttribute("width", width), new XAttribute("customWidth", 1)))),
                sheetData,
                new XElement(Spreadsheet + "dataValidations", new XAttribute("count", 2),
                    ListValidation($"G2:G{MaxRows + 1}", "ItemCategories", "له لېست څخه کټیګوري انتخاب کړئ."),
                    ListValidation($"H2:H{MaxRows + 1}", "ItemUnits", "له لېست څخه عمومي واحد انتخاب کړئ.")));
            WriteSheet(archive, 1, sheet);

            var lists = new XElement(Spreadsheet + "sheetData");
            for (var index = 0; index < Math.Max(categoryOptions.Length, unitOptions.Length); index++)
            {
                var row = new XElement(Spreadsheet + "row", new XAttribute("r", index + 1));
                if (index < categoryOptions.Length)
                {
                    row.Add(TextCell($"A{index + 1}", categoryOptions[index], 0));
                }
                if (index < unitOptions.Length)
                {
                    row.Add(TextCell($"B{index + 1}", unitOptions[index], 0));
                }
                lists.Add(row);
            }
            WriteSheet(archive, 2, new XElement(Spreadsheet + "worksheet", lists));
        }
        return output.ToArray();
    }

    private static string[] GetOptions(IEnumerable<(int Id, string Name)> values)
    {
        return values.Where(x => !string.IsNullOrWhiteSpace(x.Name))
            .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .SelectMany(group => group.Select(x => group.Count() == 1 ? x.Name.Trim() : $"{x.Name.Trim()} ({x.Id})"))
            .ToArray();
    }

    private static XElement TextCell(string address, string value, int style)
    {
        return new XElement(Spreadsheet + "c", new XAttribute("r", address), new XAttribute("s", style),
            new XAttribute("t", "inlineStr"), new XElement(Spreadsheet + "is", new XElement(Spreadsheet + "t", value)));
    }

    private static XElement ListValidation(string range, string definedName, string error)
    {
        return new XElement(Spreadsheet + "dataValidation", new XAttribute("type", "list"),
            new XAttribute("allowBlank", 1), new XAttribute("showErrorMessage", 1),
            new XAttribute("errorTitle", "ناسم انتخاب"), new XAttribute("error", error),
            new XAttribute("sqref", range), new XElement(Spreadsheet + "formula1", definedName));
    }

    private static void WriteSheet(ZipArchive archive, int number, XElement sheet)
    {
        using var stream = archive.CreateEntry($"xl/worksheets/sheet{number}.xml").Open();
        sheet.Save(stream);
    }

    internal static List<string[]> Read(Stream stream)
    {
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        var sharedStrings = ReadPart(archive, "xl/sharedStrings.xml")?.Root?.Elements(Spreadsheet + "si")
            .Select(x => string.Concat(x.Descendants(Spreadsheet + "t").Select(t => t.Value))).ToArray() ?? [];
        var sheet = ReadPart(archive, "xl/worksheets/sheet1.xml");
        var rows = sheet?.Root?.Element(Spreadsheet + "sheetData")?.Elements(Spreadsheet + "row");
        if (rows == null)
        {
            throw new InvalidDataException();
        }

        var result = new List<string[]>();
        var columnCount = 0;
        foreach (var row in rows)
        {
            var values = new string[PreviousHeaders.Length];
            Array.Fill(values, "");
            var column = 0;
            foreach (var cell in row.Elements(Spreadsheet + "c"))
            {
                var address = (string)cell.Attribute("r");
                if (!string.IsNullOrEmpty(address))
                {
                    column = 0;
                    foreach (var letter in address.TakeWhile(x => x is >= 'A' and <= 'Z'))
                    {
                        column = column * 26 + letter - 'A' + 1;
                        if (column > 16384)
                        {
                            throw new InvalidDataException();
                        }
                    }
                    column--;
                }

                if (column >= 0 && column < values.Length)
                {
                    var value = (string)cell.Element(Spreadsheet + "v") ?? "";
                    values[column] = ((string)cell.Attribute("t") switch
                    {
                        "s" when int.TryParse(value, out var index) && index >= 0 && index < sharedStrings.Length => sharedStrings[index],
                        "s" => throw new InvalidDataException(),
                        "inlineStr" => string.Concat(cell.Descendants(Spreadsheet + "t").Select(x => x.Value)),
                        _ => value
                    }).Trim();
                }
                column++;
            }

            if (columnCount == 0)
            {
                if (values.Take(Headers.Length).SequenceEqual(Headers) &&
                    values.Skip(Headers.Length).All(string.IsNullOrEmpty))
                {
                    columnCount = Headers.Length;
                }
                else if (values.SequenceEqual(PreviousHeaders))
                {
                    columnCount = PreviousHeaders.Length;
                }
                else
                {
                    throw new InvalidDataException();
                }
            }
            else if (values.Take(columnCount).Any(x => x.Length > 0))
            {
                if (result.Count == MaxRows)
                {
                    throw new InvalidDataException();
                }
                result.Add(values[..columnCount]);
            }
        }
        return result;
    }

    private static XDocument ReadPart(ZipArchive archive, string name)
    {
        var entry = archive.GetEntry(name);
        if (entry == null)
        {
            return null;
        }
        if (entry.Length > MaxXmlSize)
        {
            throw new InvalidDataException();
        }

        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = MaxXmlSize
        });
        return XDocument.Load(reader);
    }

    private static void WritePart(ZipArchive archive, string name, string xml)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name).Open());
        writer.Write(xml);
    }
}
