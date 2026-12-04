using System.Globalization;
using Facturely.Localization;
using Facturely.XmlServer;

// Facturely.XmlServer sample: Convert.exe for e-invoices, public API only.
//
//   convert in.xml out.pdf [-format ID] [-lang de] [-culture de-DE]   built-in template, chosen by the XML root (UBL / CII / CIO)
//   convert in.xml out.pdf -own my.xsl [...]                          your own template, trusted (TemplateTrust.BuiltIn)
//   convert in.xml out.pdf -foreign client.xsl [...]                  a client's template, sandboxed (TemplateTrust.User)
//   convert formats in.xml                                             output formats for this invoice (and why some are unavailable)
//
// Other keys: -test (test run: works without a license, "TEST" on every page, encrypted), -license KEY (or the FACTURELY_LICENSE
// environment variable; without a key the output is the evaluation PDF: page images with a trial mark, at most 3 pages), -fonts DIR (or FACTURELY_FONTS; default: the
// Windows fonts folder), -attach file (repeatable), -attachments on|off (the invoice's own attachments; default: embedded only
// by facturx / orderx / PDF/A-3).
// Exit codes: 0 - done, 1 - conversion or template errors, 2 - usage.
static class Program
{
	static async Task<int> Main(string[] args)
	{
		if (args.Length == 0) return Usage();

		// --- arguments
		var files = new List<string>();
		var attach = new List<string>();
		string format = "pdf", lang = "en", culture = null, own = null, foreign = null, fonts = null;
		string license = Environment.GetEnvironmentVariable("FACTURELY_LICENSE");
		fonts = Environment.GetEnvironmentVariable("FACTURELY_FONTS");
		bool test = false;
		bool? invoiceAttachments = null;
		for (int i = 0; i < args.Length; i++)
		{
			string a = args[i];
			string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException("value missing after " + a);
			switch (a)
			{
				case "-format": format = Next(); break;
				case "-lang": lang = Next(); break;
				case "-culture": culture = Next(); break;
				case "-own": own = Next(); break;
				case "-foreign": foreign = Next(); break;
				case "-fonts": fonts = Next(); break;
				case "-license": license = Next(); break;
				case "-attach": attach.Add(Next()); break;
				case "-attachments": invoiceAttachments = Next() == "on"; break;
				case "-test": test = true; break;
				default: files.Add(a); break;
			}
		}

		// --- one service per process (in ASP.NET Core: a DI singleton); thread-safe
		var service = new FacturelyService(new FacturelyOptions
		{
			LicenseKey = license,
			// Fonts the layout may use. null = the fonts installed on the system; a folder (e.g. the fonts you ship)
			// makes the output independent of what happens to be installed.
			FontsPath = fonts ?? Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
			Timeout = TimeSpan.FromSeconds(60),
		});
		Console.WriteLine("license: " + (service.Edition ?? "evaluation") +
			(service.LicenseExpires.HasValue ? ", expires " + service.LicenseExpires.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "") +
			(string.IsNullOrEmpty(service.LicenseMessage) ? "" : " (" + service.LicenseMessage + ")"));

		if (files.Count == 2 && files[0] == "formats")
			return Formats(service, File.ReadAllBytes(files[1]));
		if (files.Count != 2) return Usage();

		byte[] xml = File.ReadAllBytes(files[0]);
		InvoiceSyntax syntax = FacturelyService.DetectSyntax(xml);
		Console.WriteLine("input: " + syntax + ", profile " + FacturelyService.DetectProfile(xml)?.Name);

		// --- the template: built-in, own or foreign
		CompiledTemplate template;
		if (own != null)
			// Your own template: trusted like the built-in ones. Use it only for XSL your team wrote and reviewed.
			template = await service.CompileAsync(File.ReadAllText(own), TemplateTrust.BuiltIn, Path.GetFileName(own));
		else if (foreign != null)
			// A client's template: always sandboxed - no document(), no xsl:include / import, no scripts or extension objects
			// (except the LocaleFormatter), time and recursion limits, no files but fonts. Errors come back, the process lives.
			template = await service.CompileAsync(File.ReadAllText(foreign), TemplateTrust.User, Path.GetFileName(foreign));
		else if (syntax != InvoiceSyntax.Unknown)
			template = service.GetBuiltInTemplate(syntax);
		else
		{
			Console.Error.WriteLine("not a UBL / CII / CIO invoice - give a template with -own or -foreign");
			return 1;
		}
		Console.WriteLine("template: " + template.Name + " (" + template.Trust + "), hash " + template.Hash);
		if (!template.Success)
			return Report("template", template.Errors);
		// In a service: compile once, cache by template.Hash (or by the client's template id), reuse for every invoice.

		// --- conversion
		var options = new ConvertOptions
		{
			Format = format,
			Locale = new LocaleSettings(lang, culture, new LocaleOptions(PaymentQrMode.Auto)),
			IncludeInvoiceAttachments = invoiceAttachments,
			Attachments = attach.Select(f => new PdfAttachment(Path.GetFileName(f), File.ReadAllBytes(f))).ToArray(),
		};
		ConvertResult r = test
			? await service.TestRunAsync(template, xml, options)
			: await service.ConvertAsync(template, xml, options);

		foreach (Warning w in r.Warnings)
			Console.WriteLine("warning [" + w.Kind + "] " + (w.Src != null ? w.Src + ": " : "") + w.Text);
		if (!r.Success)
			return Report("conversion", r.Errors);

		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(files[1])));
		File.WriteAllBytes(files[1], r.Pdf);
		Console.WriteLine("written: " + Path.GetFullPath(files[1]) + " - " + r.Pages + " page(s), " + r.ActualConformance +
			(r.Evaluation ? ", EVALUATION output" : "") +
			(r.Attachments.Count > 0 ? ", attachments: " + string.Join(", ", r.Attachments) : "") +
			(r.PaymentQr != null ? ", payment QR " + r.PaymentQr.Kind : ""));
		return 0;
	}

	static int Formats(FacturelyService service, byte[] xml)
	{
		foreach (OutputFormatInfo f in service.GetOutputFormats(xml))
			Console.WriteLine((f.Available ? "  " : "- ") + f.Id.PadRight(16) + f.DisplayName + (f.Available ? "" : "  [" + f.UnavailableReason + "]"));
		return 0;
	}

	static int Report(string what, IReadOnlyList<TemplateError> errors)
	{
		foreach (TemplateError e in errors)
			Console.Error.WriteLine(what + " error [" + e.Kind + "] " + (e.Src != null ? e.Src + " " : "") +
				(e.Line > 0 ? "(" + e.Line + "," + e.Column + ") " : "") + e.Text);
		return 1;
	}

	static int Usage()
	{
		Console.WriteLine("convert in.xml out.pdf [-format pdf|pdfa-3b|pdfa-3a+ua|facturx|...] [-lang de] [-culture de-DE] [-test]");
		Console.WriteLine("convert in.xml out.pdf -own my.xsl          your trusted template");
		Console.WriteLine("convert in.xml out.pdf -foreign client.xsl  a client's template (sandbox)");
		Console.WriteLine("convert formats in.xml");
		Console.WriteLine("keys: -license KEY (or FACTURELY_LICENSE), -fonts DIR, -attach file, -attachments on|off");
		return 2;
	}
}
