# 18-DocBook — DocBook to PDF in .NET, no Apache FOP

This sample renders a [DocBook](https://docbook.org/) document to PDF in a single .NET process, in two stages:

1. **DocBook XML → XSL-FO**, using the classic [DocBook XSL stylesheets](https://github.com/docbook/xslt10-stylesheets)
   (version 1.79.2, MIT licence), run by .NET's `System.Xml.Xsl.XslCompiledTransform`.
2. **XSL-FO → PDF**, using `Facturely.XmlServer` (the same stage as the `10-FoSvg` and `14-XslFoRecipes` samples).

No Java, no `xsltproc`, no Apache FOP.

## Run it

```
dotnet run
```

`dotnet build` downloads the DocBook XSL distribution on the first build (see *Where DocBook XSL comes from* below), so
the first build takes longer. Without a licence key the PDF stages run as **test runs** (the real layout, "TEST" on every
page) so every page can be inspected; pass `--license KEY` for clean output.

```
dotnet run -- --license KEY --fonts DIR --out DIR --docbook-xsl DIR
```

Output goes to `out/`: `article.fo` (the XSL-FO the stylesheets produced), `article-pdf.pdf`, `article-pdfa-3b.pdf`, and
the two `keep-together-tall-*.pdf` files.

## The one thing people expect to be hard: `exsl:node-set`

The DocBook XSL stylesheets are XSLT 1.0 and lean on three things that a **sandboxed** transform cannot do, so this
transform runs in **full trust**:

- `xsl:import` — the `fo/docbook.xsl` entry point pulls in `common/`, `params/`, `lib/` and `highlighting/`;
- the `document()` function — the stylesheets read their localisation (gentext) files at run time;
- the **EXSLT `exsl:node-set()`** extension — used ~300 times to re-read result-tree fragments.

The last one is the reputed showstopper on .NET. It is not: **.NET implements `exsl:node-set` natively.**
`function-available('exsl:node-set')` returns `true` (keyed on the EXSLT namespace `http://exslt.org/common`), and the
function works — so **no extension object is needed**. `saxon:`/`xalan:` node-set are not provided, and the DocBook
stylesheets select the `exsl` path on their own. The only requirement is to compile with
`XsltSettings(enableDocumentFunction: true, enableScript: true)` and a real `XmlResolver`:

```csharp
var resolver = new XmlUrlResolver();
var docbookToFo = new XslCompiledTransform();
using (var r = XmlReader.Create(dbxsl, new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, XmlResolver = resolver }))
    docbookToFo.Load(r, new XsltSettings(enableDocumentFunction: true, enableScript: true), resolver);
// ... then Transform(input, args, writer, resolver) and hand the FO to Facturely.XmlServer.
```

This is why the DocBook transform lives **in the sample**, not inside the server. `Facturely.XmlServer`'s *user*
XSL path is sandboxed (no `document()`, no `xsl:import`, no scripts) by design, so DocBook XSL cannot run there; the
sample owns the transform (full trust) and lets the server do the FO → PDF stage.

## Scope

- Classic **DocBook XSL 1.x** (XSLT 1.0) — what the overwhelming majority of DocBook pipelines use. This sample uses the
  **namespaced** distribution, so **DocBook 5** documents (in the `http://docbook.org/ns/docbook` namespace) work as-is;
  DocBook 4 (no namespace) works too.
- The newer **[DocBook xslTNG](https://xsltng.docbook.org/)** stylesheets are XSLT 3.0 and need Saxon; they are out of
  scope here.

## Where DocBook XSL comes from

The DocBook XSL distribution is ~50 MB and several thousand files — too big to commit. The project file downloads it once,
before the build, into `18-DocBook/docbook-xsl/` (git-ignored). The whole distribution is kept rather than a hand-picked
subset, because the `fo/` entry point imports `common/`, `params/`, `lib/` and `highlighting/` and reads the gentext locale
files through `document()` at run time, so a minimal subset is fragile.

- Delete `18-DocBook/docbook-xsl/` to re-fetch.
- Offline, or behind a proxy: download
  [`docbook-xsl-1.79.2.zip`](https://github.com/docbook/xslt10-stylesheets/releases/tag/release%2F1.79.2) yourself, unzip
  it, and set the `DOCBOOK_XSL` environment variable (or pass `--docbook-xsl DIR`) to the `docbook-xsl-1.79.2` folder.

## A DocBook typesetting nuance: keep-together on formal tables

The DocBook stylesheets mark a **formal table** (a `<table>` with a `<title>`) `keep-together.within-column="always"`.
When such a table is **taller than a page** it cannot be kept together, and the engine setting
`fo-input/keep-together-overflow` decides what a kept-together block does then:

- `"break"` (**default**) — split it so no content is lost;
- `"overflow"` — keep it whole and let it run past the bottom of the column (XSL 1.1 §4.8).

A **multi-row** table has row boundaries to break at, so it is split between rows and keeps every row with **either**
value — the two PDFs come out the same (this matches Antenna House and Apache FOP). The `"overflow"` value changes an
**atomic** kept-together block that has no inner break point; the `12-EngineSettings` sample shows that difference on a
single tall paragraph. `keep-together-tall.xml` in this sample demonstrates the table case (both values, 70 rows kept).

> **Known limitation.** A *short* formal table that would fit whole on the next page is currently **split** at the bottom
> of the current page (its title, header and first row are placed, the rest moves on) rather than being moved **whole**,
> which is what Antenna House and FOP do for `keep-together="always"`. This is being tracked; this sample does not rely on
> the whole-table move.

## Files

| File | What it is |
|---|---|
| `Program.cs` | The two-stage pipeline and the keep-together demo |
| `DocBook.csproj` | Builds the sample and fetches DocBook XSL before the build |
| `../Data/docbook/article.xml` | A small DocBook 5 article (title, sections, lists, a formal table, a code listing, an image) |
| `../Data/docbook/keep-together-tall.xml` | A formal table taller than a page (keep-together, break vs overflow) |
| `../Data/docbook/logo.png` | The image the article references |

## Licence

The sample code and data are MIT (repository `LICENSE`). The DocBook XSL stylesheets are MIT (their own `COPYING`).
`Facturely.XmlServer` is commercial software under its own licence; it runs without a key in evaluation mode.
