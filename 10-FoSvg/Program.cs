// Ready XSL-FO and SVG documents -> PDF, without a template: any format the layout allows (PDF, PDF/A, PDF/UA), a test run, several
// FO / SVG documents and invoices in one PDF, page by page into a stream, Factur-X when the e-invoice XML is given.
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args);
string letter = Sample.DataFile(Path.Combine("fo", "letter.fo"));
byte[] chart = Sample.Data("chart.svg");

// --- 1. a file: the kind (FO / SVG) by its root element, the resources folder (the logo next to it) = the folder of the file
Sample.Title("XSL-FO file -> PDF and PDF/A-3a + PDF/UA");
foreach (string format in new[] { "pdf", "pdfa-3a+ua" })
{
	ConvertResult r = await service.ConvertFileAsync(letter, new ConvertOptions { Format = format });
	if (Sample.Report(format, r)) Sample.Write("fo-letter-" + format.Replace('+', '_') + ".pdf", r.Pdf);
	Sample.Expect(r.Success && !r.Warnings.Any(w => w.Kind == "resource"), "the letter with its logo converts");
}

// --- 2. bytes / a string: say the kind (or InputKind.Auto)
Sample.Title("SVG bytes -> PDF and PDF/A-3b");
foreach (string format in new[] { "pdf", "pdfa-3b" })
{
	ConvertResult r = await service.ConvertDocumentAsync(chart, InputKind.Svg, new ConvertOptions { Format = format });
	if (Sample.Report(format, r)) Sample.Write("svg-chart-" + format + ".pdf", r.Pdf);
	Sample.Expect(r.Success, "the SVG converts");
}
ConvertResult fromText = await service.ConvertDocumentAsync(
	"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"200\" height=\"80\"><text x=\"10\" y=\"45\" font-family=\"Arial\" font-size=\"24\">Hello, SVG</text></svg>",
	InputKind.Svg);
if (Sample.Report("svg text", fromText)) Sample.Write("svg-text.pdf", fromText.Pdf);

// What a FO / SVG document can become; the invoice formats need the e-invoice XML (ConvertOptions.InvoiceXml):
Console.WriteLine();
foreach (OutputFormatInfo f in service.GetOutputFormats(InputKind.Fo))
	Console.WriteLine("  " + (f.Available ? "  " : "- ") + f.Id.PadRight(16) + (f.Available ? f.Conformance : f.UnavailableReason));

// --- 3. Factur-X from an FO layout of your own: give the CII invoice the page shows
Sample.Title("XSL-FO + the CII invoice XML -> Factur-X");
ConvertResult fx = await service.ConvertFileAsync(letter, new ConvertOptions { Format = "facturx", InvoiceXml = Sample.Data("invoice-cii.xml") });
if (Sample.Report("facturx", fx)) Sample.Write("fo-facturx.pdf", fx.Pdf, "attached: " + string.Join(", ", fx.Attachments));
Sample.Expect(fx.Success, "Factur-X from FO");
ConvertResult noXml = await service.ConvertFileAsync(letter, new ConvertOptions { Format = "facturx" });
Sample.Report("facturx without the invoice XML", noXml);
Sample.Expect(!noXml.Success, "facturx needs the invoice XML");

// --- 4. test run
Sample.Title("test run of an FO document");
ConvertResult tr = await service.TestRunDocumentAsync(File.ReadAllBytes(letter), InputKind.Fo, new ConvertOptions { ResourcesPath = Path.GetDirectoryName(letter) });
if (Sample.Report("test run", tr)) Sample.Write("fo-testrun.pdf", tr.Pdf);

// --- 5. FO, SVG and an invoice in one PDF
Sample.Title("one PDF from an FO letter, an SVG chart and an invoice");
using (PdfDocumentBuilder doc = service.CreateDocument("pdf", new DocumentOptions { ResourcesPath = Path.GetDirectoryName(letter) }))
{
	await doc.AppendDocumentAsync(File.ReadAllBytes(letter), InputKind.Fo);
	await doc.AppendDocumentAsync(chart, InputKind.Svg);
	await doc.AppendAsync(service.GetBuiltInTemplate(InvoiceSyntax.Ubl), Sample.Data("invoice-ubl.xml"));
	ConvertResult saved = await doc.SaveAsync();
	if (Sample.Report("document", saved)) Sample.Write("fo-svg-invoice.pdf", saved.Pdf);
	Sample.Expect(saved.Success && saved.Pages >= 3, "three parts in one PDF");
}

// --- 6. page by page into a stream
Sample.Title("SVG page by page into a stream");
var ms = new MemoryStream();
ConvertResult streamed = await service.ConvertDocumentToStreamAsync(chart, InputKind.Svg, new ConvertOptions(), ms);
Sample.Report("streamed", streamed);
Sample.Write("svg-streamed.pdf", ms.ToArray());

return Sample.ExitCode;
