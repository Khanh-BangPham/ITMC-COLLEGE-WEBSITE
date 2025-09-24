using System.Collections.Generic;
using System.IO;
using ClosedXML.Excel;

namespace ITMCollegeWebsite.Utilities
{
    public static class ExcelExporter
    {
        public static byte[] Export(string sheetName, IEnumerable<(string header, string value)[]> rows)
        {
            using var wb = new XLWorkbook();
            var ws = wb.AddWorksheet(sheetName);
            int rowIndex = 1;
            bool headerWritten = false;
            foreach (var row in rows)
            {
                int col = 1;
                if (!headerWritten)
                {
                    foreach (var (header, _) in row)
                    {
                        ws.Cell(rowIndex, col++).Value = header;
                    }
                    headerWritten = true;
                    rowIndex++;
                    col = 1;
                }
                foreach (var (_, value) in row)
                {
                    ws.Cell(rowIndex, col++).Value = value;
                }
                rowIndex++;
            }
            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }
    }
}


