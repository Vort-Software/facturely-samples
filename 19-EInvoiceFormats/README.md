# 19-EInvoiceFormats — FatturaPA, CFDI, NF-e and KSeF to a readable PDF

This sample turns four national e-invoice XML formats into a human-readable PDF, with one and the same call for each:

- **FatturaPA** — Italy's *fattura elettronica* (`<FatturaElettronica>`, namespace `.../fatture/v1.2`), the format that
  goes through the *Sistema di Interscambio* (SdI).
- **CFDI 4.0** — Mexico's *Comprobante Fiscal Digital por Internet* (`<Comprobante>`, namespace `sat.gob.mx/cfd/4`),
  stamped (*timbrado*) by the SAT.
- **NF-e / NFC-e** — Brazil's *Nota Fiscal Eletrônica* (`<nfeProc>` / `<NFe>`, namespace `portalfiscal...nfe`), model 55
  (NF-e) and model 65 (NFC-e, consumer receipt), SEFAZ layout 4.00.
- **KSeF FA(3)** — Poland's *faktura ustrukturyzowana* (`<Faktura>`, namespace `crd.gov.pl/wzor/.../13775`), the FA(3)
  schema of the *Krajowy System e-Faktur* (KSeF).

`Facturely.XmlServer` ships a built-in template for each of these, right next to the European `ubl` / `cii` / `cio` ones.
The built-in FatturaPA / CFDI / NF-e / KSeF FA(3) templates were added in **Facturely.XmlServer 1.4.0**.

## The one call, for every format

Detecting the syntax, picking the matching built-in template, and converting is the same code for all three — and the same
as for a European UBL / CII invoice (the `01-Convert` and `13-ZugferdCsharp` samples). Only the **locale** differs per
country, so labels, numbers and dates come out right:

```csharp
byte[] xml = File.ReadAllBytes("fattura.xml");

InvoiceSyntax syntax     = FacturelyService.DetectSyntax(xml);        // FatturaPa / Cfdi / Nfe / KsefFa3 (by root element + namespace)
CompiledTemplate template = service.GetBuiltInTemplate(syntax);       // the built-in template for that syntax
ConvertResult r           = await service.ConvertAsync(template, xml, // -> the PDF
    format: "pdf", locale: new LocaleSettings("it", "it-IT"));
```

`DetectSyntax` keys on the root element and its namespace URI (not the literal prefix): `<FatturaElettronica>` in the
FatturaPA v1.2 namespace → `FatturaPa`, `<Comprobante>` in `cfd/4` → `Cfdi`, `<nfeProc>` or `<NFe>` in the NF-e
namespace → `Nfe`, `<Faktura>` in the KSeF FA(3) namespace → `KsefFa3`.

## Run it

```
dotnet run
```

Without a licence key the PDF is the **evaluation output** (the first 3 pages as images, with a trial mark); the layout is
the same. Pass `--license KEY` for clean output:

```
dotnet run -- --license KEY --fonts DIR --out DIR
```

Output goes to `out/`:

| PDF | Input | What it shows |
|---|---|---|
| `invoice-it.pdf` | `fattura.xml` | The FatturaPA **visualizzazione** — the printable view of the *fattura ordinaria* |
| `invoice-mx.pdf` | `cfdi.xml` | The CFDI **representación impresa**, with the SAT **QR code** and the **Timbre Fiscal Digital** (UUID, *sello*, date) |
| `invoice-br.pdf` | `nfe.xml` | The **DANFE** of an NF-e (model 55), with the **Code-128 barcode** of the 44-digit *chave de acesso* |
| `invoice-br-nfce.pdf` | `nfce.xml` | The **DANFE NFC-e** of an NFC-e (model 65), with the consumer **QR code** |
| `invoice-pl.pdf` | `ksef.xml` | The printable **faktura** of a KSeF FA(3) document, with the **KSeF verification QR code** |

## What gets laid out vs. embedded

These national formats are **template inputs only**: the XML is laid out into the readable PDF, not embedded inside it.
That is the difference from European UBL / CII, which `Facturely.XmlServer` can both lay out **and** embed inside a
PDF/A-3 (a Factur-X / ZUGFeRD-style hybrid, shown in `04-Attachments` and `13-ZugferdCsharp`).

## The locale per country

`LocaleSettings(language, culture)` drives `Facturely.Localization` — the labels, number and date formatting of the
built-in template:

| Format | `language` | `culture` |
|---|---|---|
| FatturaPA | `it` | `it-IT` |
| CFDI | `es` | `es-MX` |
| NF-e / NFC-e | `pt` | `pt-BR` |
| KSeF FA(3) | `pl` | `pl-PL` |

## Files

| File | What it is |
|---|---|
| `Program.cs` | The detect → built-in template → convert loop, one row per PDF |
| `EInvoiceFormats.csproj` | Builds the sample |
| `../Data/einvoice/fattura.xml` | A FatturaPA v1.2 *fattura ordinaria* (single line, one VAT rate, bank transfer) |
| `../Data/einvoice/cfdi.xml` | A CFDI 4.0 *Comprobante* of Ingreso (one concept, IVA 16%, PUE) with a Timbre Fiscal Digital |
| `../Data/einvoice/nfe.xml` | An NF-e (model 55) *nfeProc* with ICMS |
| `../Data/einvoice/nfce.xml` | An NFC-e (model 65) with the consumer QR code |
| `../Data/einvoice/ksef.xml` | A KSeF FA(3) *Faktura* (Polish structured invoice) |

## Licence

The sample code and data are MIT (repository `LICENSE`). `Facturely.XmlServer` is commercial software under its own
licence; it runs without a key in evaluation mode.
