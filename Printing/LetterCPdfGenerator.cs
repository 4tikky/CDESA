using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using CDesaDesktop.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CDesaDesktop.Printing
{
    public static class LetterCPdfGenerator
    {
        public static string GenerateAndOpen(
            Pemilik pemilik,
            List<BukuCRow> sawah,
            List<BukuCRow> kering,
            DateTime? tanggalCetak = null)
        {
            tanggalCetak ??= DateTime.Now;

            // folder output (temp)
            var outDir = Path.Combine(Path.GetTempPath(), "CDesa", "LetterC");
            Directory.CreateDirectory(outDir);

            var safeName = MakeSafeFileName(pemilik.Nama ?? "Pemilik");
            var fileName = $"LetterC_{safeName}_{tanggalCetak:yyyyMMdd_HHmmss}.pdf";
            var pdfPath = Path.Combine(outDir, fileName);

            // generate
            var doc = new LetterCDocument(pemilik, sawah ?? new(), kering ?? new(), tanggalCetak.Value);
            doc.GeneratePdf(pdfPath);

            // open with default pdf viewer (Edge/Chrome/Adobe, dll)
            Process.Start(new ProcessStartInfo
            {
                FileName = pdfPath,
                UseShellExecute = true
            });

            return pdfPath;
        }

        private static string MakeSafeFileName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(name.Length);
            foreach (var ch in name)
                sb.Append(invalid.Contains(ch) ? '_' : ch);

            var s = sb.ToString().Trim();
            return string.IsNullOrWhiteSpace(s) ? "Pemilik" : s;
        }

        // =======================
        // DOCUMENT LAYOUT
        // =======================
        private class LetterCDocument : IDocument
        {
            private readonly Pemilik _pemilik;
            private readonly List<BukuCRow> _sawah;
            private readonly List<BukuCRow> _kering;
            private readonly DateTime _tanggalCetak;

            public LetterCDocument(Pemilik pemilik, List<BukuCRow> sawah, List<BukuCRow> kering, DateTime tanggalCetak)
            {
                _pemilik = pemilik;
                _sawah = sawah;
                _kering = kering;
                _tanggalCetak = tanggalCetak;
            }

            public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

            public void Compose(IDocumentContainer container)
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Segoe UI"));

                    page.Content().Column(col =>
                    {
                        // Title
                        col.Item().Text("Surat Keterangan Letter C")
                            .FontSize(14).Bold();

                        col.Item().Height(10);

                        // Header info
                        col.Item().Text($"Nama: {_pemilik.Nama ?? "-"}");
                        col.Item().Text($"No Wajib Iuran: {_pemilik.NomorWajibIuran ?? "-"}");
                        col.Item().Text($"Tempat Tinggal: {_pemilik.TempatTinggal ?? "-"}");

                        col.Item().Height(10);
                        col.Item().Text($"Tanggal cetak: {_tanggalCetak:dd MMM yyyy}");

                        col.Item().Height(18);

                        // Tables
                        if (_sawah.Count > 0)
                        {
                            col.Item().Text("DATA SAWAH").Bold();
                            col.Item().Height(6);
                            col.Item().Element(c => BuildTable(c, _sawah));
                            col.Item().Height(14);
                        }

                        if (_kering.Count > 0)
                        {
                            col.Item().Text("DATA TANAH KERING").Bold();
                            col.Item().Height(6);
                            col.Item().Element(c => BuildTable(c, _kering));
                        }

                        if (_sawah.Count == 0 && _kering.Count == 0)
                        {
                            col.Item().Text("Tidak ada data tanah untuk dicetak.").Italic();
                        }
                    });
                });
            }

            private static void BuildTable(IContainer container, List<BukuCRow> data)
            {
                container.Table(table =>
                {
                    // kolom dibuat proporsional mirip contoh kamu
                    table.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(10); // Persil
                        cols.RelativeColumn(10); // Kelas
                        cols.RelativeColumn(10); // Luas(Ha)
                        cols.RelativeColumn(10); // Luas(da)
                        cols.RelativeColumn(10); // Iuran(R)
                        cols.RelativeColumn(10); // Iuran(S)
                        cols.RelativeColumn(30); // Sebab/Tgl Perubahan (lebih lebar)
                    });

                    // Header
                    table.Header(header =>
                    {
                        header.Cell().Element(CellHeader).Text("Persil").Bold();
                        header.Cell().Element(CellHeader).Text("Kelas").Bold();
                        header.Cell().Element(CellHeader).Text("Luas (Ha)").Bold();
                        header.Cell().Element(CellHeader).Text("Luas (da)").Bold();
                        header.Cell().Element(CellHeader).Text("Iuran (R)").Bold();
                        header.Cell().Element(CellHeader).Text("Iuran (S)").Bold();
                        header.Cell().Element(CellHeader).Text("Sebab/Tgl Perubahan").Bold();

                        static IContainer CellHeader(IContainer c) =>
                            c.PaddingVertical(4).PaddingHorizontal(2);
                    });

                    // Rows
                    foreach (var r in data)
                    {
                        table.Cell().Element(CellBody).Text(r.NoPersil ?? "-");
                        table.Cell().Element(CellBody).Text(r.Kelas ?? "-");
                        table.Cell().Element(CellBody).Text(r.LuasHa.ToString());
                        table.Cell().Element(CellBody).Text(r.LuasDa.ToString());
                        table.Cell().Element(CellBody).Text(r.IuranR.ToString());
                        table.Cell().Element(CellBody).Text(r.IuranS.ToString());
                        table.Cell().Element(CellBody).Text(r.Perubahan ?? "-");
                    }

                    static IContainer CellBody(IContainer c) =>
                        c.PaddingVertical(3).PaddingHorizontal(2);
                });
            }
        }
    }
}
