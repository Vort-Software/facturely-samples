// Trust and resources: what a document or template may read.
//   TemplateTrust.User (default) - content from your users: files ONLY from the resources folder (ConvertOptions.ResourcesPath),
//                                  no "..", no other absolute or UNC paths, no links out of the folder, no network; data: URIs work.
//                                  Without a folder: no files at all.
//   TemplateTrust.BuiltIn        - your own content: the engine as is, any path.
// What is refused comes back as a warning of kind "resource" - the conversion itself goes on.
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
using System.Text;
using Facturely.Localization;
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args);
string foFolder = Path.GetDirectoryName(Sample.DataFile(Path.Combine("fo", "letter.fo")));
string clientFolder = Path.GetDirectoryName(Sample.DataFile(Path.Combine("client", "client-template.xsl")));
byte[] invoice = Sample.Data("invoice-ubl.xml");

void Resources(ConvertResult r)
{
	var refused = r.Warnings.Where(w => w.Kind == "resource").ToList();
	Console.WriteLine("  resource warnings: " + (refused.Count == 0 ? "none" : ""));
	foreach (Warning w in refused) Console.WriteLine("    " + w.Text);
}

// --- 1. an FO file with an image next to it: the folder of the file is the resources folder
Sample.Title("FO file with its logo (User, folder of the file)");
ConvertResult r1 = await service.ConvertFileAsync(Path.Combine(foFolder, "letter.fo"));
if (Sample.Report("pdf", r1)) Sample.Write("res-file.pdf", r1.Pdf);
Resources(r1);
Sample.Expect(r1.Success && !r1.Warnings.Any(w => w.Kind == "resource"), "the logo next to the file is read");

// --- 2. FO as bytes (from a database, an upload ...) + an explicit resources folder
Sample.Title("FO bytes + ResourcesPath (User)");
byte[] letter = File.ReadAllBytes(Path.Combine(foFolder, "letter.fo"));
ConvertResult r2 = await service.ConvertDocumentAsync(letter, InputKind.Fo, new ConvertOptions { ResourcesPath = foFolder });
if (Sample.Report("pdf", r2)) Sample.Write("res-bytes.pdf", r2.Pdf);
Resources(r2);
Sample.Expect(r2.Success && !r2.Warnings.Any(w => w.Kind == "resource"), "the logo is read from the folder");
ConvertResult r2b = await service.ConvertDocumentAsync(letter, InputKind.Fo);
Console.WriteLine("  the same bytes without a folder:");
Resources(r2b);
Sample.Expect(r2b.Success && r2b.Warnings.Any(w => w.Kind == "resource"), "no folder - no files");

// --- 3. an FO that reaches out of its folder: refused for User, read for BuiltIn
string escapeFo = File.ReadAllText(Path.Combine(foFolder, "escape.fo"))
	.Replace("ABSOLUTE_PATH", Path.Combine(Path.GetDirectoryName(foFolder), "chart.svg").Replace('\\', '/'));
foreach (TemplateTrust trust in new[] { TemplateTrust.User, TemplateTrust.BuiltIn })
{
	Sample.Title("FO reaching out of its folder, TemplateTrust." + trust);
	ConvertResult r = await service.ConvertDocumentAsync(Encoding.UTF8.GetBytes(escapeFo), InputKind.Fo, new ConvertOptions { ResourcesPath = foFolder, Trust = trust });
	if (Sample.Report("pdf", r)) Sample.Write("res-escape-" + trust.ToString().ToLowerInvariant() + ".pdf", r.Pdf);
	Resources(r);
	int refused = r.Warnings.Count(w => w.Kind == "resource");
	Sample.Expect(trust == TemplateTrust.User ? refused >= 3 : refused == 0, trust + ": " + refused + " refused");
}

// --- 4. a client's template (User) with a logo file in the client's own resources folder
Sample.Title("client's template with its logo (User + the client's folder)");
CompiledTemplate client = await service.CompileAsync(File.ReadAllText(Path.Combine(clientFolder, "client-template.xsl")), TemplateTrust.User, "client-template.xsl");
ConvertResult r4 = await service.ConvertAsync(client, invoice, new ConvertOptions { ResourcesPath = clientFolder });
if (Sample.Report("pdf", r4)) Sample.Write("res-client-logo.pdf", r4.Pdf);
Resources(r4);
Sample.Expect(r4.Success && !r4.Warnings.Any(w => w.Kind == "resource"), "the client's logo is read");

Sample.Title("client's template, logo outside its folder (refused)");
ConvertResult r4b = await service.ConvertAsync(client, invoice, new ConvertOptions
{
	ResourcesPath = clientFolder,
	Locale = new LocaleSettings("en", null, null, new Dictionary<string, string> { ["logo"] = "../outside-logo.png" }),
});
if (Sample.Report("pdf", r4b)) Sample.Write("res-client-logo-outside.pdf", r4b.Pdf);
Resources(r4b);
Sample.Expect(r4b.Warnings.Any(w => w.Kind == "resource"), "the logo outside the folder is refused");

// --- 5. an SVG logo as a data: URI template parameter: works everywhere, no folder needed
Sample.Title("SVG logo as a data: URI parameter (User, no folder)");
string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"240\" height=\"60\"><rect width=\"240\" height=\"60\" rx=\"8\" fill=\"#2E7D32\"/>" +
	"<text x=\"18\" y=\"40\" font-family=\"Arial\" font-size=\"26\" fill=\"#ffffff\">Green Leaf Ltd</text></svg>";
string dataUri = "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
ConvertResult r5 = await service.ConvertAsync(client, invoice, new ConvertOptions
{
	Locale = new LocaleSettings("en", null, null, new Dictionary<string, string> { ["logo"] = dataUri }),
});
if (Sample.Report("pdf", r5)) Sample.Write("res-data-uri-logo.pdf", r5.Pdf);
Resources(r5);
Sample.Expect(r5.Success && !r5.Warnings.Any(w => w.Kind == "resource"), "the data: URI logo is drawn");

// --- 6. the service default: FacturelyOptions.DefaultTrust applies when a call names no trust (CompileAsync(xsl, name),
// ConvertOptions.Trust = null). An explicit trust in a call wins; the built-in templates are always BuiltIn.
Sample.Title("FacturelyOptions.DefaultTrust");
Console.WriteLine("  this service: DefaultTrust = " + service.Options.DefaultTrust + "; CompileAsync(xsl, name) -> " +
	(await service.CompileAsync(File.ReadAllText(Path.Combine(clientFolder, "client-template.xsl")), "client.xsl")).Trust);

return Sample.ExitCode;
