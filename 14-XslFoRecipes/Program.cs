// XSL-FO recipes for multi-page reports: running headers (fo:marker / fo:retrieve-marker), "continued" captions and running
// subtotals (fo:retrieve-table-marker), repeated table headers, Page x of y, first / last / blank page masters, keeps.
// The FO files are in Data/fo/recipes (A5 pages, Arial); each one renders to out/<name>.pdf. They go with the article
// "Running headers, continued tables and Page x of y in XSL-FO" (https://blog.facturely.io). Checked on Facturely.XmlServer 1.0.5.
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
//
// The same files with Apache FOP (fop.xconf next to this file registers Arial; change the font paths outside Windows):
//   fop -c fop.xconf ../Data/fo/recipes/02-continued-table.fo 02-continued-table.pdf
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args);

// Without a license key a test run (TestRunDocumentAsync: the real layout with "TEST" on every page) instead of the evaluation
// output, which keeps only the first 3 pages, as images: these recipes are about what happens on pages 2, 3 and later.
if (service.Evaluation)
	Console.WriteLine("no license key: test runs (TEST on every page) instead of the evaluation output");

var recipes = new (string File, string What)[]
{
	("01-running-headers.fo",         "1. running header: section and first / last entry of the page (first-starting-within-page, first-including-carryover, last-ending-within-page)"),
	("01b-marker-on-heading.fo",      "1. the same with the marker on the heading block"),
	("02-continued-table.fo",         "2. 'continued' caption and running subtotal in the table header / footer (fo:retrieve-table-marker)"),
	("02b-omit-header-at-break.fo",   "3. table-omit-header-at-break=\"true\": the header only at the start of the table"),
	("03-page-x-of-y.fo",             "4. Page x of y: fo:page-number-citation-last on the page-sequence (and fo:page-number-citation)"),
	("04-page-masters.fo",            "5. first / rest / last / blank page masters, force-page-count=\"even\""),
	("04d-last-on-forced-page.fo",    "5. force-page-count=\"even\" without a blank alternative: the added page is the last page and gets the last master"),
	("04b-one-page-without-only.fo",  "5. a one-page document without a page-position=\"only\" master"),
	("04c-one-page-with-only.fo",     "5. a one-page document with a page-position=\"only\" master"),
	("05-keeps.fo",                   "6. keep-with-next on the headings, keep-together on the summary boxes"),
	("05b-no-keeps.fo",               "6. the same without keeps: the heading can end a page"),
	("05-keeps-30words.fo",           "6. keeps, paragraphs of 30 words"),
	("05b-no-keeps-30words.fo",       "6. no keeps, paragraphs of 30 words"),
	("05-keeps-62words.fo",           "6. keeps, paragraphs of 62 words (the summary box moves whole)"),
	("05b-no-keeps-62words.fo",       "6. no keeps, paragraphs of 62 words (the summary box splits)"),
};

foreach ((string file, string what) in recipes)
{
	Sample.Title(what);
	string fo = Sample.DataFile(Path.Combine("fo", "recipes", file));
	byte[] bytes = File.ReadAllBytes(fo);
	var options = new ConvertOptions { Format = "pdf", ResourcesPath = Path.GetDirectoryName(fo) };
	ConvertResult r = service.Evaluation
		? await service.TestRunDocumentAsync(bytes, InputKind.Fo, options)
		: await service.ConvertDocumentAsync(bytes, InputKind.Fo, options);
	if (Sample.Report(file, r))
		Sample.Write(Path.ChangeExtension(file, ".pdf"), r.Pdf);
	Sample.Expect(r.Success, file + " converts");
}

return Sample.ExitCode;
