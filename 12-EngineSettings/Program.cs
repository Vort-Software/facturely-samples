// XSL-FO engine settings: the layout rules you can change - how a kept-together block taller than a page behaves, where
// absolute-position="fixed" is measured from, the factor of line-height="normal", the widths of thin / medium / thick, line
// breaking characters, the default font, bookmarks, PDF size, the size of px ...
//
// Settings are "section/name" = value pairs. Give them for the whole service (FacturelyOptions.EngineSettings) or for one call
// (ConvertOptions / DocumentOptions / PreviewOptions.EngineSettings, over the service ones). FacturelyService.GetEngineSettings()
// lists every setting with its default and values. For each setting this sample converts a small FO file in Data/fo/settings twice -
// with the default and with another value - and writes both PDFs: open them side by side.
//
// Without a license key the sample makes test runs (TestRunDocumentAsync: a real layout with "TEST" on every page) instead of the
// evaluation output, whose pages are images: so the differences can be seen and checked without a key too.
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args);
if (service.Evaluation)
	Console.WriteLine("no license key: test runs (TEST on every page) instead of the evaluation output");

// --- 1. what can be set
Sample.Title("the settings (FacturelyService.GetEngineSettings)");
IReadOnlyList<EngineSettingInfo> all = FacturelyService.GetEngineSettings();
foreach (EngineSettingInfo s in all)
	Console.WriteLine("  " + s.Name.PadRight(38) + ("= " + (s.Default == "" ? "\"\"" : s.Default)).PadRight(16) +
		(s.Values != null ? "[" + string.Join(" | ", s.Values) + "] " : "") + s.Description);
Sample.Expect(all.Any(s => s.Name == "fo-input/keep-together-overflow"), "the list names fo-input/keep-together-overflow");

// --- 2. one call: the default against another value
// (file in Data/fo/settings, setting, the other value, what to look at)
var cases = new (string File, string Setting, string Value, string Look, bool Visible)[]
{
	("keep-together.fo", "fo-input/keep-together-overflow", "overflow", "the paragraph is broken over pages (4 pages) / stays whole on a page of its own and runs past the bottom, cut off (3 pages)", true),
	("fixed-container.fo", "fo-input/fixed-container-reference", "page", "the blue box sits at the margin corner / at the sheet corner", true),
	("extended-dimensions.fo", "fo-input/extended-dimensions", "true", "the block is as wide as the column / 60 x 25 mm", true),
	("line-height.fo", "fo-input/line-height", "1.4", "line-height=\"normal\" is 1.0 / 1.4 times the font's line height", true),
	("borders.fo", "fo-input/border-thick", "2pt", "border-width=\"thick\" is 5 pt / 2 pt", true),
	("cant-break.fo", "fo-input/cant-break-after", "-/", "lines may end after - and / / they may not", true),
	("default-font.fo", "fonts/font-family", "Times New Roman", "text without font-family is Arial / Times New Roman", true),
	("default-font.fo", "fonts/font-size", "14", "text without font-size is 10 pt / 14 pt", true),
	("bookmarks.fo", "pdf-output/use-bookmarks", "false", "the PDF has an outline (bookmarks panel) / has none", false),
	("px-per-inch.fo", "general-input/px-per-inch", "72", "the 300px bar is 79.4 mm / 105.8 mm wide", true),
	("fit-text.fo", "fo-input/fit-text", "true", "the line is cut off at the box edge / squeezed into the box", true),
};
foreach (var c in cases)
{
	Sample.Title(c.Setting + " = " + c.Value + " (" + c.File + ")");
	Console.WriteLine("  look at: " + c.Look);
	string fo = Sample.DataFile(Path.Combine("fo", "settings", c.File));
	string name = Path.GetFileNameWithoutExtension(c.File) + "-" + c.Setting.Substring(c.Setting.IndexOf('/') + 1);

	ConvertResult before = await Convert(service, fo, null);
	ConvertResult after = await Convert(service, fo, new Dictionary<string, string> { [c.Setting] = c.Value });
	if (Sample.Report("default", before)) Sample.Write(name + "-default.pdf", before.Pdf);
	if (Sample.Report(c.Value, after)) Sample.Write(name + "-" + Safe(c.Value) + ".pdf", after.Pdf);
	Sample.Expect(before.Success && after.Success, c.Setting + " converts");
	if (before.Success && after.Success)
		Sample.Expect(c.Visible ? await Differ(service, before.Pdf, after.Pdf) : !before.Pdf.AsSpan().SequenceEqual(after.Pdf), "the setting changes the output");
}

