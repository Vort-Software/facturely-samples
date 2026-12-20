// Accessible PDF (PDF/UA): an e-invoice with the built-in template and a small XSL-FO document, each as PDF/UA-1, PDF/UA-2 and
// PDF/A-3a + PDF/UA-1, then an optional check with veraPDF. Goes with the article "Accessible invoices: what PDF/UA actually
// requires, and how to check it" (https://blog.facturely.io/accessible-invoices-what-pdf-ua-actually-requires-and-how-to-check-it).
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR] [--verapdf PATH-TO-verapdf(.bat)]
//
// The FO document (Data/fo/accessible/statement.fo) shows what a template adds for PDF/UA: xml:lang, a title (fx:document-info),
// heading roles (fx:pdftag), alternate text for the logo and the payment QR code (fx:alttext), a table header, a list, a link;
// running header and footer become artifacts. The built-in invoice templates already carry all of this.
//
// Without a license key the PDFs are the evaluation output: the first 3 pages as images with a trial mark, no tags and no PDF/UA or
// PDF/A claim - nothing a validator can accept. Validate the output of a licensed run.
using System.Diagnostics;
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args);
var written = new List<(string Path, string[] Profiles)>();

if (service.Evaluation)
	Console.WriteLine("no license key: the PDFs below are the evaluation output (page images, no tags, no PDF/UA or PDF/A claim);" +
		Environment.NewLine + "run with --license KEY (or FACTURELY_LICENSE) for tagged, validatable output");

// veraPDF profiles per format: what the file claims and a validator should accept
var formats = new (string Id, string What, string[] Profiles)[]
{
	("pdfua-1",    "PDF/UA-1 (ISO 14289-1): tagged PDF 1.7, what most accessibility requirements ask for", new[] { "ua1" }),
	("pdfua-2",    "PDF/UA-2 (ISO 14289-2): tagged PDF 2.0",                                              new[] { "ua2" }),
	("pdfa-3a+ua", "PDF/A-3a + PDF/UA-1: archival and accessible in one file (invoices, contracts)",       new[] { "3a", "ua1" }),
};

// --- 1. an e-invoice (UBL) with the built-in template: headings, tables, the payment QR code and the logo slot are tagged already
Sample.Title("UBL invoice, built-in template");
CompiledTemplate ubl = service.GetBuiltInTemplate(InvoiceSyntax.Ubl);
byte[] invoice = Sample.Data("invoice-ubl.xml");
foreach ((string id, string what, string[] profiles) in formats)
{
	if (id == "pdfua-2")
		continue; // the invoice as PDF/UA-1 and PDF/A-3a + UA; PDF/UA-2 is shown with the FO document below
	ConvertResult r = await service.ConvertAsync(ubl, invoice, new ConvertOptions { Format = id });
	Keep("invoice-" + Name(id) + ".pdf", id, what, profiles, r);
}

// --- 2. an XSL-FO document written for PDF/UA (the logo next to it is found through the file's folder)
Sample.Title("XSL-FO document: Data/fo/accessible/statement.fo");
string fo = Sample.DataFile(Path.Combine("fo", "accessible", "statement.fo"));
foreach ((string id, string what, string[] profiles) in formats)
{
	ConvertResult r = await service.ConvertFileAsync(fo, new ConvertOptions { Format = id });
	Keep("statement-" + Name(id) + ".pdf", id, what, profiles, r);
}

// --- 3. what a FO document can become (Accessible = tagged)
Console.WriteLine();
Console.WriteLine("  formats of an FO document (* = tagged / accessible):");
foreach (OutputFormatInfo f in service.GetOutputFormats(InputKind.Fo))
	if (f.Available)
		Console.WriteLine("    " + (f.Accessible ? "* " : "  ") + f.Id.PadRight(14) + f.Conformance);

// --- 4. optional: veraPDF
Sample.Title("veraPDF");
string verapdf = Sample.Option(args, "--verapdf") ?? Environment.GetEnvironmentVariable("VERAPDF");
if (string.IsNullOrEmpty(verapdf))
{
	Console.WriteLine("  not run: give the veraPDF command line with --verapdf PATH or the environment variable VERAPDF, or run it yourself:");
	Console.WriteLine("    verapdf --format text --flavour ua1 out/statement-pdfua-1.pdf");
	Console.WriteLine("    verapdf --format text --flavour ua2 out/statement-pdfua-2.pdf");
	Console.WriteLine("    verapdf --format text --flavour 3a  out/statement-pdfa-3a_ua.pdf   (and --flavour ua1 for the same file)");
	Console.WriteLine("  veraPDF is free and open source: https://verapdf.org/ (needs Java). Automated checks cannot judge whether the");
	Console.WriteLine("  alternate text is meaningful or the reading order makes sense: listen to the file with a screen reader too.");
}
else
{
	if (service.Evaluation)
		Console.WriteLine("  evaluation output: it claims no PDF/UA or PDF/A conformance, so veraPDF fails it; run with a license key");
	foreach ((string path, string[] profiles) in written)
		foreach (string profile in profiles)
		{
			(bool? pass, string line) = RunVeraPdf(verapdf, profile, path);
			Console.WriteLine("  " + (pass == true ? "PASS" : pass == false ? "FAIL" : "????") + "  " + profile.PadRight(4) + Path.GetFileName(path) +
				(pass == null ? "  " + line : ""));
			Sample.ExpectLicensed(pass == true, Path.GetFileName(path) + " passes veraPDF " + profile);
		}
}

return Sample.ExitCode;

void Keep(string file, string id, string what, string[] profiles, ConvertResult r)
{
	Console.WriteLine("  " + id + ": " + what);
	Sample.Expect(Sample.Report(file, r), file + " converts");
	if (!r.Success)
		return;
	written.Add((Sample.Write(file, r.Pdf), profiles));
	Sample.ExpectLicensed(r.ActualConformance.Contains("PDF/UA"), file + " claims PDF/UA (" + r.ActualConformance + ")");
}

static string Name(string id) => id.Replace('+', '_');

// veraPDF 1.x: "verapdf --format text --flavour <profile> <file>" prints "PASS <file> <profile>" or "FAIL <file> <profile>".
// On Windows verapdf.bat is started directly (CreateProcess runs .bat files through cmd).
static (bool? Pass, string Line) RunVeraPdf(string verapdf, string profile, string file)
{
	var psi = new ProcessStartInfo(verapdf) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
	foreach (string a in new[] { "--format", "text", "--flavour", profile, file })
		psi.ArgumentList.Add(a);
	try
	{
		using Process p = Process.Start(psi);
		Task<string> err = p.StandardError.ReadToEndAsync();
		string output = p.StandardOutput.ReadToEnd();
		p.WaitForExit();
		err.Wait();
		foreach (string line in output.Split('\n'))
		{
			string t = line.Trim();
			if (t.StartsWith("PASS ", StringComparison.Ordinal))
				return (true, t);
			if (t.StartsWith("FAIL ", StringComparison.Ordinal))
				return (false, t);
		}
		return (null, (output + err.Result).Trim());
	}
	catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
	{
		return (null, "cannot start " + verapdf + ": " + e.Message);
	}
}
