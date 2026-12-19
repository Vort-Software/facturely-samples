// Shared by all samples: creating the service, finding the sample files, writing the output, reporting errors.
using System.Globalization;
using Facturely.XmlServer;

static class Sample
{
	static string outDir;
	static int failures;
	static bool evaluation;

	/// <summary>
	/// The service of a sample. In an application create ONE FacturelyService per process and share it (it is thread-safe and
	/// caches compiled templates); in ASP.NET Core register it as a singleton (see the WebApi sample).
	/// </summary>
	/// <param name="args">Command line: --license KEY, --fonts DIR, --out DIR (all optional).</param>
	/// <param name="configure">Optional: changes more options before the service is created (e.g. FixedCreationTime).</param>
	public static FacturelyService CreateService(string[] args, TimeSpan? timeout = null, TemplateTrust defaultTrust = TemplateTrust.User,
		Action<FacturelyOptions> configure = null)
	{
		string license = Option(args, "--license") ?? Environment.GetEnvironmentVariable("FACTURELY_LICENSE");
		string fonts = Option(args, "--fonts") ?? Environment.GetEnvironmentVariable("FACTURELY_FONTS") ?? DefaultFonts();
		outDir = Path.GetFullPath(Option(args, "--out") ?? "out");
		Directory.CreateDirectory(outDir);
		var options = new FacturelyOptions
		{
			// Without a key (or with an invalid / expired one) a PDF is the evaluation output (page images with a trial mark, at most
			// 3 pages); previews and PNG pages carry an evaluation watermark.
			LicenseKey = license,
			// The fonts the layout may use. Without a folder the fonts installed on the system.
			FontsPath = fonts,
			Timeout = timeout ?? TimeSpan.FromSeconds(60),
			// Trust of templates and XSL-FO / SVG documents whose call does not name one. Keep User (the sandbox) unless the
			// service never sees content from end users.
			DefaultTrust = defaultTrust,
		};
		configure?.Invoke(options);
		var service = new FacturelyService(options);
		evaluation = service.Evaluation;
		Console.WriteLine("license: " + (service.Evaluation ? "EVALUATION (watermark)" : "edition " + service.Edition) +
			(service.LicenseExpires.HasValue && service.LicenseExpires.Value != DateTime.MaxValue
				? ", expires " + service.LicenseExpires.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "") +
			" - " + service.LicenseMessage);
		Console.WriteLine("fonts:   " + (fonts ?? "(system fonts)"));
		Console.WriteLine("output:  " + outDir);
		Console.WriteLine();
		return service;
	}

	/// <summary>The Windows fonts folder; on Linux / macOS a common system folder if it exists (better: pass --fonts).</summary>
	static string DefaultFonts()
	{
		if (OperatingSystem.IsWindows())
			return Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
		foreach (string d in new[] { "/usr/share/fonts", "/usr/local/share/fonts", "/Library/Fonts" })
			if (Directory.Exists(d))
				return d;
		return null;
	}

	public static string Option(string[] args, string name)
	{
		int i = Array.IndexOf(args, name);
		return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
	}

	/// <summary>A file of the Data folder (copied next to the executable).</summary>
	public static string DataFile(string name) => Path.Combine(AppContext.BaseDirectory, "Data", name);

	public static byte[] Data(string name) => File.ReadAllBytes(DataFile(name));

	/// <summary>A template of the Templates folder.</summary>
	public static string Template(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Templates", name));

	/// <summary>Writes an output file and says so.</summary>
	public static string Write(string name, byte[] bytes, string note = null)
	{
		string path = Path.Combine(outDir ?? Path.GetFullPath("out"), name);
		File.WriteAllBytes(path, bytes);
		Console.WriteLine("  -> " + path + " (" + bytes.Length.ToString("N0", CultureInfo.InvariantCulture) + " bytes" + (note == null ? "" : ", " + note) + ")");
		return path;
	}

	/// <summary>Prints the result of a conversion: the errors, or the warnings and what was written.</summary>
	public static bool Report(string what, ConvertResult r)
	{
		foreach (Warning w in r.Warnings)
			Console.WriteLine("  warning [" + w.Kind + "] " + (w.Src != null ? w.Src + ": " : "") + w.Text);
		if (r.Errors.Count > 0)
		{
			Errors(what, r.Errors);
			return false;
		}
		Console.WriteLine("  " + what + ": " + r.Pages + " page(s), " + r.ActualConformance + (r.Evaluation ? ", evaluation watermark" : ""));
		return true;
	}

	public static void Errors(string what, IReadOnlyList<TemplateError> errors)
	{
		foreach (TemplateError e in errors)
			Console.WriteLine("  " + what + " error [" + e.Kind + "] " + (e.Src != null ? e.Src + " " : "") +
				(e.Line > 0 ? "(line " + e.Line + ", col " + e.Column + ") " : "") + e.Text);
	}

	/// <summary>A check of what the sample expects; a failed one makes the exit code 1.</summary>
	public static void Expect(bool ok, string what)
	{
		if (!ok)
		{
			failures++;
			Console.WriteLine("  UNEXPECTED: " + what);
		}
	}

	/// <summary>
	/// A check of something the evaluation output leaves out (embedded files and e-invoice XML, signatures, PDF/A / PDF/UA
	/// conformance): without a valid license key it is only reported, with one it counts like <see cref="Expect"/>.
	/// </summary>
	public static void ExpectLicensed(bool ok, string what)
	{
		if (!ok && evaluation)
			Console.WriteLine("  evaluation: " + what + " - not in the evaluation output, needs a license key");
		else
			Expect(ok, what);
	}

	public static int ExitCode
	{
		get
		{
			Console.WriteLine();
			Console.WriteLine(failures == 0 ? "done" : failures + " unexpected result(s)");
			return failures == 0 ? 0 : 1;
		}
	}

	public static void Title(string text)
	{
		Console.WriteLine();
		Console.WriteLine("== " + text);
	}
}
