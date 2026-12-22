# Facturely.XmlServer samples

[![NuGet](https://img.shields.io/nuget/v/Facturely.XmlServer)](https://www.nuget.org/packages/Facturely.XmlServer)

Runnable examples for [Facturely.XmlServer](https://facturely.io), the .NET 8 / .NET 10 library that turns e-invoices (UBL, CII,
CIO), XML + XSLT, XSL-FO and SVG into PDF, PDF/A, PDF/UA and Factur-X on Windows, Linux and macOS.

Small, runnable programs that show the Facturely.XmlServer API: e-invoices (UBL, CII, CIO) and ready XSL-FO / SVG documents to PDF,
PDF/A and PDF/UA, Factur-X / Order-X, templates and their sandbox, attachments, payment QR codes, signatures, test runs, multi-document
PDFs, page-by-page output, PNG previews, a minimal ASP.NET Core service, and the XSL-FO engine settings.

## Requirements

- .NET SDK 10 (or 8; see *Target framework* below). Visual Studio 2022 17.14+ / 2026, Rider or VS Code, or just the `dotnet` CLI.
- Internet access for the first restore: `Facturely.XmlServer` and its few Microsoft dependencies come from nuget.org
  (`dotnet add package Facturely.XmlServer` in your own project; [nuget.org/packages/Facturely.XmlServer](https://www.nuget.org/packages/Facturely.XmlServer)).
  To try a package you received as a file (a release candidate, for example), put the `.nupkg` into `packages/` and build with
  `-p:FacturelyXmlServerVersion=<its version>`. Behind a proxy, add your nuget.org mirror to
  `nuget.config`.
- Fonts: see *Fonts* below.

## Build and run

```
dotnet build FacturelyXmlServer.Samples.sln
cd 02-Templates
dotnet run
```

Every console sample writes its output to `out/` under the current folder and prints what it did; the exit code is 0 when everything
went as the sample expects. Without a license key some checks print `evaluation: ... needs a license key` instead: the evaluation
output leaves out embedded files, e-invoice XML, signatures and PDF/A / PDF/UA conformance (see *License key*). Common options (all optional): `--license KEY`, `--fonts DIR`, `--out DIR`. In Visual Studio open
`FacturelyXmlServer.Samples.sln`, set a project as the startup project and press F5; `01-Convert` has launch profiles (the drop-down
next to the Start button).

| Project | What it shows |
|---|---|
| `01-Convert` | A command-line converter: built-in template chosen by the XML, your own template, a client's template, output format (`pdf`, `pdfa-3b`, `pdfa-3b+xml`, `facturx`, `pdfa-3a+ua`, `facturx+ua`, `orderx` ...), language and culture, test run, attachments, `convert formats invoice.xml` |
| `02-Templates` | Built-in, own (`TemplateTrust.BuiltIn`) and client (`TemplateTrust.User`) templates; what the sandbox refuses (`document()`, `xsl:include`, scripts, endless recursion) and how the errors come back; caching compiled templates by `CompiledTemplate.Hash` |
| `03-TestRun` | Test runs: work without a license, "TEST" on every page, AES-256 encrypted, no printing / copying |
| `04-Attachments` | Your own files, the invoice XML inside the PDF (`pdfa-3b+xml`, `facturx`, `EmbedSourceXml`), the attachments an invoice declares (`IncludeInvoiceAttachments`; base64, or a relative path read from `ResourcesPath`), `AddAttachment` |
| `05-PaymentQr` | EPC QR (GiroCode) and Swiss QR-bill: which one was printed and its exact content (`ConvertResult.PaymentQr`) |
| `06-Signing` | PAdES signatures: deferred signing (`PrepareSignatureAsync` / `CompleteSignatureAsync` - the customer's key never reaches the server) and an `IPdfSigner` over a key vault / HSM; test certificates are made in memory |
| `07-Documents` | Several invoices in one PDF (`CreateDocument`), page by page into a stream (`ConvertToStreamAsync`, `CreateFastDocument`) |
| `08-RenderPng` | A PDF page as a PNG (`RenderPageAsync`) |
| `09-WebApi` | ASP.NET Core: `FacturelyService` as a DI singleton, `POST /convert` (invoice XML -> PDF), `POST /render` (XSL-FO / SVG -> PDF), errors as ProblemDetails |
| `10-FoSvg` | Ready XSL-FO and SVG -> PDF without a template: PDF/A, test run, FO + SVG + invoice in one PDF, page by page, Factur-X from your own FO layout (`InvoiceXml`) |
| `11-Resources` | Trust and resources: an FO with an image next to it, FO bytes + `ResourcesPath`, an FO reaching out of its folder (User vs BuiltIn), a client's template with its logo, an SVG logo as a `data:` URI parameter, `DefaultTrust` |
| `12-EngineSettings` | XSL-FO engine settings (`EngineSettings`): the list with defaults and values (`GetEngineSettings`); each setting applied to a small FO file in `Data/fo/settings`, the default and the changed PDF side by side; service-wide settings and a call overriding them; what is refused and how |
| `13-ZugferdCsharp` | The XML comes from ZUGFeRD-csharp (deprecated on nuget.org since December 2026), the PDF from Facturely: a CII invoice to ZUGFeRD / Factur-X, an XRechnung (UBL) to PDF/A-3b with the XML inside. Your `InvoiceDescriptor` code stays as it is |
| `14-XslFoRecipes` | XSL-FO recipes for multi-page reports (`Data/fo/recipes`): running headers with `fo:marker` / `fo:retrieve-marker`, "continued" captions and running subtotals with `fo:retrieve-table-marker`, repeated table headers, Page x of y, first / last / blank page masters (also `page-position="last"` on the page added by `force-page-count`), keeps; `fop.xconf` renders the same files with Apache FOP for comparison. Checked on Facturely.XmlServer 1.0.5 (pinned in the project file): "Page x of y" counts the added blank page, a bare `fo:retrieve-marker` before `fo:leader` stays on one line |
| `15-ReproduciblePdf` | Same input, same bytes: two runs with the current time differ, two runs with `FixedCreationTime` (or `SOURCE_DATE_EPOCH`) are byte-identical; a golden-file check (`--update-golden`) that catches a changed input; `pdfsame.py` compares two PDFs with the `/ID` masked |
| `16-AccessiblePdf` | Accessible PDF (PDF/UA): a UBL invoice with the built-in template as `pdfua-1` and `pdfa-3a+ua`, an XSL-FO document written for PDF/UA (`Data/fo/accessible`: `xml:lang`, title, `fx:pdftag` headings, `fx:alttext` on the logo and the payment QR code, table header, list, link, header / footer as artifacts) as `pdfua-1`, `pdfua-2` and `pdfa-3a+ua`; an optional veraPDF check (`--verapdf PATH` or `VERAPDF`). Needs a license key for tagged output: the evaluation output is page images without a PDF/UA claim |

The web sample: `cd 09-WebApi`, `dotnet run`, then for example

```
curl -X POST "http://localhost:5300/convert?format=pdfa-3b&lang=de&culture=de-DE" -H "Content-Type: application/xml" --data-binary @../Data/invoice-ubl.xml -o invoice.pdf
curl -X POST "http://localhost:5300/render" -H "Content-Type: application/xml" --data-binary @../Data/chart.svg -o chart.pdf
```

## License key

Pass your Facturely license key with `--license KEY` or the environment variable `FACTURELY_LICENSE` (in the web sample:
`XmlServer:LicenseKey` in `appsettings.json`, user secrets or the environment). **Without a key - or with an invalid one, or an
evaluation key - everything works in evaluation mode: a converted PDF is the evaluation output (each page an image with a trial
mark, at most the first 3 pages plus a placeholder page, no embedded files, PDF/A / PDF/UA claim or signature); previews and PNG pages
stay sharp and carry an evaluation watermark.** Test runs never need a key (`12-EngineSettings` makes test runs when no key is given, so the layout differences stay visible).

A paid key carries the end date of its term. The license check is offline and uses the UTC system date:

| `LicenseStatus` | When | Behaviour |
|---|---|---|
| `Valid` | more than 30 days before the end of the term (or a perpetual key) | full function |
| `ExpiringSoon` | 30 days before the end of the term, up to the end day itself | full function; renewal warning |
| `Grace` | 1 to 60 days after the end of the term (grace period) | full function, no watermark, production use allowed; the warning names the last day of production use (`LicenseGraceEnds`) |
| `Expired` | more than 60 days after the end of the term | evaluation mode (trial output) |
| `Evaluation` | no key, an invalid key, another product's key, an evaluation key | evaluation mode (trial output); no grace period |

`FacturelyService.Evaluation`, `LicenseStatus`, `LicenseExpires`, `LicenseDaysLeft` (negative after the end of the term),
`LicenseGraceEnds`, `Edition` and `LicenseMessage` tell the state. The state is checked for every document, so a long-running service
moves from one state to the next without a restart. Set `FacturelyOptions.LicenseWarning` (an `Action<string>`) to get the renewal and
grace-period warnings in your log: it is called once when the service is created and then at most once per UTC day, never for a
`Valid` key. `LicenseMessage` always carries the same text, so logging it at start-up is enough for short-lived processes. A renewal
within the grace period continues the previous term without a gap: install the new key and restart the service (or create a new
`FacturelyService`).

## XSL-FO engine settings

The layout rules of the XSL-FO engine can be changed with `"section/name" = value` pairs: for the whole service in
`FacturelyOptions.EngineSettings`, or for one call in `ConvertOptions` / `DocumentOptions` / `PreviewOptions.EngineSettings` (the call
wins over the service). `FacturelyService.GetEngineSettings()` lists them with their default and values; `12-EngineSettings` shows
each one on a small FO file.

```csharp
ConvertResult r = await service.ConvertFileAsync("letter.fo", new ConvertOptions
{
    EngineSettings = new Dictionary<string, string>
    {
        ["fo-input/keep-together-overflow"] = "overflow",
        ["fonts/font-family"] = "Georgia",
    },
});
```

| Setting | Default | Values |
|---|---|---|
| `fo-input/keep-together-overflow` | `break` | `break`: a kept-together block taller than the column is broken anyway; `overflow`: it stays whole and runs past the bottom (XSL 1.1) |
| `fo-input/fixed-container-reference` | `page-margins` | `page-margins`: `absolute-position="fixed"` is placed from the page inside its margins; `page`: from the sheet edges (XSL 1.1, Apache FOP) |
| `fo-input/fit-text` | `false` | `true`: text that overflows its box is squeezed to fit |
| `fo-input/extended-dimensions` | `false` | `true`: `width` / `height` on `fo:block` |
| `fo-input/line-height` | `1` | the factor of `line-height="normal"`, 0.8 to 1.5 |
| `fo-input/line-gap` | `none` | `none`, `altitude`, `depth`, `both`: where the font's line gap goes |
| `fo-input/line-space` | `none` | `none`, `before`, `after`: where the half-leadings go |
| `fo-input/border-thin`, `border-medium`, `border-thick` | `1pt`, `3pt`, `5pt` | widths of `thin` / `medium` / `thick`, 0 to 100 pt |
| `fo-input/cant-break-before`, `cant-break-after` | empty | characters a line may not break before / after |
| `fo-input/adjust-std-type1` | `false` | `true`: vertical metrics of the standard PDF fonts from the system fonts |
| `fo-input/align-rl-containers` | `false` | `true`: containers with an r-l block direction aligned to the right |
| `fonts/font-family`, `fonts/font-size` | `Arial`, `10` | the font and size (pt) of text that names none |
| `fonts/ideograph-config-path` | empty | a file inside the call's `ResourcesPath` or the `FontsPath` folder (any existing file in `FacturelyOptions`) |
| `pdf-output/use-bookmarks` | `true` | `false`: `fo:bookmark-tree` is not written as the PDF outline |
| `pdf-output/optimize-pdf-size` | `false` | `true`: a smaller PDF (DeviceRGB instead of sRGB, JPEG instead of bitmaps) |
| `general-input/px-per-inch` | `96` | the size of `px` |
| `general-output/dpi`, `general-output/anti-aliasing` | `300`, `false` | resolution and smoothing of raster output |

Values are checked: a setting with a list of values takes only those (any case), a number or a length must be in range. The rest is
controlled by the service itself, and naming it is an error of kind `settings` that says what to use instead: other `pdf-output/*`
settings (conformance, PDF/UA, font embedding: use `ConvertOptions.Format`), `security/*` (test runs are encrypted, deliverables
are not), `signature/*` (`ConvertOptions.Signature`, `SignAsync`), `general-input/resolve-external-entities` (never on),
`general-output/creation-time` (`FacturelyOptions.FixedCreationTime`), `fonts/user-fonts-path` (`FacturelyOptions.FontsPath`). In a
call such errors come back in `ConvertResult.Errors`; in `FacturelyOptions` the `FacturelyService` constructor throws
`ArgumentException`.

## Fonts

`FacturelyOptions.FontsPath` is the folder of the fonts the layout may use (subfolders included); when set, only that folder is used.
**Without it the fonts installed on the system are used**: Windows (machine and per-user fonts), macOS (`/System/Library/Fonts`,
`/Library/Fonts`, `~/Library/Fonts`) or Linux (`/usr/share/fonts`, `/usr/local/share/fonts`, `~/.local/share/fonts`, `~/.fonts`).
Fonts are always embedded as subsets, as PDF/A requires. In the sandbox (`TemplateTrust.User`) content can read only those font
files, no other system files. Set `FontsPath` in a server to make the output independent of what happens to be installed. The samples use `--fonts DIR`, else `FACTURELY_FONTS`, else the Windows fonts folder (on Linux / macOS `/usr/share/fonts` or
`/Library/Fonts` when present). On Linux give a folder with the fonts your templates name (for example Liberation, DejaVu or Noto, or
the fonts you are licensed to use). The built-in templates use Arial: give a folder that contains it, or copy a built-in template
(`GetBuiltInTemplateText`) and change the font family.

## Trust and resources

Every template and every XSL-FO / SVG document runs with a trust level:

| Mode | Use for | Files | Network | `data:` URIs |
|---|---|---|---|---|
| `TemplateTrust.BuiltIn` | the built-in templates, your own reviewed templates and documents | any path | as the engine | yes |
| `TemplateTrust.User` + `ResourcesPath` | content from your users, with their own images / logos | only inside that folder (no `..`, no links out, no other absolute or UNC paths) | no | yes |
| `TemplateTrust.User`, no folder | content from your users | none | no | yes |
| `18-DocBook` | DocBook -> PDF with no Java toolchain: run the classic DocBook XSL 1.79.2 stylesheets (MIT) with .NET `XslCompiledTransform` in full trust (`xsl:import`, `document()`, and `exsl:node-set` - which .NET implements natively, so no extension object), then render the XSL-FO with Facturely.XmlServer. A DocBook 5 article to PDF and PDF/A-3b; the keep-together nuance of formal tables and `fo-input/keep-together-overflow` (break vs overflow). The stylesheets are downloaded at build time (see `18-DocBook/README.md`) |

User templates additionally get no `document()`, no `xsl:include` / `xsl:import`, no scripts or extension objects (except the invoice
formatter), and time / recursion limits. DTDs and external entities of any input XML are never read. What the sandbox refuses comes
back as a warning of kind `resource` (images) or as errors (template features) - never as an exception, and the service keeps running.

**Advice: use `User` for everything that comes from end users** - uploaded templates, FO or SVG built by them, and their images. The
service-wide default is `FacturelyOptions.DefaultTrust` (`User` unless you change it; `"XmlServer:DefaultTrust"` in the web sample);
an explicit trust in a call wins, the built-in templates are always `BuiltIn`, and content can never raise its own trust.
`ConvertFileAsync` takes the folder of the file as the resources folder.

**Warning and error texts can be shown to your end users as they are.** `Warning.Text` and `TemplateError.Text` never contain a
server path or a `file:///` URI of the server, nor internal names of the engine: a file inside the resources folder is named
relative to it (`file not found: images/logo.png`), a reference outside it as the document writes it
(`not read: ../logo.png - it is outside the resources folder`) or by its file name, an `http(s)` address as it is; an image
that cannot be decoded is reported as `the image could not be read (unsupported or damaged file): images/x.png`. In a preview,
image and resource warnings carry the source mark (`src`) of the element that names the file - `fo:external-graphic` or the
element with `background-image` - like the other warnings. The original engine message (full paths, exception type) is in
`Warning.Detail` / `TemplateError.Detail`, for your own log only: it is not written to JSON and must not be shown to end users.

## Target framework

The samples target .NET 10 (LTS). For .NET 8 change `SampleTargetFramework` in `Directory.Build.props` to `net8.0`, or build with
`dotnet build -p:SampleTargetFramework=net8.0` (the .NET 8 runtime is out of support; the samples roll forward to a newer runtime
when 8.0 is not installed). The package ships both (`lib/net8.0`, `lib/net10.0`).

## Sample data

Everything in `Data/` and `Templates/` is synthetic and made for these samples: invented companies, addresses and amounts; the IBANs
and the Swiss QR reference are the published documentation examples (DE89 3704 0044 0532 0130 00, CH44 3199 9123 0008 8901 2).

## Throughput: use the server garbage collector

A conversion allocates a lot of short-lived memory (layout objects, text runs, PDF buffers). With the .NET default for console and
desktop hosts - the *workstation* garbage collector - collections run on one thread and pause every conversion of the process. The
*server* garbage collector with DATAS (dynamic adaptation: it starts with one heap and adds heaps only under load) removes most of that
and also makes a single conversion faster. Measured with the library on 30 business documents (16 cores, machine 70-100 % busy):

| .NET 10 | workstation | server + DATAS | server, no DATAS |
|---|---:|---:|---:|
| 4 conversions at a time | 11.3 s, GC pause 5.6 s, 0.6 GB | 4.4 s, 0.6 s, 1.0 GB | 3.4 s, 0.1 s, 3.5 GB |
| one at a time | 11.2 s, GC pause 3.0 s, 0.6 GB | 8.3 s, 0.5 s, 1.0 GB | 7.5 s, 0.2 s, 2.9 GB |

(.NET 8, 4 at a time: 10.5 s -> 4.7 s with DATAS, 3.5 s / 3.8 GB without.)

- The samples here do it in `Directory.Build.props`: `<ServerGarbageCollection>true</ServerGarbageCollection>` and
  `<GarbageCollectionAdaptationMode>1</GarbageCollectionAdaptationMode>` - copy both lines into your console app, worker or Windows
  service project, or set `"System.GC.Server": true` and `"System.GC.DynamicAdaptationMode": 1` in `runtimeconfig.json`.
- ASP.NET Core projects (`Microsoft.NET.Sdk.Web`, like `09-WebApi`) already use the server collector; .NET 9+ adds DATAS to it by
  default, on .NET 8 add the second line.
- Hosts that load .NET into another process (Python with pythonnet): set the environment variables `DOTNET_gcServer=1` and
  `DOTNET_GCDynamicAdaptationMode=1` before the runtime starts (for pythonnet: before `clr_loader.get_coreclr(...)` /
  `pythonnet.load("coreclr")`), or pass a `runtimeconfig.json` with both settings to `get_coreclr`.

The library itself sets no garbage collector options - the host decides. Without DATAS the server collector takes much more memory
(a heap per core); cap it with `GCHeapHardLimit` or `GCHeapCount` if you turn DATAS off. Output is the same with either collector.

## Limits worth knowing

- One `FacturelyService` per process: it is thread-safe and keeps the compiled templates and fonts; create it once (a singleton).
- `FacturelyOptions.Timeout` (default 30 s) and `MaxInputBytes` (default 20 MB) bound every call; `MaxAttachments` /
  `MaxAttachmentBytes` bound attachments (also the files an invoice names by a relative path and that are read from `ResourcesPath`).
- Test runs are encrypted and therefore never PDF/A and never signed; the page-by-page mode cannot sign either.
- Signature levels B-T, B-LT and B-LTA need a time-stamp authority (`SignatureOptions.TimestampUrl`) and network access to it and to
  the certificate's OCSP / CRL addresses.
- Linux: the library is managed code; give a fonts folder. Complex-script line breaking (Thai, Khmer ...) uses Windows services when
  available and a built-in fallback elsewhere.

## Further reading

Articles by the Facturely team on the formats and PDF features these samples use:

- [Turn XRechnung, ZUGFeRD and Peppol invoices into readable PDFs in .NET](https://dev.to/facturely_team/turn-xrechnung-zugferd-and-peppol-invoices-into-readable-pdfs-in-net-7l1):
  a walk-through of the same API these samples use: UBL / CII to PDF, PDF/A-3 and Factur-X / ZUGFeRD in a few lines of C#.
- [XRechnung, ZUGFeRD, Factur-X, Peppol: what is the difference, and which PDF do you need?](https://blog.facturely.io/xrechnung-zugferd-factur-x-peppol-what-is-the-difference-and-which-pdf-do-you-need):
  the standards behind the invoice samples, and which output format (`pdfa-3b+xml`, `facturx`, ...) fits which invoice.
- [Accessible invoices: what PDF/UA actually requires, and how to check it](https://blog.facturely.io/accessible-invoices-what-pdf-ua-actually-requires-and-how-to-check-it):
  tags, reading order, alternate text and language; what veraPDF can prove and what still needs a person (`pdfua-1`,
  `pdfa-3a+ua`, `facturx+ua`).
- [One layout pass: making large e-invoices render faster without changing a byte](https://medium.com/@facturely/one-layout-pass-making-large-e-invoices-render-faster-without-changing-a-byte-1a614143cbf7):
  why "Page x of y" made the engine lay out every invoice twice, and how a 10,000-line invoice went from 32 s to under 14 s.
- [Moving from Apache FOP to .NET: what changes in the PDF](https://dev.to/facturely_team/moving-from-apache-fop-to-net-what-changes-in-the-pdf-591k):
  what to expect when FOP templates move to a .NET engine; see also the `fo` samples and the XSL-FO engine settings above.

More on the [Facturely blog](https://blog.facturely.io).

## License

The sample code and data in this repository are under the MIT license (`LICENSE`). Facturely.XmlServer itself is commercial software
under its own license agreement (`EULA.md` in the package); it runs without a key in evaluation mode.
