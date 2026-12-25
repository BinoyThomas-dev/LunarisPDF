using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;

namespace LunarisPDF.Services;

public sealed class CertificateChoice
{
    public string DisplayName { get; init; } = "";
    public string SubjectName { get; init; } = "";
    public string IssuerName { get; init; } = "";
    public string Thumbprint { get; init; } = "";
    public DateTime NotAfter { get; init; }
    public X509Certificate2 Certificate { get; init; } = null!;
    public override string ToString() => DisplayName;
}

public sealed class DigitalSignOptions
{
    public X509Certificate2 Certificate { get; init; } = null!;
    public string Reason { get; init; } = "Document approved and signed";
    public string Location { get; init; } = "";
    public string ContactInfo { get; init; } = "";
    public bool AddVisibleStamp { get; init; } = true;
    public int StampPageNumberOneBased { get; init; } = 1;
    public string StampCorner { get; init; } = "BottomRight"; // BottomRight, BottomLeft, TopRight, TopLeft
}

public sealed class VerifiedSignatureInfo
{
    public int Index { get; init; }
    public string SignerName { get; init; } = "Unknown Signer";
    public string IssuerName { get; init; } = "";
    public string Thumbprint { get; init; } = "";
    public DateTime? SignedAtUtc { get; init; }
    public string Reason { get; init; } = "";
    public string Location { get; init; } = "";
    public bool IsIntegrityValid { get; init; }
    public bool IsChainTrusted { get; init; }
    public bool CoversWholeDocument { get; init; }
    public string StatusSummary { get; init; } = "";
}

public sealed class PdfDigitalSignatureService
{
    private const int SignatureHexLength = 16384; // 8192 raw DER bytes

    public List<CertificateChoice> ListPersonalStoreCertificates()
    {
        var results = new List<CertificateChoice>();
        try
        {
            using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
            foreach (var cert in store.Certificates)
            {
                if (!cert.HasPrivateKey) continue;
                var cn = ExtractCommonName(cert.Subject);
                var issuer = ExtractCommonName(cert.Issuer);
                var expiredTag = cert.NotAfter < DateTime.Now ? " [Expired]" : "";
                var clone = new X509Certificate2(cert);
                results.Add(new CertificateChoice
                {
                    DisplayName = $"{cn} (Issued by {issuer}, exp {cert.NotAfter:yyyy-MM-dd}){expiredTag}",
                    SubjectName = cn,
                    IssuerName = issuer,
                    Thumbprint = cert.Thumbprint ?? "",
                    NotAfter = cert.NotAfter,
                    Certificate = clone
                });
            }
        }
        catch
        {
            // Store unavailable or empty
        }
        return results;
    }

    public X509Certificate2 LoadPfxCertificate(string pfxPath, string password)
    {
        if (string.IsNullOrWhiteSpace(pfxPath) || !File.Exists(pfxPath))
            throw new FileNotFoundException("Certificate file not found.", pfxPath);

        var cert = new X509Certificate2(
            pfxPath,
            password ?? string.Empty,
            X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet);

        if (!cert.HasPrivateKey)
            throw new InvalidOperationException("The selected certificate does not contain a private key required for signing.");

        return cert;
    }

    public void SignPdf(string inputPdfPath, string outputPdfPath, DigitalSignOptions options)
    {
        if (options.Certificate == null || !options.Certificate.HasPrivateKey)
            throw new InvalidOperationException("A valid X.509 certificate with a private key is required.");

        string workingPdf = inputPdfPath;
        string? tempStamped = null;

        try
        {
            if (options.AddVisibleStamp)
            {
                tempStamped = Path.Combine(Path.GetTempPath(), $"lunaris_vis_sig_{Guid.NewGuid():N}.pdf");
                ApplyVisibleSignatureSeal(inputPdfPath, tempStamped, options);
                workingPdf = tempStamped;
            }

            byte[] baseBytes = File.ReadAllBytes(workingPdf);
            byte[] signedBytes = AppendIncrementalPkcs7Signature(baseBytes, options);
            File.WriteAllBytes(outputPdfPath, signedBytes);
        }
        finally
        {
            if (tempStamped != null && File.Exists(tempStamped))
            {
                try { File.Delete(tempStamped); } catch { }
            }
        }
    }

