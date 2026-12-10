// Attachments: your own files, the invoice XML itself (PDF/A-3), the attachments an invoice declares (base64 or a relative path read from ResourcesPath).
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args);
CompiledTemplate ubl = service.GetBuiltInTemplate(InvoiceSyntax.Ubl);
byte[] invoice = Sample.Data("invoice-ubl.xml");
byte[] withAttachment = Sample.Data("invoice-ubl-epc.xml");   // declares timesheet-november.csv in cac:AdditionalDocumentReference

// --- 1. Your own files. PDF/A-3 (and plain PDF, PDF 2.0) allow attached files; each gets a name, a MIME type (null - by
// extension), a description and its relationship to the document (default Supplement). Names are cleaned (no folders, no
// control characters); the names of the embedded invoice (factur-x.xml, invoice.xml ...) are reserved.
Sample.Title("own files, PDF/A-3b");
ConvertResult r = await service.ConvertAsync(ubl, invoice, new ConvertOptions
{
	Format = "pdfa-3b",
	Attachments = new[]
	{
		new PdfAttachment("timesheet.csv", Sample.Data("timesheet.csv"), "text/csv", "Hours worked in November"),
		new PdfAttachment("terms.txt", Sample.Data("terms.txt"), null, "General terms", AfRelationship.Supplement),
	},
});
if (Sample.Report("pdfa-3b", r)) Sample.Write("attachments-own.pdf", r.Pdf, "attached: " + string.Join(", ", r.Attachments));
Sample.ExpectLicensed(r.Success && r.Attachments.Contains("timesheet.csv") && r.Attachments.Contains("terms.txt"), "own files attached");

// --- 2. The invoice XML inside the PDF. For UBL use the formats pdfa-3b+xml / pdfa-3a+ua+xml (invoice.xml, relationship Source);
// for CII the e-invoice format is facturx (factur-x.xml, Alternative, with the Factur-X metadata). EmbedSourceXml adds the source
// to any format that allows attachments.
Sample.Title("UBL XML inside a PDF/A-3b (pdfa-3b+xml)");
r = await service.ConvertAsync(ubl, invoice, "pdfa-3b+xml");
if (Sample.Report("pdfa-3b+xml", r)) Sample.Write("attachments-pdfa3-xml.pdf", r.Pdf, "attached: " + string.Join(", ", r.Attachments));
Sample.ExpectLicensed(r.Success && r.Attachments.Contains("invoice.xml"), "invoice.xml embedded");

Sample.Title("Factur-X (CII XML embedded as factur-x.xml)");
r = await service.ConvertAsync(service.GetBuiltInTemplate(InvoiceSyntax.Cii), Sample.Data("invoice-cii.xml"), "facturx");
if (Sample.Report("facturx", r)) Sample.Write("attachments-facturx.pdf", r.Pdf, "attached: " + string.Join(", ", r.Attachments));
Sample.ExpectLicensed(r.Success && r.Attachments.Any(a => a.EndsWith(".xml")), "the CII XML embedded");

Sample.Title("EmbedSourceXml with a plain PDF");
r = await service.ConvertAsync(ubl, invoice, new ConvertOptions { Format = "pdf", EmbedSourceXml = true });
if (Sample.Report("pdf + EmbedSourceXml", r)) Sample.Write("attachments-pdf-source.pdf", r.Pdf, "attached: " + string.Join(", ", r.Attachments));

// --- 3. The attachments the invoice declares. IncludeInvoiceAttachments: null (default) - as the format implies: embedded by
// facturx / orderx / PDF/A-3, not by a plain PDF; true - always (where attachments are allowed); false - never.
foreach (var (format, include) in new[] { ("pdf", (bool?)null), ("pdf", (bool?)true), ("pdfa-3b", (bool?)null), ("pdfa-3b", (bool?)false) })
{
	Sample.Title("invoice attachments: " + format + ", IncludeInvoiceAttachments = " + (include?.ToString() ?? "null"));
	r = await service.ConvertAsync(ubl, withAttachment, new ConvertOptions { Format = format, IncludeInvoiceAttachments = include });
	Sample.Report(format, r);
	Console.WriteLine("  attached: " + (r.Attachments.Count == 0 ? "(nothing)" : string.Join(", ", r.Attachments)));
	bool expected = include ?? format != "pdf";
	Sample.ExpectLicensed(r.Success && r.Attachments.Contains("timesheet-november.csv") == expected, "invoice attachment " + (expected ? "embedded" : "not embedded"));
}

