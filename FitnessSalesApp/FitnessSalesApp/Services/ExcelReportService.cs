using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using FitnessSalesApp.Models;

namespace FitnessSalesApp.Services
{
    public class ExcelReportService
    {
        public static void UpdateDailyReport(List<DailySalesSummary> sales, string notes)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string filePath = Path.Combine(desktop, "FitnessSales_Report.xlsx");

            // Open workbook only once
            using (var workbook = GetWorkbook(filePath))
            {

                // Sheet name for today
                string sheetName = DateTime.Today.ToString("yyyy-MM-dd");

                // Worksheet variable
                IXLWorksheet worksheet;

                // Try get today's sheet, create if missing
                if (!workbook.Worksheets.TryGetWorksheet(sheetName, out worksheet))
                {
                    worksheet = workbook.Worksheets.Add(sheetName);
                    InitializeSheet(worksheet);
                }

                // DEBUG
                System.Diagnostics.Debug.WriteLine($"Saving to sheet: {sheetName}, file: {filePath}");

                // TODO: Write your sales data here

                // Save workbook
                workbook.Save();
                // 2. Map existing rows to avoid duplicates within the SAME day
                // Key format: "ProductName|PaymentStatus|ClientName"

                var rowMap = new Dictionary<string, IXLRangeRow>();
                var rows = worksheet.RangeUsed()?.RowsUsed().Skip(1); // Skip header

                if (rows != null)
                {
                    foreach (var row in rows)
                    {
                        if (row.CellCount() < 5) continue;

                        string pName = row.Cell(1).GetString();
                        string status = row.Cell(5).GetString();
                        string clientName = row.CellCount() >= 7 ? row.Cell(7).GetString() : "";

                        string key;
                        if (status.Equals("Paid", StringComparison.OrdinalIgnoreCase))
                        {
                            key = $"{pName}|Paid|";
                        }
                        else
                        {
                            key = $"{pName}|{status}|{clientName}";
                        }

                        if (!rowMap.ContainsKey(key))
                        {
                            rowMap[key] = row;
                        }
                    }
                }

                // 3. Upsert Sales Data
                int nextRow = worksheet.LastRowUsed()?.RowNumber() + 1 ?? 2;

                foreach (var item in sales)
                {
                    string status = item.IsPaidLater ? "Pay Later" : "Paid";
                    string clientName = item.ClientName ?? "";

                    string key;
                    if (!item.IsPaidLater)
                    {
                        key = $"{item.ProductName}|Paid|";
                    }
                    else
                    {
                        key = $"{item.ProductName}|{status}|{clientName}";
                    }

                    if (rowMap.TryGetValue(key, out var existingRow))
                    {
                        // Update existing row (Overwrite with latest cumulative values)
                        existingRow.Cell(2).Value = item.TotalQuantity;
                        existingRow.Cell(3).Value = item.UnitPrice;
                        existingRow.Cell(4).Value = item.TotalPrice;
                    }
                    else
                    {
                        // Insert new row
                        worksheet.Cell(nextRow, 1).Value = item.ProductName;
                        worksheet.Cell(nextRow, 2).Value = item.TotalQuantity;
                        worksheet.Cell(nextRow, 3).Value = item.UnitPrice;
                        worksheet.Cell(nextRow, 4).Value = item.TotalPrice;
                        worksheet.Cell(nextRow, 5).Value = status;
                        worksheet.Cell(nextRow, 6).Value = "";
                        worksheet.Cell(nextRow, 7).Value = clientName;

                        // Add to map in case of duplicate keys in current list (unlikely but safe)
                        // CAST: IXLRow -> IXLRangeRow
                        rowMap[key] = worksheet.Row(nextRow).AsRange().FirstRow();

                        nextRow++;
                    }
                }

                // 4. Update Notes
                if (!string.IsNullOrWhiteSpace(notes))
                {
                    worksheet.Cell(2, 6).Value = notes;
                }

                // 5. Calculate and Update Daily Total (Strictly from Sheet Data)
                decimal dailyTotal = 0;
                var dataRows = worksheet.RangeUsed()?.RowsUsed().Skip(1);
                if (dataRows != null)
                {
                    foreach (var row in dataRows)
                    {
                        try
                        {
                            if (!row.Cell(4).IsEmpty())
                            {
                                dailyTotal += row.Cell(4).GetValue<decimal>();
                            }
                        }
                        catch { }
                    }
                }

                // Write Daily Total to fixed cell (Row 2, Col 8)
                worksheet.Cell(2, 8).Value = dailyTotal;

                // Formatting
                worksheet.Columns().AdjustToContents();
                worksheet.Column(6).Width = 40;
                Console.WriteLine("Saving...");
                Console.WriteLine("TODAY SHEET: " + sheetName);
                Console.WriteLine("SYSTEM DATE: " + DateTime.Now);
                Console.WriteLine("FILE PATH: " + filePath);
                workbook.SaveAs(filePath);
            }
        }

        private static void InitializeSheet(IXLWorksheet worksheet)
        {
            string[] headers = { "Product", "Quantity", "Unit Price", "Total Price", "Payment Status", "Notes", "Client Name", "Daily Total" };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
            }

            var headerRange = worksheet.Range(1, 1, 1, headers.Length);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        private static XLWorkbook GetWorkbook(string filePath)
        {
            if (File.Exists(filePath))
            {
                try
                {
                    return new XLWorkbook(filePath);
                }
                catch (IOException)
                {
                    throw new Exception("The Excel file is currently open. Please close it and try again.");
                }
            }
            return new XLWorkbook();
        }
    }
}
