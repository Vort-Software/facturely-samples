// National e-invoice XML -> a readable PDF, for Italy, Mexico, Brazil and Poland.
//
// Facturely.XmlServer ships a built-in template for each national format, next to the ubl / cii / cio ones. The call is the
// same for all of them, and the same as for a European invoice (the Convert and ZugferdCsharp samples): detect the syntax of
// the XML, take the matching built-in template, convert. Only the locale (language and culture) differs per country, so the
// labels, number and date formats come out right.
//
//   FatturaPA (Italy)      root <FatturaElettronica>, namespace .../fatture/v1.2  -> the "visualizzazione" of the invoice
//   CFDI 4.0 (Mexico)      root <Comprobante>,        namespace sat.gob.mx/cfd/4  -> the representacion impresa, SAT QR + the
//                                                                                    Timbre Fiscal Digital (UUID, sello, fecha)
//   NF-e / NFC-e (Brazil)  root <nfeProc> / <NFe>,    namespace portalfiscal .../nfe -> the DANFE, with the Code-128 barcode of
//                                                                                    the 44-digit chave de acesso; an NFC-e
//                                                                                    (model 65) also gets the consumer QR code
//   KSeF FA(3) (Poland)    root <Faktura>,            namespace crd.gov.pl/wzor/.../13775 -> the printable faktura, with the
//                                                                                    KSeF verification QR code
//
// The national XML is a template input only: it is laid out, not embedded as an e-invoice (unlike UBL / CII, which can go
// inside a PDF/A-3). Without a license key the PDF is the evaluation output (the first 3 pages as images, with a trial mark);
// the layout is the same.
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
//
// Checked on Facturely.XmlServer 1.4.0.
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args);

// One row per output PDF: the XML in Data/einvoice, the locale to format it in, and the file to write.
var invoices = new[]
{
    (xml: "fattura.xml", lang: "it", culture: "it-IT", output: "invoice-it.pdf", about: "FatturaPA (Italy) - fattura ordinaria"),
    (xml: "cfdi.xml",    lang: "es", culture: "es-MX", output: "invoice-mx.pdf", about: "CFDI 4.0 (Mexico) - comprobante de Ingreso"),
    (xml: "nfe.xml",     lang: "pt", culture: "pt-BR", output: "invoice-br.pdf", about: "NF-e model 55 (Brazil) - DANFE"),
    (xml: "nfce.xml",    lang: "pt", culture: "pt-BR", output: "invoice-br-nfce.pdf", about: "NFC-e model 65 (Brazil) - DANFE NFC-e, consumer QR"),
    (xml: "ksef.xml",    lang: "pl", culture: "pl-PL", output: "invoice-pl.pdf", about: "KSeF FA(3) (Poland) - faktura, KSeF verification QR"),
};

foreach (var inv in invoices)
{
    Sample.Title(inv.about);
    byte[] xml = Sample.Data(Path.Combine("einvoice", inv.xml));

    // The three steps, the same for every format: detect -> built-in template -> convert.
    InvoiceSyntax syntax = FacturelyService.DetectSyntax(xml);
    Console.WriteLine("  detected syntax: " + syntax);
    CompiledTemplate template = service.GetBuiltInTemplate(syntax);
    ConvertResult r = await service.ConvertAsync(template, xml, format: "pdf", locale: new LocaleSettings(inv.lang, inv.culture));

    if (Sample.Report(inv.about, r)) Sample.Write(inv.output, r.Pdf);
    Sample.Expect(r.Success, inv.xml + " converted to a PDF");
}

return Sample.ExitCode;
