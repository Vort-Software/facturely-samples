// Templates: the built-in one, your own (trusted) and a client's (sandboxed); how sandbox refusals come back; caching compiled
// templates by their hash.
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
using System.Collections.Concurrent;
using Facturely.Localization;
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args, timeout: TimeSpan.FromSeconds(10));
byte[] invoice = Sample.Data("invoice-ubl.xml");
var locale = new LocaleSettings("en", "en-GB");

// --- 1. Built-in template: ubl2fo / cii2fo / cio2fo inside the library, chosen here by the document's syntax.
Sample.Title("built-in template");
CompiledTemplate builtIn = service.GetBuiltInTemplate(FacturelyService.DetectSyntax(invoice));
ConvertResult r = await service.ConvertAsync(builtIn, invoice, "pdf", locale);
if (Sample.Report(builtIn.Name, r)) Sample.Write("template-builtin.pdf", r.Pdf);
Sample.Expect(r.Success, "the built-in template converts");
// The text of a built-in template is the starting point for "customize your layout":
Console.WriteLine("  ubl2fo.xsl has " + FacturelyService.GetBuiltInTemplateText(InvoiceSyntax.Ubl).Length + " characters");

// --- 2. Your own template: XSL your team wrote and reviewed. TemplateTrust.BuiltIn = full XSLT, no sandbox.
Sample.Title("own template (TemplateTrust.BuiltIn)");
CompiledTemplate own = await service.CompileAsync(Sample.Template("own-invoice.xsl"), TemplateTrust.BuiltIn, "own-invoice.xsl");
r = await service.ConvertAsync(own, invoice, "pdf", locale);
if (Sample.Report(own.Name, r)) Sample.Write("template-own.pdf", r.Pdf);
Sample.Expect(r.Success, "the own template converts");

// --- 3. A client's template: ALWAYS TemplateTrust.User. Plain XSLT and XSL-FO work; the sandbox allows no document(), no
// xsl:include / xsl:import, no scripts or extension objects (except the invoice formatter), no files but fonts, and limits time
// and recursion. Nothing is thrown: errors come back in CompiledTemplate.Errors or ConvertResult.Errors.
Sample.Title("client's template (TemplateTrust.User)");
CompiledTemplate foreign = await service.CompileAsync(Sample.Template("foreign-invoice.xsl"), TemplateTrust.User, "foreign-invoice.xsl");
r = await service.ConvertAsync(foreign, invoice, "pdf", locale);
if (Sample.Report(foreign.Name, r)) Sample.Write("template-foreign.pdf", r.Pdf);
Sample.Expect(r.Success, "the client's template converts");

foreach (string unsafeTemplate in new[] { "foreign-unsafe-document.xsl", "foreign-unsafe-include.xsl", "foreign-unsafe-script.xsl", "foreign-unsafe-recursion.xsl" })
{
	Sample.Title("client's template " + unsafeTemplate + " (refused by the sandbox)");
	CompiledTemplate t = await service.CompileAsync(Sample.Template(unsafeTemplate), TemplateTrust.User, unsafeTemplate);
	if (!t.Success)
	{
		// refused at compilation: include, script
		Sample.Errors("compile", t.Errors);
		continue;
	}
	// compiled, refused when it runs: document(), endless recursion (stopped by the recursion / time limit)
	r = await service.ConvertAsync(t, invoice, "pdf", locale);
	Sample.Report("convert", r);
	Sample.Expect(!r.Success, unsafeTemplate + " must not convert");
}

// --- 4. Caching. CompileAsync caches by the hash of the template text (and its trust and name): compiling the same text again
// returns the same instance at once. For many clients' templates keep your own cache keyed by CompiledTemplate.Hash (or by your
// template id + hash), so that an edited template is compiled again and an unchanged one never is.
Sample.Title("compiled template cache");
var cache = new ConcurrentDictionary<string, CompiledTemplate>();
string text = Sample.Template("foreign-invoice.xsl");
var watch = System.Diagnostics.Stopwatch.StartNew();
CompiledTemplate first = await service.CompileAsync(text, TemplateTrust.User, "client-42.xsl");
long firstMs = watch.ElapsedMilliseconds;
cache[first.Hash] = first;
watch.Restart();
CompiledTemplate again = await service.CompileAsync(text, TemplateTrust.User, "client-42.xsl");
Console.WriteLine("  hash " + first.Hash.Substring(0, 16) + "...: first compile " + firstMs + " ms, again " + watch.ElapsedMilliseconds +
	" ms, same instance: " + ReferenceEquals(first, again) + ", in own cache: " + cache.ContainsKey(again.Hash));
Sample.Expect(ReferenceEquals(first, again), "the service returns the cached instance");
CompiledTemplate edited = await service.CompileAsync(text.Replace("Georgia", "Verdana"), TemplateTrust.User, "client-42.xsl");
Console.WriteLine("  edited template: new hash " + edited.Hash.Substring(0, 16) + "..., compiled again");
Sample.Expect(edited.Hash != first.Hash, "an edited template has another hash");

return Sample.ExitCode;
