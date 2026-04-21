using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using PowerMetricsv3.Models;

namespace PowerMetricsv3.Services
{
    /// <summary>
    /// Экспорт финансовых отчётов в PDF и Excel.
    /// </summary>
    public static class ExportService
    {
        static ExportService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        // ── PDF ─────────────────────────────────────────

        public static string ExportPdf(
            string company,
            string reportType,
            List<IndicatorResult> indicators,
            double overallIndex,
            FinancialPeriod period)
        {
            string folder = GetExportFolder();
            string fileName = BuildFileName(company, reportType, "pdf");
            string path = Path.Combine(folder, fileName);

            string status = FinancialService.GetOverallStatus(overallIndex);
            string risk = FinancialService.GetRiskLevel(overallIndex);
            string periodLabel = period.PeriodLabel;

            Document.Create(doc =>
            {
                doc.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Grey.Darken3));

                    page.Header().Column(col =>
                    {
                        col.Item().Text($"PowerMetrics — {reportType}").Bold().FontSize(18).FontColor(Colors.Blue.Darken2);
                        col.Item().PaddingTop(4).Text($"Компания: {company}").FontSize(11);
                        col.Item().Text($"Период: {periodLabel}    |    Дата: {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(9).FontColor(Colors.Grey.Medium);
                        col.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                    });

                    page.Content().PaddingTop(12).Column(col =>
                    {
                        // Summary row
                        col.Item().PaddingBottom(10).Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text($"Общий индекс: {overallIndex:F0} / 100").Bold().FontSize(13);
                                c.Item().Text($"Статус: {status}    |    Риск: {risk}").FontSize(10).FontColor(Colors.Grey.Darken1);
                            });
                        });

                        // KPI table
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(cd =>
                            {
                                cd.RelativeColumn(3);   // Название
                                cd.RelativeColumn(1.2f); // Значение
                                cd.RelativeColumn(1.5f); // Норма
                                cd.RelativeColumn(1.2f); // Отклонение
                                cd.RelativeColumn(1);    // Статус
                                cd.RelativeColumn(1);    // Δ%
                            });

                            // Header
                            var headerStyle = TextStyle.Default.Bold().FontSize(9).FontColor(Colors.White);

                            table.Header(header =>
                            {
                                header.Cell().Background(Colors.Blue.Darken2).Padding(6).Text("Показатель").Style(headerStyle);
                                header.Cell().Background(Colors.Blue.Darken2).Padding(6).Text("Значение").Style(headerStyle);
                                header.Cell().Background(Colors.Blue.Darken2).Padding(6).Text("Норма").Style(headerStyle);
                                header.Cell().Background(Colors.Blue.Darken2).Padding(6).Text("Отклонение").Style(headerStyle);
                                header.Cell().Background(Colors.Blue.Darken2).Padding(6).Text("Статус").Style(headerStyle);
                                header.Cell().Background(Colors.Blue.Darken2).Padding(6).Text("Δ%").Style(headerStyle);
                            });