    public List<VerifiedSignatureInfo> VerifySignatures(string pdfPath)
    {
        var results = new List<VerifiedSignatureInfo>();
        if (string.IsNullOrWhiteSpace(pdfPath) || !File.Exists(pdfPath))
            return results;

        byte[] pdfBytes = File.ReadAllBytes(pdfPath);
        string latin1 = Encoding.Latin1.GetString(pdfBytes);

        var brRegex = new Regex(
            @"/ByteRange\s*\[\s*(\d+)\s+(\d+)\s+(\d+)\s+(\d+)\s*\]",
            RegexOptions.Compiled);
        var matches = brRegex.Matches(latin1);

        int idx = 0;
        foreach (Match m in matches)
        {
            idx++;
            long o1 = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            long l1 = long.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            long o2 = long.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
            long l2 = long.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);

            if (o1 < 0 || l1 <= 0 || o2 < 0 || l2 <= 0 ||
                o1 + l1 > pdfBytes.Length || o2 + l2 > pdfBytes.Length || o2 <= o1 + l1)
            {
                continue;
            }

            // Extract metadata near the ByteRange dictionary
            int windowStart = Math.Max(0, m.Index - 200);
            int windowLen = Math.Min(latin1.Length - windowStart, 1200);
            string dictWindow = latin1.Substring(windowStart, windowLen);
            string reason = ExtractPdfStringField(dictWindow, "/Reason");
            string location = ExtractPdfStringField(dictWindow, "/Location");

            // Extract hex blob between o1+l1 and o2
            int hexStart = (int)(o1 + l1);
            int hexLen = (int)(o2 - (o1 + l1));
            string rawSegment = latin1.Substring(hexStart, hexLen).Trim();
            if (rawSegment.StartsWith("<", StringComparison.Ordinal))
                rawSegment = rawSegment.Substring(1);
            if (rawSegment.EndsWith(">", StringComparison.Ordinal))
                rawSegment = rawSegment.Substring(0, rawSegment.Length - 1);

            string cleanHex = Regex.Replace(rawSegment, @"\s+", "").TrimEnd('0');
            if (cleanHex.Length % 2 != 0) cleanHex += "0";

            byte[] cmsDer;
            try
            {
                cmsDer = Convert.FromHexString(cleanHex);
            }
            catch
            {
                results.Add(new VerifiedSignatureInfo
                {
                    Index = idx,
                    SignerName = "Unreadable Signature",
                    Reason = reason,
                    Location = location,
                    IsIntegrityValid = false,
                    IsChainTrusted = false,
                    CoversWholeDocument = (o2 + l2 == pdfBytes.Length),
                    StatusSummary = "Invalid signature encoding"
                });
                continue;
            }

            // Reassemble signed byte ranges
            byte[] signedData = new byte[l1 + l2];
            Buffer.BlockCopy(pdfBytes, (int)o1, signedData, 0, (int)l1);
            Buffer.BlockCopy(pdfBytes, (int)o2, signedData, (int)l1, (int)l2);

            bool integrityOk = false;
            bool chainOk = false;
            string signerCn = "Unknown Signer";
            string issuerCn = "";
            string thumbprint = "";
            DateTime? signedAtUtc = null;

            try
            {
                var contentInfo = new ContentInfo(signedData);
                var cms = new SignedCms(contentInfo, detached: true);
                cms.Decode(cmsDer);

                if (cms.SignerInfos.Count > 0)
                {
                    var si = cms.SignerInfos[0];
                    if (si.Certificate != null)
                    {
                        signerCn = ExtractCommonName(si.Certificate.Subject);
                        issuerCn = ExtractCommonName(si.Certificate.Issuer);
                        thumbprint = si.Certificate.Thumbprint ?? "";
                    }
                    foreach (var attr in si.SignedAttributes)
                    {
                        if (attr.Oid?.Value == "1.2.840.113549.1.9.5" && attr.Values.Count > 0)
                        {
                            if (attr.Values[0] is Pkcs9SigningTime st)
                                signedAtUtc = st.SigningTime.ToUniversalTime();
                        }
                    }
                }

                try
                {
                    cms.CheckSignature(verifySignatureOnly: true);
                    integrityOk = true;
                }
                catch
                {
                    integrityOk = false;
                }

                if (integrityOk)
                {
                    try
                    {
                        cms.CheckSignature(verifySignatureOnly: false);
                        chainOk = true;
                    }
                    catch
                    {
                        chainOk = false;
                    }
                }
            }
            catch
            {
                integrityOk = false;
            }

            bool coversAll = (o2 + l2 == pdfBytes.Length);
            string summary = !integrityOk
                ? "INVALID \u2014 Document was altered after signing"
                : chainOk
                    ? (coversAll ? "VALID \u2014 Intact & Trusted Certificate" : "VALID \u2014 Intact (Incremental updates follow)")
                    : "VALID \u2014 Intact (Self-signed or untrusted root)";

            results.Add(new VerifiedSignatureInfo
            {
                Index = idx,
                SignerName = signerCn,
                IssuerName = issuerCn,
                Thumbprint = thumbprint,
                SignedAtUtc = signedAtUtc,
                Reason = reason,
                Location = location,
                IsIntegrityValid = integrityOk,
                IsChainTrusted = chainOk,
                CoversWholeDocument = coversAll,
                StatusSummary = summary
            });
        }

