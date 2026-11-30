using System.Text;
using Lexora.Application.Interfaces;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace Lexora.Infrastructure.Persistence;

public class SignedPdfBuilder : ISignedPdfBuilder
{
    public byte[] Build(byte[] original, string signerName, string typedSignature, DateTimeOffset signedAt, string originalHash, bool admin = false)
    {
        using var source = new MemoryStream(original);
        using var originalPdf = PdfReader.Open(source, PdfDocumentOpenMode.Import);
        using var certificateStream = new MemoryStream(Certificate(signerName, typedSignature, signedAt, originalHash, admin));
        using var certificate = PdfReader.Open(certificateStream, PdfDocumentOpenMode.Import);
        using var pdf = new PdfDocument();
        foreach (var page in originalPdf.Pages) pdf.AddPage(page);
        pdf.AddPage(certificate.Pages[0]);
        using var output = new MemoryStream();
        pdf.Save(output, false);
        return output.ToArray();
    }

    private static byte[] Certificate(string signerName, string typedSignature, DateTimeOffset signedAt, string originalHash, bool admin)
    {
        static string Escape(string value)
        {
            var ascii = new string(value.Select(c => c is >= ' ' and <= '~' ? c : '?').ToArray());
            return ascii.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }
        var lines = new[] { "Lexora electronic signature record", "Signer: " + signerName,
            "Typed signature: " + typedSignature,
            "Signed UTC: " + signedAt.ToString("yyyy-MM-dd HH:mm:ss 'UTC'"),
            "Original SHA-256: " + originalHash,
            admin ? "Demo electronic signature. Authenticated firm administrator." : "Demo electronic signature. Identity is based on link possession." };
        var commands = new StringBuilder("BT /F1 12 Tf 48 740 Td ");
        foreach (var line in lines) commands.Append('(').Append(Escape(line)).Append(") Tj 0 -32 Td ");
        commands.Append("ET");
        var stream = commands.ToString();
        var objects = new[] {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            $"<< /Length {Encoding.ASCII.GetByteCount(stream)} >>\nstream\n{stream}\nendstream"
        };
        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int> { 0 };
        for (var i = 0; i < objects.Length; i++) {
            offsets.Add(Encoding.ASCII.GetByteCount(pdf.ToString()));
            pdf.Append(i + 1).Append(" 0 obj\n").Append(objects[i]).Append("\nendobj\n");
        }
        var xref = Encoding.ASCII.GetByteCount(pdf.ToString());
        pdf.Append("xref\n0 ").Append(offsets.Count).Append("\n0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1)) pdf.Append(offset.ToString("D10")).Append(" 00000 n \n");
        pdf.Append("trailer\n<< /Size ").Append(offsets.Count).Append(" /Root 1 0 R >>\nstartxref\n")
            .Append(xref).Append("\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }
}