                            // Rows
                            bool alt = false;
                            foreach (var ind in indicators)
                            {
                                var bg = alt ? Colors.Grey.Lighten4 : Colors.White;
                                var statusColor = ind.Status switch
                                {
                                    IndicatorStatus.Normal => Colors.Green.Darken1,
                                    IndicatorStatus.Warning => Colors.Orange.Darken1,
                                    IndicatorStatus.Critical => Colors.Red.Darken1,
                                    _ => Colors.Grey.Medium
                                };

                                table.Cell().Background(bg).Padding(5).Text(ind.Name).FontSize(9);
                                table.Cell().Background(bg).Padding(5).Text(ind.ValueText).FontSize(9);
                                table.Cell().Background(bg).Padding(5).Text(ind.NormText).FontSize(9);
                                table.Cell().Background(bg).Padding(5).Text(ind.DeviationText).FontSize(9);
                                table.Cell().Background(bg).Padding(5).Text(ind.StatusText).FontSize(9).FontColor(statusColor);
                                table.Cell().Background(bg).Padding(5).Text(ind.ChangePercentText).FontSize(9);

                                alt = !alt;
                            }
                        });

                        // Conclusion
                        col.Item().PaddingTop(16).Column(c =>
                        {
                            int ok = indicators.Count(i => i.Status == IndicatorStatus.Normal);
                            int warn = indicators.Count(i => i.Status == IndicatorStatus.Warning);
                            int crit = indicators.Count(i => i.Status == IndicatorStatus.Critical);

                            c.Item().Text("Заключение").Bold().FontSize(12);
                            c.Item().PaddingTop(4).Text($"Из {indicators.Count} показателей: {ok} в норме, {warn} требуют внимания, {crit} в критической зоне.");
                            c.Item().PaddingTop(2).Text($"Итоговый индекс финансового здоровья: {overallIndex:F0}/100 ({status}). Уровень риска: {risk}.");
                        });
                    });

                    page.Footer().AlignCenter().Text(t =>
                    {
                        t.Span("PowerMetrics v3 • стр. ");
                        t.CurrentPageNumber();
                        t.Span(" / ");
                        t.TotalPages();
                    });
                });
            }).GeneratePdf(path);

            return path;
        }

        // ── Excel ───────────────────────────────────────

        public static string ExportExcel(
            string company,
            string reportType,
            List<IndicatorResult> indicators,
            double overallIndex,
            FinancialPeriod period)
        {
            string folder = GetExportFolder();
            string fileName = BuildFileName(company, reportType, "xlsx");
            string path = Path.Combine(folder, fileName);

            string status = FinancialService.GetOverallStatus(overallIndex);
            string risk = FinancialService.GetRiskLevel(overallIndex);

            using var wb = new XLWorkbook();
            var ws = wb.AddWorksheet("Отчёт");

            // Title
            ws.Cell(1, 1).Value = $"PowerMetrics — {reportType}";
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontSize = 14;
            ws.Range(1, 1, 1, 6).Merge();

            ws.Cell(2, 1).Value = $"Компания: {company}";
            ws.Cell(3, 1).Value = $"Период: {period.PeriodLabel}";
            ws.Cell(4, 1).Value = $"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}";
            ws.Cell(5, 1).Value = $"Общий индекс: {overallIndex:F0}/100  |  Статус: {status}  |  Риск: {risk}";

            // Table header (row 7)
            int headerRow = 7;
            string[] headers = { "Показатель", "Значение", "Норма", "Отклонение", "Статус", "Δ%" };
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = ws.Cell(headerRow, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.DarkBlue;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            // Data rows
            int row = headerRow + 1;
            foreach (var ind in indicators)
            {
                ws.Cell(row, 1).Value = ind.Name;
                ws.Cell(row, 2).Value = ind.ValueText;
                ws.Cell(row, 3).Value = ind.NormText;
                ws.Cell(row, 4).Value = ind.DeviationText;
                ws.Cell(row, 5).Value = ind.StatusText;
                ws.Cell(row, 6).Value = ind.ChangePercentText;

                var statusColor = ind.Status switch
                {
                    IndicatorStatus.Normal => XLColor.Green,
                    IndicatorStatus.Warning => XLColor.DarkGoldenrod,
                    IndicatorStatus.Critical => XLColor.Red,
                    _ => XLColor.Gray
                };
                ws.Cell(row, 5).Style.Font.FontColor = statusColor;

                if (row % 2 == 0)
                {
                    ws.Range(row, 1, row, 6).Style.Fill.BackgroundColor = XLColor.FromArgb(245, 245, 250);
                }

                row++;
            }

            // Conclusion
            row += 1;
            int ok = indicators.Count(i => i.Status == IndicatorStatus.Normal);
            int warn = indicators.Count(i => i.Status == IndicatorStatus.Warning);
            int crit = indicators.Count(i => i.Status == IndicatorStatus.Critical);

            ws.Cell(row, 1).Value = "Заключение";
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Range(row, 1, row, 6).Merge();
            row++;
            ws.Cell(row, 1).Value = $"Из {indicators.Count} показателей: {ok} в норме, {warn} требуют внимания, {crit} в критической зоне.";
            ws.Range(row, 1, row, 6).Merge();
            row++;
            ws.Cell(row, 1).Value = $"Итоговый индекс: {overallIndex:F0}/100 ({status}). Риск: {risk}.";
            ws.Range(row, 1, row, 6).Merge();

            // Auto-fit
            ws.Columns(1, 6).AdjustToContents();

            // Borders
            var dataRange = ws.Range(headerRow, 1, headerRow + indicators.Count, 6);
            dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            dataRange.Style.Border.InsideBorderColor = XLColor.LightGray;
            dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            dataRange.Style.Border.OutsideBorderColor = XLColor.DarkGray;

            wb.SaveAs(path);
            return path;
        }

        // ── Helpers ─────────────────────────────────────

        private static string GetExportFolder()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string folder = Path.Combine(docs, "PowerMetrics", "Отчёты");
            Directory.CreateDirectory(folder);
            return folder;
        }

        private static string BuildFileName(string company, string reportType, string ext)
        {
            string safe = string.Concat(company.Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
            string safeType = string.Concat(reportType.Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
            return $"{safe}_{safeType}_{DateTime.Now:yyyyMMdd_HHmmss}.{ext}";
        }
    }
}
