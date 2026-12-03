using System.IO.Compression;
using System.Text;
using System.Xml;
using NetVision.Models;

namespace NetVision.Services;

// Creates a valid minimal .xlsx workbook using only .NET built-in libraries.
public static class ExcelExporter
{
    public static void Export(string path, IReadOnlyList<NetworkDevice> devices)
    {
        using var fs = File.Create(path);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create);
        Add(zip, "[Content_Types].xml", """
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
<Default Extension="xml" ContentType="application/xml"/>
<Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
<Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
</Types>""");
        Add(zip, "_rels/.rels", """
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
</Relationships>""");
        Add(zip, "xl/workbook.xml", """
<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
<sheets><sheet name="Network devices" sheetId="1" r:id="rId1"/></sheets></workbook>""");
        Add(zip, "xl/_rels/workbook.xml.rels", """
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
</Relationships>""");
        var rows = new List<string[]>
        {
            ["IP address","Hostname","MAC address","Vendor","Device type","Status","Ping (ms)","Open ports","Last seen","Notes"]
        };
        rows.AddRange(devices.Select(d => new[] { d.IpAddress,d.Hostname,d.MacAddress,d.Vendor,d.DeviceType,d.Status,d.PingMs?.ToString() ?? "",d.PortsText,d.LastSeen.ToString("yyyy-MM-dd HH:mm:ss"),d.Notes }));
        var sb = new StringBuilder();
        sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>""");
        for (int r = 0; r < rows.Count; r++)
        {
            sb.Append($"<row r=\"{r+1}\">");
            for (int c = 0; c < rows[r].Length; c++)
            {
                string cell = SecurityElementEscape(rows[r][c]);
                sb.Append($"<c r=\"{Col(c)}{r+1}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{cell}</t></is></c>");
            }
            sb.Append("</row>");
        }
        sb.Append("</sheetData></worksheet>");
        Add(zip, "xl/worksheets/sheet1.xml", sb.ToString());
    }
    private static string Col(int n) { string s=""; do { s=(char)('A'+n%26)+s; n=n/26-1; } while(n>=0); return s; }
    private static string SecurityElementEscape(string s) => System.Security.SecurityElement.Escape(s) ?? "";
    private static void Add(ZipArchive zip, string name, string content)
    {
        var e = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var w = new StreamWriter(e.Open(), new UTF8Encoding(false));
        w.Write(content);
    }
}