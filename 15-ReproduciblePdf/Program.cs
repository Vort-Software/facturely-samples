// Reproducible PDF output: the same input gives the same bytes when the creation time is pinned (FacturelyOptions.FixedCreationTime),
// and a golden-file check that fails on a real change. Goes with the article "Same input, same bytes: reproducible PDF output"
// (https://blog.facturely.io).
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR] [--update-golden]
//
// The pinned time comes from SOURCE_DATE_EPOCH (Unix seconds, https://reproducible-builds.org/specs/source-date-epoch/) when it is
// set, else 2026-01-01. Keep the fonts folder, the culture, the time zone and the package version the same between the runs you
// compare. pdfsame.py next to this file compares two PDFs while masking the trailer /ID (and with --loose dates and subset tags).
using Facturely.XmlServer;

DateTime pinned = long.TryParse(Environment.GetEnvironmentVariable("SOURCE_DATE_EPOCH"), out long epoch)
	? DateTimeOffset.FromUnixTimeSeconds(epoch).LocalDateTime
	: new DateTime(2026, 1, 1);

FacturelyService clockService = Sample.CreateService(args);
FacturelyService pinnedService = Sample.CreateService(args, configure: o => o.FixedCreationTime = pinned);
string report = Sample.DataFile(Path.Combine("fo", "report", "report.fo"));
string nextMonth = Sample.DataFile(Path.Combine("fo", "report", "report-nov.fo"));

// --- 1. the clock: two runs a second apart
Sample.Title("two runs with the current time");
byte[] clock1 = await Convert(clockService, report, "clock-1.pdf");
await Task.Delay(TimeSpan.FromSeconds(1.1));
byte[] clock2 = await Convert(clockService, report, "clock-2.pdf");
Console.WriteLine("  " + Compare(clock1, clock2) + " (the creation time is in the dates, and what is derived from it)");

// --- 2. pinned: two runs, the same bytes
Sample.Title("two runs with FixedCreationTime = " + pinned.ToString("yyyy-MM-dd HH:mm:ss") +
	(epoch != 0 ? " (SOURCE_DATE_EPOCH)" : ""));
byte[] pinned1 = await Convert(pinnedService, report, "pinned-1.pdf");
await Task.Delay(TimeSpan.FromSeconds(1.1));
byte[] pinned2 = await Convert(pinnedService, report, "pinned-2.pdf");
Console.WriteLine("  " + Compare(pinned1, pinned2));
Sample.Expect(pinned1.AsSpan().SequenceEqual(pinned2), "two pinned runs give the same bytes");

// --- 3. golden file: written on the first run (or with --update-golden), compared on every later run
Sample.Title("golden-file check");
string goldenDir = Path.Combine(Path.GetDirectoryName(Sample.Write("report.pdf", pinned1)), "golden");
Directory.CreateDirectory(goldenDir);
string golden = Path.Combine(goldenDir, "report.pdf");
if (args.Contains("--update-golden") || !File.Exists(golden))
{
	File.WriteAllBytes(golden, pinned1);
	Console.WriteLine("  golden file written: " + golden);
}
else if (File.ReadAllBytes(golden).AsSpan().SequenceEqual(pinned1))
	Console.WriteLine("  same bytes as " + golden);
else
{
	string actual = Path.Combine(goldenDir, "report.actual.pdf");
	File.WriteAllBytes(actual, pinned1);
	Console.WriteLine("  differs from " + golden + "; output saved as " + actual +
		" (fonts, package version, pinned time or input changed? run with --update-golden after an intended change)");
	Sample.Expect(false, "report.pdf matches the golden file");
}

// --- 4. a real change is caught: the next month's report (other title and period) with the same pinned time
Sample.Title("a changed input with the same pinned time");
byte[] changed = await Convert(pinnedService, nextMonth, "report-nov.pdf");
Console.WriteLine("  " + Compare(pinned1, changed));
Sample.Expect(!pinned1.AsSpan().SequenceEqual(changed), "a changed input gives other bytes");

return Sample.ExitCode;

static async Task<byte[]> Convert(FacturelyService service, string fo, string name)
{
	// ConvertFileAsync: the logo next to the FO file is found through the file's folder (ResourcesPath)
	ConvertResult r = await service.ConvertFileAsync(fo, new ConvertOptions { Format = "pdf" });
	Sample.Expect(Sample.Report(name, r), name + " converts");
	if (!r.Success)
		return Array.Empty<byte>();
	Sample.Write(name, r.Pdf);
	return r.Pdf;
}

static string Compare(byte[] a, byte[] b)
{
	if (a.AsSpan().SequenceEqual(b))
		return "same bytes (" + a.Length + ")";
	int i = 0;
	while (i < a.Length && i < b.Length && a[i] == b[i])
		i++;
	return "different: sizes " + a.Length + " / " + b.Length + ", first difference at byte " + i;
}
