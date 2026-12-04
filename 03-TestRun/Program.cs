// Test run: let a client try a template before going live. Works WITHOUT a license key; the PDF is a plain (not PDF/A) PDF with
// "TEST" on every page, AES-256 encrypted (opens without a password, printing and copying are not allowed) and marked as a test
// run in its metadata - it cannot pass for a real invoice.
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args);
byte[] invoice = Sample.Data("invoice-cii.xml");
CompiledTemplate template = service.GetBuiltInTemplate(InvoiceSyntax.Cii);

foreach (string format in new[] { "pdf", "facturx", "facturx+ua" })
{
	Sample.Title("test run, format " + format);
	// What a format turns into for a test run is described in advance:
	OutputFormatInfo info = service.GetOutputFormats(InvoiceSyntax.Cii).First(f => f.Id == format);
	Console.WriteLine("  " + info.Id + ": " + info.TestRun);
	ConvertResult r = await service.TestRunAsync(template, invoice, format, new LocaleSettings("de", "de-DE"));
	if (Sample.Report("test run", r))
		Sample.Write("testrun-" + format.Replace('+', '_') + ".pdf", r.Pdf);
	Sample.Expect(r.Success && r.ActualConformance.Contains("encrypted"), "a test run is an encrypted plain PDF");
}

// A test run of a client's template (sandboxed) - the usual case in a template editor:
Sample.Title("test run of a client's template");
CompiledTemplate foreign = await service.CompileAsync(Sample.Template("foreign-invoice.xsl"), TemplateTrust.User, "foreign-invoice.xsl");
ConvertResult fr = await service.TestRunAsync(foreign, Sample.Data("invoice-ubl.xml"));
if (Sample.Report("test run", fr))
	Sample.Write("testrun-foreign.pdf", fr.Pdf);
Sample.Expect(fr.Success, "the client's template test run");

return Sample.ExitCode;
