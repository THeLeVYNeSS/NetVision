using System.IO.Compression;
using System.Text;
using NetVision.Models;

namespace NetVision.Services;

// Creates a valid minimal .xlsx workbook using only .NET built-in libraries.
public static class ExcelExporter
{
    public static void Export(string path, IReadOnlyList<NetworkDevice> devices)
    {
        using var fileStream = File.Create(path);
        using var archive = new ZipArchive(fileStream, ZipArchiveMode.Create);

        Add(archive, "[Content_Types].xml", """
            <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
              <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
              <Default Extension="xml" ContentType="application/xml"/>
              <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
              <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
            </Types>
            """);

        Add(archive, "_rels/.rels", """
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
              <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
            </Relationships>
            """);

        Add(archive, "xl/workbook.xml", """
            <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
              <sheets><sheet name="Network devices" sheetId="1" r:id="rId1"/></sheets>
            </workbook>
            """);

        Add(archive, "xl/_rels/workbook.xml.rels", """
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
              <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
            </Relationships>
            """);

        var rows = new List<string[]>
        {
            new[] { "IP address", "Hostname", "MAC address", "Vendor", "Device type", "Status", "Ping (ms)", "Open ports", "Last seen", "Notes" }
        };

        rows.AddRange(devices.Select(device => new[]
        {
            device.IpAddress,
            device.Hostname,
            device.MacAddress,
            device.Vendor,
            device.DeviceType,
            device.Status,
            device.PingMs?.ToString() ?? string.Empty,
            device.PortsText,
            device.LastSeen.ToString("yyyy-MM-dd HH:mm:ss"),
            device.Notes
        }));

        var worksheet = new StringBuilder();
        worksheet.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        worksheet.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var excelRow = rowIndex + 1;
            worksheet.Append($"<row r=\"{excelRow}\">");

            for (var columnIndex = 0; columnIndex < rows[rowIndex].Length; columnIndex++)
            {
                var cellValue = EscapeXml(rows[rowIndex][columnIndex]);
                worksheet.Append($"<c r=\"{GetColumnName(columnIndex)}{excelRow}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{cellValue}</t></is></c>");
            }

            worksheet.Append("</row>");
        }

        worksheet.Append("</sheetData></worksheet>");
        Add(archive, "xl/worksheets/sheet1.xml", worksheet.ToString());
    }

    private static string GetColumnName(int index)
    {
        var name = string.Empty;
        do
        {
            name = (char)('A' + index % 26) + name;
            index = index / 26 - 1;
        }
        while (index >= 0);

        return name;
    }

    private static string EscapeXml(string value) =>
        System.Security.SecurityElement.Escape(value) ?? string.Empty;

    private static void Add(ZipArchive archive, string entryName, string content)
    {
        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.Write(content);
    }
}