// Minimal ASP.NET Core service around Facturely.XmlServer.
//
//   dotnet run                      -> http://localhost:5300
//   curl -X POST "http://localhost:5300/convert?format=pdfa-3b&lang=de&culture=de-DE" -H "Content-Type: application/xml" --data-binary @..\Data\invoice-ubl.xml -o invoice.pdf
//   curl -X POST "http://localhost:5300/render?format=pdfa-3b" -H "Content-Type: application/xml" --data-binary @..\Data\chart.svg -o chart.pdf
//   curl "http://localhost:5300/formats" -X POST -H "Content-Type: application/xml" --data-binary @..\Data\invoice-cii.xml
//
// Configuration (appsettings.json, user secrets, environment XmlServer__LicenseKey ...): "XmlServer:LicenseKey" (or the FACTURELY_LICENSE
// environment variable), "XmlServer:FontsPath" (or FACTURELY_FONTS), "XmlServer:DefaultTrust" (User - default - or BuiltIn).
using Facturely.XmlServer;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
if (string.IsNullOrEmpty(builder.Configuration["urls"]) && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
	builder.WebHost.UseUrls("http://localhost:5300");
builder.Services.AddProblemDetails();

// ONE service for the whole application: thread-safe, it keeps the compiled templates.
builder.Services.AddSingleton(sp =>
{
	IConfiguration cfg = sp.GetRequiredService<IConfiguration>();
	return new FacturelyService(new FacturelyOptions
	{
		LicenseKey = NonEmpty(cfg["XmlServer:LicenseKey"]) ?? Environment.GetEnvironmentVariable("FACTURELY_LICENSE"),
		FontsPath = NonEmpty(cfg["XmlServer:FontsPath"]) ?? Environment.GetEnvironmentVariable("FACTURELY_FONTS")
			?? (OperatingSystem.IsWindows() ? Environment.GetFolderPath(Environment.SpecialFolder.Fonts) : "/usr/share/fonts"),
		Timeout = TimeSpan.FromSeconds(30),
		MaxInputBytes = 10L * 1024 * 1024,
		// User (default): templates and documents of this service are sandboxed unless a call says otherwise. BuiltIn only for a
		// service that never sees content from end users.
		DefaultTrust = Enum.TryParse(cfg["XmlServer:DefaultTrust"], true, out TemplateTrust trust) ? trust : TemplateTrust.User,
	});
});

var app = builder.Build();
app.UseExceptionHandler();

app.MapGet("/", (FacturelyService s) => Results.Text(
	"Facturely.XmlServer sample service - POST an invoice XML to /convert?format=pdf&lang=en (formats: POST /formats). License: " + s.LicenseMessage));

// XML in, PDF out. The built-in template is chosen by the document (UBL / CII / CIO).
app.MapPost("/convert", async (HttpRequest request, FacturelyService service, string format, string lang, string culture, bool? test, CancellationToken ct) =>
{
	byte[] xml = await ReadBody(request, ct);
	InvoiceSyntax syntax = FacturelyService.DetectSyntax(xml);
	if (syntax == InvoiceSyntax.Unknown)
		return Results.Problem(title: "Not an e-invoice", detail: "The body is not a UBL, CII or CIO document.", statusCode: StatusCodes.Status415UnsupportedMediaType);

	var options = new ConvertOptions { Format = format ?? "pdf", Locale = new LocaleSettings(lang ?? "en", culture) };
	CompiledTemplate template = service.GetBuiltInTemplate(syntax);
	ConvertResult r = test == true
		? await service.TestRunAsync(template, xml, options, ct)
		: await service.ConvertAsync(template, xml, options, ct);

	// Errors are results, not exceptions: an unavailable format, a template error, a limit, a time-out.
	if (!r.Success)
		return Results.Problem(
			title: "Conversion failed",
			detail: string.Join("; ", r.Errors.Select(e => e.Text)),
			statusCode: r.Errors.Any(e => e.Kind == "timeout") ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status422UnprocessableEntity,
			extensions: new Dictionary<string, object> { ["errors"] = r.Errors, ["warnings"] = r.Warnings });

	if (r.Evaluation)
		request.HttpContext.Response.Headers["X-Facturely-Evaluation"] = "true";
	return Results.File(r.Pdf, "application/pdf", (format ?? "pdf").Replace('+', '_') + ".pdf");
});

// A ready XSL-FO or SVG document in, PDF out (no template). Content from your users: the sandbox (DefaultTrust User) - no files, no network,
// data: URIs work.
app.MapPost("/render", async (HttpRequest request, FacturelyService service, string format, CancellationToken ct) =>
{
	ConvertResult r = await service.ConvertDocumentAsync(await ReadBody(request, ct), InputKind.Auto, new ConvertOptions { Format = format ?? "pdf" }, ct);
	if (!r.Success)
		return Results.Problem(title: "Rendering failed", detail: string.Join("; ", r.Errors.Select(e => e.Text)), statusCode: StatusCodes.Status422UnprocessableEntity,
			extensions: new Dictionary<string, object> { ["errors"] = r.Errors, ["warnings"] = r.Warnings });
	return Results.File(r.Pdf, "application/pdf", "document.pdf");
});

// The output formats for a document, with the reason when one does not apply.
app.MapPost("/formats", async (HttpRequest request, FacturelyService service, CancellationToken ct) =>
	Results.Json(service.GetOutputFormats(await ReadBody(request, ct))));

app.Run();

static async Task<byte[]> ReadBody(HttpRequest request, CancellationToken ct)
{
	using var ms = new MemoryStream();
	await request.Body.CopyToAsync(ms, ct);
	return ms.ToArray();
}

static string NonEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s;