        return results;
    }

    private static void ApplyVisibleSignatureSeal(string inputPdfPath, string outputPdfPath, DigitalSignOptions options)
    {
        using var doc = PdfReader.Open(inputPdfPath, PdfDocumentOpenMode.Modify);
        if (doc.PageCount == 0)
            throw new InvalidOperationException("Cannot sign an empty PDF.");

        int pageIdx = Math.Clamp(options.StampPageNumberOneBased - 1, 0, doc.PageCount - 1);
        var page = doc.Pages[pageIdx];
        double pw = page.Width.Point;
        double ph = page.Height.Point;

        double boxW = 215;
        double boxH = 66;
        double margin = 28;

        double x = options.StampCorner is "BottomLeft" or "TopLeft" ? margin : Math.Max(margin, pw - boxW - margin);
        double y = options.StampCorner is "TopLeft" or "TopRight" ? margin : Math.Max(margin, ph - boxH - margin);

        using var gfx = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);

        // Clean sapphire-accented signature seal
        var bgBrush = new XSolidBrush(XColor.FromArgb(245, 248, 255));
        var borderPen = new XPen(XColor.FromArgb(20, 86, 218), 1.3);
        var accentBrush = new XSolidBrush(XColor.FromArgb(20, 86, 218));
        var darkBrush = new XSolidBrush(XColor.FromArgb(18, 28, 54));
        var mutedBrush = new XSolidBrush(XColor.FromArgb(80, 96, 128));

        gfx.DrawRectangle(borderPen, bgBrush, x, y, boxW, boxH);
        gfx.DrawRectangle(accentBrush, x, y, 4.5, boxH);

        var titleFont = new XFont("Helvetica", 7.5, XFontStyle.Bold);
        var nameFont = new XFont("Helvetica", 10.0, XFontStyle.Bold);
        var metaFont = new XFont("Helvetica", 7.2, XFontStyle.Regular);

        string cn = ExtractCommonName(options.Certificate.Subject);
        if (cn.Length > 30) cn = cn.Substring(0, 27) + "...";

        string reason = string.IsNullOrWhiteSpace(options.Reason) ? "Digitally signed" : options.Reason.Trim();
        if (reason.Length > 38) reason = reason.Substring(0, 35) + "...";

        string locPart = string.IsNullOrWhiteSpace(options.Location) ? "" : $" | {options.Location.Trim()}";
        string dateLine = $"Date: {DateTime.Now:yyyy-MM-dd HH:mm} UTC{DateTimeOffset.Now:zzz}{locPart}";
        if (dateLine.Length > 42) dateLine = dateLine.Substring(0, 39) + "...";

        gfx.DrawString("DIGITALLY SIGNED (X.509 / PKCS#7)", titleFont, accentBrush, new XPoint(x + 11, y + 14));
        gfx.DrawString(cn, nameFont, darkBrush, new XPoint(x + 11, y + 30));
        gfx.DrawString($"Reason: {reason}", metaFont, mutedBrush, new XPoint(x + 11, y + 44));
        gfx.DrawString(dateLine, metaFont, mutedBrush, new XPoint(x + 11, y + 56));

        doc.Save(outputPdfPath);
    }

    private static byte[] AppendIncrementalPkcs7Signature(byte[] baseBytes, DigitalSignOptions options)
    {
        string baseText = Encoding.Latin1.GetString(baseBytes);

        // Locate previous startxref and highest object number + Root ref
        long prevXref = FindLastStartXref(baseText);
        int maxObj = FindMaxObjectNumber(baseText);
        string rootRef = FindLastTrailerRef(baseText, "/Root") ?? "1 0 R";
        string? infoRef = FindLastTrailerRef(baseText, "/Info");

        int sigObjNum = maxObj + 1;
        int newSize = sigObjNum + 1;

        string signerCn = EscapePdfString(ExtractCommonName(options.Certificate.Subject));
        string reason = EscapePdfString(options.Reason ?? "");
        string location = EscapePdfString(options.Location ?? "");
        string contact = EscapePdfString(options.ContactInfo ?? "");
        string pdfDate = FormatPdfDate(DateTimeOffset.Now);

        string byteRangePlaceholder = "[0000000000 0000000000 0000000000 0000000000]";
        string hexPlaceholder = new string('0', SignatureHexLength);

        var sb = new StringBuilder(SignatureHexLength + 1024);
        sb.Append('\n');
        long sigObjOffset = baseBytes.Length + 1;

        sb.Append($"{sigObjNum} 0 obj\n");
        sb.Append("<<\n");
        sb.Append("/Type /Sig\n");
        sb.Append("/Filter /Lunaris.PKI\n");
        sb.Append("/SubFilter /ETSI.CAdES.detached\n");
        sb.Append($"/Name ({signerCn})\n");
        sb.Append($"/M ({pdfDate})\n");
        if (!string.IsNullOrEmpty(reason)) sb.Append($"/Reason ({reason})\n");
        if (!string.IsNullOrEmpty(location)) sb.Append($"/Location ({location})\n");
        if (!string.IsNullOrEmpty(contact)) sb.Append($"/ContactInfo ({contact})\n");
        sb.Append($"/ByteRange {byteRangePlaceholder}\n");
        sb.Append($"/Contents <{hexPlaceholder}>\n");
        sb.Append(">>\n");
        sb.Append("endobj\n");

        long xrefOffset = baseBytes.Length + Encoding.Latin1.GetByteCount(sb.ToString());
        sb.Append("xref\n");
        sb.Append($"{sigObjNum} 1\n");
        sb.Append($"{sigObjOffset:0000000000} 00000 n \n");
        sb.Append("trailer\n");
        sb.Append("<<\n");
        sb.Append($"/Size {newSize}\n");
        sb.Append($"/Root {rootRef}\n");
        if (!string.IsNullOrEmpty(infoRef)) sb.Append($"/Info {infoRef}\n");
        if (prevXref > 0) sb.Append($"/Prev {prevXref}\n");
        sb.Append($"/LunarisSig {sigObjNum} 0 R\n");
        sb.Append(">>\n");
        sb.Append("startxref\n");
        sb.Append($"{xrefOffset}\n");
        sb.Append("%%EOF\n");

        byte[] appendBytes = Encoding.Latin1.GetBytes(sb.ToString());
        byte[] full = new byte[baseBytes.Length + appendBytes.Length];
        Buffer.BlockCopy(baseBytes, 0, full, 0, baseBytes.Length);
        Buffer.BlockCopy(appendBytes, 0, full, baseBytes.Length, appendBytes.Length);

        // Locate exact byte positions of /ByteRange placeholder and /Contents <...>
        string appendStr = Encoding.Latin1.GetString(appendBytes);
        int brRelIdx = appendStr.IndexOf(byteRangePlaceholder, StringComparison.Ordinal);
        int ltRelIdx = appendStr.IndexOf("<" + hexPlaceholder + ">", StringComparison.Ordinal);
        if (brRelIdx < 0 || ltRelIdx < 0)
            throw new InvalidOperationException("Failed to prepare cryptographic byte range.");

        int brAbsIdx = baseBytes.Length + brRelIdx;
        int ltAbsIdx = baseBytes.Length + ltRelIdx;
        int gtAbsIdx = ltAbsIdx + 1 + SignatureHexLength;

        long part1Offset = 0;
        long part1Len = ltAbsIdx;
        long part2Offset = gtAbsIdx + 1;
        long part2Len = full.Length - part2Offset;

        string finalByteRange = $"[{part1Offset:0000000000} {part1Len:0000000000} {part2Offset:0000000000} {part2Len:0000000000}]";
        if (finalByteRange.Length != byteRangePlaceholder.Length)
            throw new InvalidOperationException("ByteRange length mismatch.");

        byte[] brBytes = Encoding.Latin1.GetBytes(finalByteRange);
        Buffer.BlockCopy(brBytes, 0, full, brAbsIdx, brBytes.Length);

        // Build exact buffer to sign (excluding <hex>)
        byte[] bytesToSign = new byte[part1Len + part2Len];
        Buffer.BlockCopy(full, (int)part1Offset, bytesToSign, 0, (int)part1Len);
        Buffer.BlockCopy(full, (int)part2Offset, bytesToSign, (int)part1Len, (int)part2Len);

        var contentInfo = new ContentInfo(bytesToSign);
        var signedCms = new SignedCms(contentInfo, detached: true);
        var signer = new CmsSigner(SubjectIdentifierType.IssuerAndSerialNumber, options.Certificate)
        {
            DigestAlgorithm = new Oid("2.16.840.1.101.3.4.2.1"), // SHA-256
            IncludeOption = X509IncludeOption.WholeChain
        };
        signer.SignedAttributes.Add(new Pkcs9SigningTime(DateTime.UtcNow));
        signedCms.ComputeSignature(signer, silent: false);

        byte[] der = signedCms.Encode();
        string hexSig = Convert.ToHexString(der);
        if (hexSig.Length > SignatureHexLength)
            throw new InvalidOperationException("Certificate chain exceeds reserved signature space.");

        byte[] hexBytes = Encoding.Latin1.GetBytes(hexSig);
        Buffer.BlockCopy(hexBytes, 0, full, ltAbsIdx + 1, hexBytes.Length);

        return full;
    }

    private static long FindLastStartXref(string pdfLatin1)
    {
        var matches = Regex.Matches(pdfLatin1, @"startxref\s+(\d+)");
        if (matches.Count == 0) return 0;
        return long.TryParse(matches[^1].Groups[1].Value, out long v) ? v : 0;
    }

    private static int FindMaxObjectNumber(string pdfLatin1)
    {
        int maxObj = 1;
        foreach (Match m in Regex.Matches(pdfLatin1, @"(?:^|\r|\n)(\d+)\s+\d+\s+obj\b"))
        {
            if (int.TryParse(m.Groups[1].Value, out int n) && n > maxObj)
                maxObj = n;
        }
        return maxObj;
    }

    private static string? FindLastTrailerRef(string pdfLatin1, string key)
    {
        var matches = Regex.Matches(pdfLatin1, Regex.Escape(key) + @"\s+(\d+\s+\d+\s+R)");
        if (matches.Count == 0) return null;
        return matches[^1].Groups[1].Value;
    }

    private static string ExtractCommonName(string distinguishedName)
    {
        if (string.IsNullOrWhiteSpace(distinguishedName)) return "Unknown";
        var m = Regex.Match(distinguishedName, @"CN=([^,]+)", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.Trim().Trim('"') : distinguishedName.Trim();
    }

    private static string ExtractPdfStringField(string text, string key)
    {
        var m = Regex.Match(text, Regex.Escape(key) + @"\s*\(([^)]*)\)");
        return m.Success ? m.Groups[1].Value.Replace(@"\(", "(").Replace(@"\)", ")").Replace(@"\\", @"\") : "";
    }

    private static string EscapePdfString(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var sb = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            if (c is '(' or ')' or '\\') sb.Append('\\');
            if (c >= 32 && c <= 126) sb.Append(c);
        }
        return sb.ToString();
    }

    private static string FormatPdfDate(DateTimeOffset dt)
    {
        string sign = dt.Offset < TimeSpan.Zero ? "-" : "+";
        TimeSpan off = dt.Offset.Duration();
        return $"D:{dt:yyyyMMddHHmmss}{sign}{off.Hours:00}'{off.Minutes:00}'";
    }
}