// --- 3. for the whole service: every conversion of this service uses these settings, a call can still override them.
// (A second service only to show it; in an application create ONE service per process and put the settings there.)
Sample.Title("service-wide settings (FacturelyOptions.EngineSettings)");
var house = new FacturelyService(new FacturelyOptions
{
	LicenseKey = service.Options.LicenseKey,
	FontsPath = service.Options.FontsPath,
	EngineSettings = new Dictionary<string, string>
	{
		["fonts/font-family"] = "Georgia",
		["fonts/font-size"] = "11",
		["fo-input/keep-together-overflow"] = "overflow",
	},
});
string defaultFont = Sample.DataFile(Path.Combine("fo", "settings", "default-font.fo"));
ConvertResult houseStyle = await house.ConvertFileAsync(defaultFont);
if (Sample.Report("service settings", houseStyle)) Sample.Write("service-wide-georgia-11.pdf", houseStyle.Pdf);
// the call wins over the service
ConvertResult overridden = await house.ConvertFileAsync(defaultFont, new ConvertOptions
{
	EngineSettings = new Dictionary<string, string> { ["fonts/font-size"] = "16" },
});
if (Sample.Report("call over service", overridden)) Sample.Write("service-wide-georgia-16.pdf", overridden.Pdf);
Sample.Expect(houseStyle.Success && overridden.Success, "service-wide settings");

// --- 4. what is refused: a setting the service controls, an unknown one, a value out of range. A call gets errors of kind
// "settings" (no exception); a wrong setting in FacturelyOptions makes the FacturelyService constructor throw ArgumentException.
Sample.Title("refused settings");
foreach (var (setting, value) in new[]
{
	("pdf-output/pdf-version", "1.7"),            // the output format decides: ConvertOptions.Format
	("security/user-password", "secret"),         // encryption belongs to the service (test runs)
	("fo-input/no-such-setting", "1"),            // unknown
	("fo-input/line-height", "3"),                // out of range (0.8 - 1.5)
	("fo-input/keep-together-overflow", "maybe"), // not one of its values
})
{
	ConvertResult r = await service.ConvertFileAsync(defaultFont, new ConvertOptions
	{
		EngineSettings = new Dictionary<string, string> { [setting] = value },
	});
	Sample.Report(setting + " = " + value, r);
	Sample.Expect(!r.Success && r.Errors.All(e => e.Kind == "settings"), setting + " is refused with a settings error");
}
try
{
	_ = new FacturelyService(new FacturelyOptions { EngineSettings = new Dictionary<string, string> { ["general-output/creation-time"] = "2026-01-01" } });
	Sample.Expect(false, "the constructor refuses a controlled setting");
}
catch (ArgumentException e)
{
	Console.WriteLine("  FacturelyOptions: ArgumentException: " + e.Message);
}

return Sample.ExitCode;

static string Safe(string value) => new string(value.Select(ch => char.IsLetterOrDigit(ch) || ch == '.' ? ch : '_').ToArray());

// A conversion of the FO file with these settings; without a license key a test run (the evaluation output has image pages).
static Task<ConvertResult> Convert(FacturelyService service, string fo, Dictionary<string, string> settings)
{
	var options = new ConvertOptions { EngineSettings = settings };
	if (!service.Evaluation)
		return service.ConvertFileAsync(fo, options);
	options.ResourcesPath = Path.GetDirectoryName(fo);
	return service.TestRunDocumentAsync(File.ReadAllBytes(fo), InputKind.Fo, options);
}

// Do the pages look different? (Page count, then the first page drawn as PNG.)
static async Task<bool> Differ(FacturelyService service, byte[] a, byte[] b)
{
	if (FacturelyService.GetPageCount(a) != FacturelyService.GetPageCount(b))
		return true;
	byte[] pa = await service.RenderPageAsync(a, 1, 72), pb = await service.RenderPageAsync(b, 1, 72);
	return !pa.AsSpan().SequenceEqual(pb);
}