// --- 3b. The invoice names its attachment by a relative path instead of carrying it as base64
// (<cac:ExternalReference><cbc:URI>timesheet.csv</cbc:URI>, in CII <ram:URIID>). Give the folder that holds the file as
// ResourcesPath: the file is read from there and embedded. Only files inside that folder are read (no "..", no absolute or UNC
// paths, no links leading out), whatever the trust; without a folder, or when the file is not there, the reference stays a link
// and a warning "attachment" says why. http(s) addresses stay links and are never fetched. ConvertResult.Attachments lists the
// embedded files, AttachmentLinks the links.
byte[] byReference = Sample.Data("invoice-ubl-ref.xml");
Sample.Title("invoice attachment by reference, ResourcesPath = the Data folder");
r = await service.ConvertAsync(ubl, byReference, new ConvertOptions { Format = "pdfa-3b", ResourcesPath = Path.GetDirectoryName(Sample.DataFile("timesheet.csv")) });
if (Sample.Report("pdfa-3b + ResourcesPath", r)) Sample.Write("attachments-by-reference.pdf", r.Pdf, "attached: " + string.Join(", ", r.Attachments));
Sample.ExpectLicensed(r.Success && r.Attachments.Contains("timesheet.csv") && r.AttachmentLinks.Count == 0, "the referenced file embedded");

Sample.Title("invoice attachment by reference, no ResourcesPath");
r = await service.ConvertAsync(ubl, byReference, new ConvertOptions { Format = "pdfa-3b" });
Sample.Report("pdfa-3b", r);
Console.WriteLine("  attached: " + (r.Attachments.Count == 0 ? "(nothing)" : string.Join(", ", r.Attachments)) + "; links: " + string.Join(", ", r.AttachmentLinks));
Sample.ExpectLicensed(r.Success && !r.Attachments.Contains("timesheet.csv") && r.AttachmentLinks.Contains("timesheet.csv") && r.Warnings.Any(w => w.Kind == "attachment"), "a link and a warning without the folder");

// --- 4. A document of several invoices: add files any time before Save; a refusal comes back as a TemplateError.
Sample.Title("CreateDocument + AddAttachment");
using (PdfDocumentBuilder doc = service.CreateDocument("pdfa-3b"))
{
	await doc.AppendAsync(ubl, invoice);
	TemplateError refused = doc.AddAttachment(new PdfAttachment("factur-x.xml", Sample.Data("invoice-cii.xml")));
	Console.WriteLine("  factur-x.xml: " + (refused == null ? "accepted" : "refused - " + refused.Text));
	Sample.Expect(refused != null, "reserved name refused");
	Sample.Expect(doc.AddAttachment(new PdfAttachment("timesheet.csv", Sample.Data("timesheet.csv"))) == null, "file accepted");
	ConvertResult saved = await doc.SaveAsync();
	if (Sample.Report("document", saved)) Sample.Write("attachments-document.pdf", saved.Pdf, "attached: " + string.Join(", ", saved.Attachments));
}

// --- 5. Accessible PDF with an attachment: PDF/UA-1 allows attached files (file specification with a description); every
// output format accepts attachments - OutputFormatInfo.SupportsAttachments tells, should a format ever refuse them.
Sample.Title("accessible PDF with an attachment");
r = await service.ConvertAsync(ubl, invoice, new ConvertOptions { Format = "pdfua-1", Attachments = new[] { new PdfAttachment("terms.txt", Sample.Data("terms.txt")) } });
if (Sample.Report("pdfua-1", r)) Sample.Write("attachments-pdfua1.pdf", r.Pdf, "attached: " + string.Join(", ", r.Attachments));
Sample.ExpectLicensed(r.Success && r.Attachments.Contains("terms.txt"), "pdfua-1 carries the attachment");

return Sample.ExitCode;
