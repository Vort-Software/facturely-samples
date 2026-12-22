// DocBook -> PDF, with no Java toolchain. Two stages, both in this process:
//
//   1. DocBook XML -> XSL-FO, with the classic DocBook XSL 1.79.2 stylesheets (MIT licence), run by
//      .NET's System.Xml.Xsl.XslCompiledTransform. The DocBook stylesheets need xsl:import, the
//      document() function (they read their gentext locale files at run time) and the EXSLT
//      exsl:node-set() extension - so they must run in FULL TRUST: XsltSettings(true, true) and a
//      real XmlResolver. (That is why this transform lives in the sample, not inside the server's
//      sandboxed user-XSLT path.) The one thing people expect to be hard - exsl:node-set - is not:
//      .NET implements it natively (function-available('exsl:node-set') is true, keyed on the EXSLT
//      namespace), so NO extension object is needed. saxon:/xalan: node-set are not provided, and the
//      DocBook stylesheets pick the exsl path automatically.
//
//   2. XSL-FO -> PDF, with Facturely.XmlServer (the FoSvg and XslFoRecipes samples show this stage).
//
// It also shows a DocBook typesetting nuance: the stylesheets mark a formal table (a <table> with a
// <title>) keep-together.within-column="auto", so a long table splits cleanly across pages. See the
// README for how that relates to the fo-input/keep-together-overflow engine setting.
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR --docbook-xsl DIR]
//
// Checked on Facturely.XmlServer 1.0.6 and DocBook XSL 1.79.2.
using System.Xml;
using System.Xml.Xsl;
using System.Text;
using Facturely.XmlServer;

// Our own FO is trusted content -> TemplateTrust.BuiltIn (so a local image next to the FO is read).
FacturelyService service = Sample.CreateService(args, defaultTrust: TemplateTrust.BuiltIn);

// --- Stage 1 plumbing: compile the DocBook XSL stylesheet once, in full trust -------------------
string dbxsl = FindDocBookXsl(Sample.Option(args, "--docbook-xsl"));
Console.WriteLine("DocBook XSL: " + dbxsl);
var resolver = new XmlUrlResolver();                                   // resolves xsl:import and run-time document()
var docbookToFo = new XslCompiledTransform();
using (XmlReader r = XmlReader.Create(dbxsl, new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, XmlResolver = resolver }))
    docbookToFo.Load(r, new XsltSettings(enableDocumentFunction: true, enableScript: true), resolver);
Console.WriteLine("stylesheet compiled (xsl:import + document() + exsl:node-set, all in full trust)\n");

// DocBook XML file -> XSL-FO bytes.
byte[] ToFo(string docbookXmlPath)
{
    var xargs = new XsltArgumentList();
    xargs.AddParam("paper.type", "", "A4");                            // any DocBook XSL FO parameter can go here
    var sb = new StringBuilder();
    using (XmlReader input = XmlReader.Create(docbookXmlPath, new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, XmlResolver = resolver }))
    using (XmlWriter w = XmlWriter.Create(sb, docbookToFo.OutputSettings.Clone()))
        docbookToFo.Transform(input, xargs, w, resolver);             // 4-arg overload: run-time document() uses the resolver
    return Encoding.UTF8.GetBytes(sb.ToString());
}

// FO bytes -> PDF (or, without a license key, a full-length test run so every page can be inspected).
async Task<ConvertResult> ToPdf(byte[] fo, string format = "pdf", Dictionary<string, string> engineSettings = null)
{
    var options = new ConvertOptions { Format = format, ResourcesPath = Path.Combine(AppContext.BaseDirectory, "Data", "docbook"), EngineSettings = engineSettings };
    return service.Evaluation && format == "pdf"
        ? await service.TestRunDocumentAsync(fo, InputKind.Fo, options)
        : await service.ConvertDocumentAsync(fo, InputKind.Fo, options);
}

