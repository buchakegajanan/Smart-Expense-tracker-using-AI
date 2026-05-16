using ClosedXML.Excel;
using iTextSharp.text;
using iTextSharp.text.pdf;
using ExpenseTrackerAPI.DTOs;

namespace ExpenseTrackerAPI.Services;

public interface IReportService
{
    byte[] GenerateExcel(IEnumerable<ExpenseDto> expenses, string userName);
    byte[] GeneratePdf(IEnumerable<ExpenseDto> expenses, string userName, string period);
}

public class ReportService : IReportService
{
    public byte[] GenerateExcel(IEnumerable<ExpenseDto> expenses, string userName)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Expenses");

        // Header styling
        var headers = new[] { "Date", "Title", "Category", "Amount", "Currency", "Payment Method", "Description" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1a1a2e");
            cell.Style.Font.FontColor = XLColor.White;
        }

        int row = 2;
        foreach (var e in expenses)
        {
            ws.Cell(row, 1).Value = e.ExpenseDate.ToString("yyyy-MM-dd");
            ws.Cell(row, 2).Value = e.Title;
            ws.Cell(row, 3).Value = e.Category?.Name ?? e.AiCategory ?? "Others";
            ws.Cell(row, 4).Value = (double)e.Amount;
            ws.Cell(row, 5).Value = e.Currency;
            ws.Cell(row, 6).Value = e.PaymentMethod;
            ws.Cell(row, 7).Value = e.Description ?? "";
            if (row % 2 == 0)
                ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#f8f9fa");
            row++;
        }

        ws.Columns().AdjustToContents();

        // Summary sheet
        var summary = wb.Worksheets.Add("Summary");
        summary.Cell(1, 1).Value = $"Expense Report - {userName}";
        summary.Cell(1, 1).Style.Font.Bold = true;
        summary.Cell(1, 1).Style.Font.FontSize = 14;
        summary.Cell(2, 1).Value = $"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}";
        summary.Cell(3, 1).Value = "Total Expenses:";
        summary.Cell(3, 2).Value = expenses.Count();
        summary.Cell(4, 1).Value = "Total Amount:";
        summary.Cell(4, 2).Value = (double)expenses.Sum(e => e.Amount);
        summary.Cell(4, 2).Style.NumberFormat.Format = "#,##0.00";

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] GeneratePdf(IEnumerable<ExpenseDto> expenses, string userName, string period)
    {
        using var ms = new MemoryStream();
        var doc = new Document(PageSize.A4.Rotate(), 20, 20, 30, 30);
        PdfWriter.GetInstance(doc, ms);
        doc.Open();

        var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16, new BaseColor(26, 26, 46));
        var headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, new BaseColor(255, 255, 255));
        var cellFont = FontFactory.GetFont(FontFactory.HELVETICA, 8, new BaseColor(64, 64, 64));

        doc.Add(new Paragraph($"Expense Report — {userName}", titleFont));
        doc.Add(new Paragraph($"Period: {period}  |  Generated: {DateTime.Now:yyyy-MM-dd}", cellFont));
        doc.Add(new Paragraph($"Total: {expenses.Sum(e => e.Amount):N2}  |  Count: {expenses.Count()}", cellFont));
        doc.Add(new Paragraph(" "));

        var table = new PdfPTable(6) { WidthPercentage = 100 };
        table.SetWidths(new float[] { 15, 30, 20, 12, 12, 11 });

        var headerBg = new BaseColor(26, 26, 46);
        foreach (var h in new[] { "Date", "Title", "Category", "Amount", "Payment", "Currency" })
        {
            var cell = new PdfPCell(new Phrase(h, headerFont))
            {
                BackgroundColor = headerBg,
                Padding = 6,
                HorizontalAlignment = Element.ALIGN_CENTER
            };
            table.AddCell(cell);
        }

        bool alt = false;
        foreach (var e in expenses)
        {
            var bg = alt ? new BaseColor(248, 249, 250) : new BaseColor(255, 255, 255);
            foreach (var val in new[]
            {
                e.ExpenseDate.ToString("yyyy-MM-dd"),
                e.Title,
                e.Category?.Name ?? e.AiCategory ?? "Others",
                $"{e.Amount:N2}",
                e.PaymentMethod,
                e.Currency
            })
            {
                table.AddCell(new PdfPCell(new Phrase(val, cellFont))
                    { BackgroundColor = bg, Padding = 5 });
            }
            alt = !alt;
        }

        doc.Add(table);
        doc.Close();
        return ms.ToArray();
    }
}
