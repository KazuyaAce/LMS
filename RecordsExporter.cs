using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace LMS
{
    /// <summary>
    /// Exports transaction records to genuine Excel (.xlsx) or PDF (.pdf) files
    /// without requiring external NuGet dependencies.
    /// </summary>
    internal static class RecordsExporter
    {
        private sealed class ExportColumn
        {
            public string SourceName;
            public string Header;
            public double ExcelWidth;
            public float PdfWidth;
            public bool IsDate;
        }

        private static readonly ExportColumn[] Columns = new ExportColumn[]
        {
            new ExportColumn { SourceName = "Student_ID", Header = "ID", ExcelWidth = 16, PdfWidth = 76 },
            new ExportColumn { SourceName = "Borrower Name", Header = "Borrower Name", ExcelWidth = 24, PdfWidth = 128 },
            new ExportColumn { SourceName = "Book Title", Header = "Book Title", ExcelWidth = 30, PdfWidth = 185 },
            new ExportColumn { SourceName = "Borrow Date", Header = "Borrow Date", ExcelWidth = 14, PdfWidth = 66, IsDate = true },
            new ExportColumn { SourceName = "Due Date", Header = "Due Date", ExcelWidth = 14, PdfWidth = 66, IsDate = true },
            new ExportColumn { SourceName = "Return Date", Header = "Return Date", ExcelWidth = 14, PdfWidth = 66, IsDate = true },
            new ExportColumn { SourceName = "Lost_Date", Header = "Lost Date", ExcelWidth = 14, PdfWidth = 66, IsDate = true },
            new ExportColumn { SourceName = "Status", Header = "Status", ExcelWidth = 16, PdfWidth = 78 },
            new ExportColumn { SourceName = "Return_Notes", Header = "Notes", ExcelWidth = 28, PdfWidth = 0 },
            new ExportColumn { SourceName = "ContactNumber", Header = "Contact", ExcelWidth = 16, PdfWidth = 0 }
        };

        public static void ExportToExcel(string filePath, DataTable table, string subtitle)
        {
            if (table == null) throw new ArgumentNullException(nameof(table));

            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

            XElement colsEl = new XElement(ns + "cols");
            for (int i = 0; i < Columns.Length; i++)
            {
                colsEl.Add(new XElement(ns + "col",
                    new XAttribute("min", i + 1),
                    new XAttribute("max", i + 1),
                    new XAttribute("width", Columns[i].ExcelWidth.ToString(CultureInfo.InvariantCulture)),
                    new XAttribute("customWidth", "1")));
            }

            XElement sheetData = new XElement(ns + "sheetData");
            int rowNumber = 1;

            // Title row
            sheetData.Add(BuildExcelRow(ns, rowNumber++, new[] { "Library Transaction Records" }, styleIndex: 2));
            sheetData.Add(BuildExcelRow(ns, rowNumber++, new[]
            {
                "Backup Date: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) +
                (string.IsNullOrWhiteSpace(subtitle) ? "" : " | " + subtitle)
            }, styleIndex: 0));
            rowNumber++; // blank spacer row

            // Header row
            string[] headers = new string[Columns.Length];
            for (int i = 0; i < Columns.Length; i++) headers[i] = Columns[i].Header;
            sheetData.Add(BuildExcelRow(ns, rowNumber++, headers, styleIndex: 1));

            // Data rows
            foreach (DataRow dr in table.Rows)
            {
                string[] values = new string[Columns.Length];
                for (int i = 0; i < Columns.Length; i++)
                {
                    values[i] = FormatCellValue(dr, Columns[i], "yyyy-MM-dd");
                }
                sheetData.Add(BuildExcelRow(ns, rowNumber++, values, styleIndex: 0));
            }

            XDocument sheetDoc = new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement(ns + "worksheet",
                    new XElement(ns + "sheetViews",
                        new XElement(ns + "sheetView",
                            new XAttribute("workbookViewId", "0"),
                            new XElement(ns + "pane",
                                new XAttribute("ySplit", "4"),
                                new XAttribute("topLeftCell", "A5"),
                                new XAttribute("activePane", "bottomLeft"),
                                new XAttribute("state", "frozen")))),
                    colsEl,
                    sheetData));

            using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                WriteZipEntry(zip, "[Content_Types].xml", BuildContentTypesXml());
                WriteZipEntry(zip, "_rels/.rels", BuildRootRelsXml());
                WriteZipEntry(zip, "xl/workbook.xml", BuildWorkbookXml());
                WriteZipEntry(zip, "xl/_rels/workbook.xml.rels", BuildWorkbookRelsXml());
                WriteZipEntry(zip, "xl/styles.xml", BuildStylesXml());
                WriteZipEntry(zip, "xl/worksheets/sheet1.xml", sheetDoc.ToString(SaveOptions.DisableFormatting));
            }
        }

        public static void ExportToPdf(string filePath, DataTable table, string subtitle)
        {
            if (table == null) throw new ArgumentNullException(nameof(table));

            List<ExportColumn> pdfCols = new List<ExportColumn>();
            foreach (ExportColumn col in Columns)
            {
                if (col.PdfWidth > 0) pdfCols.Add(col);
            }

            // Landscape A4: 842 x 595 pt
            const float pageWidth = 842f;
            const float pageHeight = 595f;
            const float marginLeft = 36f;
            const float marginRight = 36f;
            const float topStart = 550f;
            const float bottomLimit = 46f;
            const float rowHeight = 18f;
            const float headerHeight = 22f;

            float tableWidth = 0f;
            foreach (ExportColumn col in pdfCols) tableWidth += col.PdfWidth;

            int rowsPerPage = Math.Max(1, (int)((topStart - 46f - headerHeight - bottomLimit) / rowHeight));
            int totalRows = table.Rows.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalRows / (double)rowsPerPage));

            List<string> pageStreams = new List<string>();
            string generatedText = "Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) +
                                   (string.IsNullOrWhiteSpace(subtitle) ? "" : " | " + subtitle);

            for (int page = 0; page < totalPages; page++)
            {
                StringBuilder sb = new StringBuilder();
                float y = topStart;

                // Title & subtitle
                AppendPdfText(sb, "F2", 14f, marginLeft, y, "Library Transaction Records", 0.184f, 0.310f, 0.263f);
                y -= 16f;
                AppendPdfText(sb, "F1", 8.5f, marginLeft, y, generatedText, 0.35f, 0.32f, 0.28f);
                y -= 16f;

                // Table header bar
                float headerBottom = y - headerHeight;
                sb.AppendFormat(CultureInfo.InvariantCulture,
                    "0.184 0.310 0.263 rg {0:F2} {1:F2} {2:F2} {3:F2} re f\n",
                    marginLeft, headerBottom, tableWidth, headerHeight);

                float x = marginLeft;
                foreach (ExportColumn col in pdfCols)
                {
                    AppendPdfText(sb, "F2", 8.5f, x + 4f, headerBottom + 7f, col.Header, 1f, 1f, 1f);
                    x += col.PdfWidth;
                }

                y = headerBottom;
                int startRow = page * rowsPerPage;
                int endRow = Math.Min(totalRows, startRow + rowsPerPage);

                if (totalRows == 0)
                {
                    AppendPdfText(sb, "F1", 9f, marginLeft + 4f, y - 16f, "No records matched the current view.", 0.35f, 0.32f, 0.28f);
                }
                else
                {
                    for (int r = startRow; r < endRow; r++)
                    {
                        float rowBottom = y - rowHeight;
                        if ((r - startRow) % 2 == 1)
                        {
                            sb.AppendFormat(CultureInfo.InvariantCulture,
                                "0.972 0.957 0.925 rg {0:F2} {1:F2} {2:F2} {3:F2} re f\n",
                                marginLeft, rowBottom, tableWidth, rowHeight);
                        }

                        // Row divider line
                        sb.AppendFormat(CultureInfo.InvariantCulture,
                            "0.867 0.827 0.749 RG 0.5 w {0:F2} {1:F2} m {2:F2} {1:F2} l S\n",
                            marginLeft, rowBottom, marginLeft + tableWidth);

                        DataRow dr = table.Rows[r];
                        x = marginLeft;
                        foreach (ExportColumn col in pdfCols)
                        {
                            string cellText = FormatCellValue(dr, col, "dd/MM/yy");
                            int maxChars = Math.Max(4, (int)((col.PdfWidth - 8f) / 4.6f));
                            if (cellText.Length > maxChars)
                            {
                                cellText = cellText.Substring(0, maxChars - 3) + "...";
                            }

                            bool isStatus = col.SourceName == "Status";
                            float cr = 0.169f, cg = 0.149f, cb = 0.125f;
                            if (isStatus)
                            {
                                GetPdfStatusColor(cellText, out cr, out cg, out cb);
                            }

                            AppendPdfText(sb, isStatus ? "F2" : "F1", 8f, x + 4f, rowBottom + 5.5f, cellText, cr, cg, cb);
                            x += col.PdfWidth;
                        }

                        y = rowBottom;
                    }
                }

                // Footer
                string pageLabel = string.Format(CultureInfo.InvariantCulture, "Page {0} of {1}   ({2} record(s))", page + 1, totalPages, totalRows);
                AppendPdfText(sb, "F1", 8f, pageWidth - marginRight - 140f, 24f, pageLabel, 0.45f, 0.42f, 0.37f);

                pageStreams.Add(sb.ToString());
            }

            WritePdfDocument(filePath, pageWidth, pageHeight, pageStreams);
        }

        private static string FormatCellValue(DataRow dr, ExportColumn col, string dateFormat)
        {
            if (!dr.Table.Columns.Contains(col.SourceName)) return string.Empty;
            object val = dr[col.SourceName];
            if (val == null || val == DBNull.Value) return col.IsDate ? "-" : string.Empty;

            if (col.IsDate)
            {
                DateTime dt;
                if (DateTime.TryParse(val.ToString(), out dt))
                {
                    return dt.ToString(dateFormat, CultureInfo.InvariantCulture);
                }
            }

            return val.ToString().Trim();
        }

        private static XElement BuildExcelRow(XNamespace ns, int rowIndex, string[] values, int styleIndex)
        {
            XElement row = new XElement(ns + "row", new XAttribute("r", rowIndex));
            for (int c = 0; c < values.Length; c++)
            {
                string cellRef = GetExcelColumnName(c) + rowIndex.ToString(CultureInfo.InvariantCulture);
                string cleaned = StripInvalidXmlChars(values[c] ?? string.Empty);

                XElement cell = new XElement(ns + "c",
                    new XAttribute("r", cellRef),
                    new XAttribute("t", "inlineStr"),
                    styleIndex > 0 ? new XAttribute("s", styleIndex) : null,
                    new XElement(ns + "is",
                        new XElement(ns + "t",
                            cleaned.StartsWith(" ") || cleaned.EndsWith(" ")
                                ? new XAttribute(XNamespace.Xml + "space", "preserve")
                                : null,
                            cleaned)));
                row.Add(cell);
            }
            return row;
        }

        private static string GetExcelColumnName(int zeroBasedIndex)
        {
            int dividend = zeroBasedIndex + 1;
            string name = string.Empty;
            while (dividend > 0)
            {
                int modulo = (dividend - 1) % 26;
                name = Convert.ToChar(65 + modulo) + name;
                dividend = (dividend - modulo) / 26;
            }
            return name;
        }

        private static string StripInvalidXmlChars(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            StringBuilder sb = new StringBuilder(input.Length);
            foreach (char ch in input)
            {
                if (ch == '\t' || ch == '\n' || ch == '\r' || (ch >= 0x20 && ch <= 0xFFFD))
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }

        private static void WriteZipEntry(ZipArchive zip, string entryName, string content)
        {
            ZipArchiveEntry entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
            using (StreamWriter writer = new StreamWriter(entry.Open(), new UTF8Encoding(false)))
            {
                writer.Write(content);
            }
        }

        private static string BuildContentTypesXml()
        {
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
                   "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                   "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                   "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                   "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                   "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                   "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                   "</Types>";
        }

        private static string BuildRootRelsXml()
        {
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
                   "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                   "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                   "</Relationships>";
        }

        private static string BuildWorkbookXml()
        {
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
                   "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" " +
                   "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                   "<sheets><sheet name=\"Records\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
                   "</workbook>";
        }

        private static string BuildWorkbookRelsXml()
        {
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
                   "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                   "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                   "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                   "</Relationships>";
        }

        private static string BuildStylesXml()
        {
            // Style 0 = normal, Style 1 = table header (white bold on library green), Style 2 = title (bold 14pt)
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
                   "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
                   "<fonts count=\"3\">" +
                   "<font><sz val=\"10\"/><name val=\"Calibri\"/></font>" +
                   "<font><b/><sz val=\"10\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/></font>" +
                   "<font><b/><sz val=\"14\"/><color rgb=\"FF2F4F43\"/><name val=\"Calibri\"/></font>" +
                   "</fonts>" +
                   "<fills count=\"3\">" +
                   "<fill><patternFill patternType=\"none\"/></fill>" +
                   "<fill><patternFill patternType=\"gray125\"/></fill>" +
                   "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF2F4F43\"/></patternFill></fill>" +
                   "</fills>" +
                   "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
                   "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                   "<cellXfs count=\"3\">" +
                   "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
                   "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/>" +
                   "<xf numFmtId=\"0\" fontId=\"2\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
                   "</cellXfs>" +
                   "</styleSheet>";
        }

        private static void GetPdfStatusColor(string status, out float r, out float g, out float b)
        {
            switch (status)
            {
                case "Returned":
                case "Lost (Returned)":
                    r = 0.137f; g = 0.294f; b = 0.216f;
                    return;
                case "Lost":
                    r = 0.569f; g = 0.149f; b = 0.149f;
                    return;
                case "Overdue":
                    r = 0.659f; g = 0.361f; b = 0.047f;
                    return;
                case "Borrowed":
                    r = 0.125f; g = 0.322f; b = 0.518f;
                    return;
                default:
                    r = 0.169f; g = 0.149f; b = 0.125f;
                    return;
            }
        }

        private static void AppendPdfText(StringBuilder sb, string fontKey, float fontSize, float x, float y, string text, float r, float g, float b)
        {
            sb.AppendFormat(CultureInfo.InvariantCulture,
                "BT /{0} {1:F1} Tf {2:F3} {3:F3} {4:F3} rg {5:F2} {6:F2} Td ({7}) Tj ET\n",
                fontKey, fontSize, r, g, b, x, y, EscapePdfText(text));
        }

        private static string EscapePdfText(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            StringBuilder sb = new StringBuilder(input.Length);
            foreach (char ch in input)
            {
                if (ch == '\\' || ch == '(' || ch == ')')
                {
                    sb.Append('\\').Append(ch);
                }
                else if (ch >= 32 && ch <= 126)
                {
                    sb.Append(ch);
                }
                else if (ch >= 160 && ch <= 255)
                {
                    sb.Append(ch);
                }
                else
                {
                    sb.Append('?');
                }
            }
            return sb.ToString();
        }

        private static void WritePdfDocument(string filePath, float pageWidth, float pageHeight, List<string> pageStreams)
        {
            Encoding winAnsi = Encoding.GetEncoding(1252);
            List<byte[]> objects = new List<byte[]>();

            // Object 1: Catalog, Object 2: Pages, Object 3: Helvetica, Object 4: Helvetica-Bold
            int pageCount = pageStreams.Count;
            StringBuilder kids = new StringBuilder();
            for (int i = 0; i < pageCount; i++)
            {
                int pageObjNum = 5 + i * 2;
                kids.Append(pageObjNum).Append(" 0 R ");
            }

            objects.Add(winAnsi.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"));
            objects.Add(winAnsi.GetBytes(string.Format(CultureInfo.InvariantCulture,
                "<< /Type /Pages /Kids [ {0}] /Count {1} >>", kids.ToString(), pageCount)));
            objects.Add(winAnsi.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"));
            objects.Add(winAnsi.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"));

            for (int i = 0; i < pageCount; i++)
            {
                int contentObjNum = 6 + i * 2;
                byte[] streamBytes = winAnsi.GetBytes(pageStreams[i]);

                string pageDict = string.Format(CultureInfo.InvariantCulture,
                    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0:F0} {1:F0}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {2} 0 R >>",
                    pageWidth, pageHeight, contentObjNum);
                objects.Add(winAnsi.GetBytes(pageDict));

                string streamHeader = string.Format(CultureInfo.InvariantCulture, "<< /Length {0} >>\nstream\n", streamBytes.Length);
                byte[] headerBytes = winAnsi.GetBytes(streamHeader);
                byte[] footerBytes = winAnsi.GetBytes("\nendstream");
                byte[] fullStreamObj = new byte[headerBytes.Length + streamBytes.Length + footerBytes.Length];
                Buffer.BlockCopy(headerBytes, 0, fullStreamObj, 0, headerBytes.Length);
                Buffer.BlockCopy(streamBytes, 0, fullStreamObj, headerBytes.Length, streamBytes.Length);
                Buffer.BlockCopy(footerBytes, 0, fullStreamObj, headerBytes.Length + streamBytes.Length, footerBytes.Length);
                objects.Add(fullStreamObj);
            }

            using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] pdfHeader = Encoding.ASCII.GetBytes("%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");
                fs.Write(pdfHeader, 0, pdfHeader.Length);

                List<long> offsets = new List<long>(objects.Count);
                for (int i = 0; i < objects.Count; i++)
                {
                    offsets.Add(fs.Position);
                    byte[] objStart = Encoding.ASCII.GetBytes((i + 1).ToString(CultureInfo.InvariantCulture) + " 0 obj\n");
                    byte[] objEnd = Encoding.ASCII.GetBytes("\nendobj\n");
                    fs.Write(objStart, 0, objStart.Length);
                    fs.Write(objects[i], 0, objects[i].Length);
                    fs.Write(objEnd, 0, objEnd.Length);
                }

                long xrefStart = fs.Position;
                StringBuilder xref = new StringBuilder();
                xref.AppendFormat(CultureInfo.InvariantCulture, "xref\n0 {0}\n", objects.Count + 1);
                xref.Append("0000000000 65535 f \n");
                foreach (long off in offsets)
                {
                    xref.AppendFormat(CultureInfo.InvariantCulture, "{0:D10} 00000 n \n", off);
                }
                xref.AppendFormat(CultureInfo.InvariantCulture,
                    "trailer\n<< /Size {0} /Root 1 0 R >>\nstartxref\n{1}\n%%EOF\n",
                    objects.Count + 1, xrefStart);

                byte[] xrefBytes = Encoding.ASCII.GetBytes(xref.ToString());
                fs.Write(xrefBytes, 0, xrefBytes.Length);
            }
        }
    }
}