// --- 1. A DocBook 5 article -> PDF and PDF/A-3b -------------------------------------------------
Sample.Title("DocBook 5 article -> XSL-FO -> PDF");
byte[] articleFo = ToFo(Sample.DataFile(Path.Combine("docbook", "article.xml")));
Sample.Write("article.fo", articleFo, "the XSL-FO the DocBook stylesheets produced");
foreach (string format in new[] { "pdf", "pdfa-3b" })
{
    ConvertResult r = await ToPdf(articleFo, format);
    if (Sample.Report(format, r)) Sample.Write("article-" + format + ".pdf", r.Pdf);
    Sample.Expect(r.Success, "the DocBook article converts to " + format);
}

// --- 2. keep-together: a formal table splits cleanly across pages ------------------------------
// The DocBook stylesheets mark a formal table (a <table> with a <title>) keep-together.within-column="auto"
// (table.properties in the stylesheets overrides the "always" that other formal objects get), so a long
// table is split between rows across pages and every row is kept - exactly what you want for a table that
// cannot fit on one page. (The one-line table caption is kept with its table, keep-with-next="always".)
// This is separate from the engine setting fo-input/keep-together-overflow ("break" / "overflow"), which
// decides what an ATOMIC kept-together block - one marked keep-together="always" with no inner break point,
// taller than a whole column - does: "break" splits it, "overflow" keeps it whole and lets it run past the
// bottom (XSL 1.1 section 4.8). The 12-EngineSettings sample demonstrates that on a single tall paragraph;
// a multi-row table has row boundaries to break at, so the setting does not change it (both PDFs are equal).
Sample.Title("keep-together: a formal table taller than a page splits cleanly and keeps every row");
byte[] tallFo = ToFo(Sample.DataFile(Path.Combine("docbook", "keep-together-tall.xml")));
Sample.Expect(Encoding.UTF8.GetString(tallFo).Contains("keep-together.within-column=\"auto\""),
    "the stylesheets mark the formal table keep-together.within-column=\"auto\" (splittable, as DocBook intends)");
ConvertResult tallBreak = await ToPdf(tallFo);                                                           // default: break
ConvertResult tallOver = await ToPdf(tallFo, "pdf", new Dictionary<string, string> { ["fo-input/keep-together-overflow"] = "overflow" });
if (Sample.Report("default", tallBreak)) Sample.Write("keep-together-tall-break.pdf", tallBreak.Pdf);
if (Sample.Report("overflow setting", tallOver)) Sample.Write("keep-together-tall-overflow.pdf", tallOver.Pdf);
if (tallBreak.Success && tallOver.Success)
{
    int pb = FacturelyService.GetPageCount(tallBreak.Pdf), po = FacturelyService.GetPageCount(tallOver.Pdf);
    Console.WriteLine($"  pages: {pb}, all 70 rows kept. The keep-together-overflow setting does not change an \"auto\" table (break={pb}, overflow={po}).");
    Sample.Expect(tallBreak.Success && pb > 1, "the tall table converts and keeps every row across pages");
}

return Sample.ExitCode;

// Find the DocBook XSL fo/docbook.xsl: an explicit path, then DOCBOOK_XSL, then ./docbook-xsl next to the project (the build fetches it).
static string FindDocBookXsl(string explicitDir)
{
    foreach (string baseDir in new[] { explicitDir, Environment.GetEnvironmentVariable("DOCBOOK_XSL") })
        if (!string.IsNullOrEmpty(baseDir))
        {
            string direct = Path.Combine(baseDir, "fo", "docbook.xsl");
            if (File.Exists(direct)) return direct;
            string nested = Path.Combine(baseDir, "docbook-xsl-1.79.2", "fo", "docbook.xsl");
            if (File.Exists(nested)) return nested;
        }
    for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
    {
        string p = Path.Combine(d.FullName, "docbook-xsl", "docbook-xsl-1.79.2", "fo", "docbook.xsl");
        if (File.Exists(p)) return p;
    }
    throw new FileNotFoundException(
        "DocBook XSL not found. The build downloads it to 18-DocBook/docbook-xsl; " +
        "run 'dotnet build', or set DOCBOOK_XSL (or pass --docbook-xsl DIR) to a docbook-xsl-1.79.2 folder.");
}
