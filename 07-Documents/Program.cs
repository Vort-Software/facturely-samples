// Several invoices in one PDF (CreateDocument: in memory, saved at the end) and page-by-page writing into a stream for very large
// documents with little memory (CreateFastDocument / ConvertToStreamAsync).
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
using Facturely.Localization;
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args);
CompiledTemplate ubl = service.GetBuiltInTemplate(InvoiceSyntax.Ubl);
CompiledTemplate cii = service.GetBuiltInTemplate(InvoiceSyntax.Cii);

// --- 1. Several invoices, one PDF: each Append lays one invoice out (its own template and locale); SaveAsync writes the file.
Sample.Title("CreateDocument: three invoices in one PDF");
using (PdfDocumentBuilder doc = service.CreateDocument("pdf"))
{
	foreach (var (file, template, culture) in new[] { ("invoice-ubl.xml", ubl, "en-GB"), ("invoice-ubl-epc.xml", ubl, "de-DE"), ("invoice-cii.xml", cii, "fr-FR") })
	{
		ConvertResult step = await doc.AppendAsync(template, Sample.Data(file), new LocaleSettings(culture.Substring(0, 2), culture));
		Console.WriteLine("  appended " + file + ": " + (step.Success || step.Errors.Count == 0 ? step.Pages + " page(s) so far" : step.Errors[0].Text));
		Sample.Expect(step.Errors.Count == 0, "append " + file);
	}
	ConvertResult saved = await doc.SaveAsync();
	if (Sample.Report("document", saved)) Sample.Write("documents-three-invoices.pdf", saved.Pdf);
	Sample.Expect(saved.Success, "document saved");
}

// --- 2. Page by page into a stream: pages are written while they are laid out (a file, a response body, blob storage...).
Sample.Title("ConvertToStreamAsync: written page by page into a file");
string path = Path.Combine(Path.GetFullPath(Sample.Option(args, "--out") ?? "out"), "documents-streamed.pdf");
await using (FileStream file = File.Create(path))
{
	ConvertResult r = await service.ConvertToStreamAsync(ubl, Sample.Data("invoice-ubl.xml"), new ConvertOptions { Format = "pdfa-3b" }, file);
	Sample.Report("streamed", r);   // r.Pdf is null: the bytes are in the stream
	Sample.Expect(r.Errors.Count == 0 && r.Pdf == null, "streamed");
}
Console.WriteLine("  -> " + path + " (" + new FileInfo(path).Length + " bytes)");

// --- 3. Several invoices page by page: CreateFastDocument (the stream stays open unless closeStream is true).
Sample.Title("CreateFastDocument: many invoices into one stream");
var memory = new MemoryStream();
await using (PdfStreamWriter writer = service.CreateFastDocument("pdf", memory))
{
	for (int i = 0; i < 5; i++)
		await writer.AppendAsync(ubl, Sample.Data(i % 2 == 0 ? "invoice-ubl.xml" : "invoice-ubl-epc.xml"));
	ConvertResult closed = await writer.CloseAsync();
	Sample.Report("fast document", closed);
	Sample.Expect(closed.Errors.Count == 0, "fast document closed");
}
Sample.Write("documents-fast-five.pdf", memory.ToArray(), FacturelyService.GetPageCount(memory.ToArray()) + " pages");

// Which formats can be written page by page: OutputFormatInfo.SupportsFast. Signing needs the whole file (not page by page).
Console.WriteLine();
Console.WriteLine("  page-by-page capable: " + string.Join(", ", service.GetOutputFormats(InvoiceSyntax.Ubl).Where(f => f.SupportsFast).Select(f => f.Id)));

return Sample.ExitCode;
