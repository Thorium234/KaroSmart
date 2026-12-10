namespace KaroSmart.Services.Features;

/// <summary>
/// Documented seams for modules not yet compiled into the port. Each stub explains the
/// replacement candidate; see docs/PORTING_NOTES.md for the migration queue and priorities.
/// None of these perform external writes until explicitly enabled.
/// </summary>
public static class DeferredFeatures
{
    public const string Notice = "Deferred module: see docs/PORTING_NOTES.md";
}

public sealed class PdfReportRendererStub
{
    // Candidate: QuestPDF (Community license) for statements, receipts and report packs.
    public Task<byte[]> RenderStatementAsync(string title, IEnumerable<(string Label, string Value)> rows) =>
        throw new NotSupportedException(DeferredFeatures.Notice + " (PDF rendering; CSV export available now)");
}

public sealed class SpreadsheetExportStub
{
    // Candidate: ClosedXML for .xlsx student/fee balance workbooks.
    public void ExportWorkbook(string path, string sheet, IEnumerable<string> headers, IEnumerable<object?[]> rows) =>
        throw new NotSupportedException(DeferredFeatures.Notice + " (XLSX export; CSV export available now)");
}

public sealed class BankStatementPdfParserStub
{
    // Candidate: PdfPig for text extraction; Tesseract.NET for scanned images.
    public Task<IReadOnlyList<(DateOnly Date, string Description, decimal Amount)>> ParsePdfAsync(string path) =>
        throw new NotSupportedException(DeferredFeatures.Notice + " (PDF/OCR statement import; CSV import available now)");
}

public sealed class RemoteSyncProviderStub
{
    public bool Enabled => false;
    public Task PushAsync() =>
        throw new NotSupportedException(DeferredFeatures.Notice + " (remote DB sync; local snapshot export available now)");
}

public sealed class AutoInstallerStub
{
    public bool AutoUpdateEnabled => false;
    // Review fix H1: an enabled installer must download the GitHub asset, verify its
    // SHA-256 digest and size, and only then launch the verified file.
    public Task LaunchVerifiedInstallerAsync(string assetUrl, string expectedSha256, long expectedSize) =>
        throw new NotSupportedException(DeferredFeatures.Notice + " (auto-install; UpdateCheckerService only reports new versions)");
}
