using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace StockCafeterias.Web.Utilidades;

// Genera un archivo XLSX real sin agregar dependencias externas.
public static class ExcelExportador
{
    private const string Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    public static byte[] Crear(string[] encabezados, IEnumerable<object?[]> filas)
    {
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, true))
        {
            Agregar(zip, "[Content_Types].xml", """
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>
                """);
            Agregar(zip, "_rels/.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>
                """);
            Agregar(zip, "xl/workbook.xml", """
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Listado" sheetId="1" r:id="rId1"/></sheets></workbook>
                """);
            Agregar(zip, "xl/_rels/workbook.xml.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>
                """);
            using var salida = zip.CreateEntry("xl/worksheets/sheet1.xml").Open();
            using var xml = XmlWriter.Create(salida, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
            xml.WriteStartDocument();
            xml.WriteStartElement("worksheet", Ns);
            xml.WriteStartElement("sheetData", Ns);
            int fila = 1;
            EscribirFila(xml, fila++, encabezados.Cast<object?>());
            foreach (var datos in filas) EscribirFila(xml, fila++, datos);
            xml.WriteEndElement();
            xml.WriteEndElement();
            xml.WriteEndDocument();
        }
        return memoria.ToArray();
    }

    private static void Agregar(ZipArchive zip, string ruta, string texto)
    {
        using var escritor = new StreamWriter(zip.CreateEntry(ruta).Open(), new UTF8Encoding(false));
        escritor.Write(texto);
    }

    private static void EscribirFila(XmlWriter xml, int fila, IEnumerable<object?> datos)
    {
        xml.WriteStartElement("row", Ns);
        xml.WriteAttributeString("r", fila.ToString(CultureInfo.InvariantCulture));
        int columna = 1;
        foreach (var dato in datos)
        {
            xml.WriteStartElement("c", Ns);
            xml.WriteAttributeString("r", LetraColumna(columna++) + fila.ToString(CultureInfo.InvariantCulture));
            if (dato is byte or sbyte or short or ushort or int or uint or long or ulong or decimal or double or float)
            {
                xml.WriteElementString("v", Ns, Convert.ToString(dato, CultureInfo.InvariantCulture));
            }
            else
            {
                // Las cadenas se guardan como texto: nunca se interpretan como fórmulas.
                xml.WriteAttributeString("t", "inlineStr");
                xml.WriteStartElement("is", Ns);
                xml.WriteStartElement("t", Ns);
                xml.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
                xml.WriteString(string.Concat((dato?.ToString() ?? "").Where(c => XmlConvert.IsXmlChar(c))));
                xml.WriteEndElement();
                xml.WriteEndElement();
            }
            xml.WriteEndElement();
        }
        xml.WriteEndElement();
    }

    private static string LetraColumna(int n)
    {
        string letra = "";
        while (n > 0) { n--; letra = (char)('A' + n % 26) + letra; n /= 26; }
        return letra;
    }
}
