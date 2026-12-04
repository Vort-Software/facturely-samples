// A PDF page as a PNG image - a thumbnail for a list of invoices, a preview in the browser. Works for any PDF, not only ours.
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args);
ConvertResult r = await service.ConvertAsync(service.GetBuiltInTemplate(InvoiceSyntax.Ubl), Sample.Data("invoice-ubl-swiss.xml"), "pdf");
if (!Sample.Report("pdf", r)) return 1;

int pages = FacturelyService.GetPageCount(r.Pdf);
Console.WriteLine("  the PDF has " + pages + " page(s)");
foreach (double dpi in new[] { 36.0, 96.0, 150.0 })
{
	// page numbers are 1-based; without a license key the image carries an evaluation watermark
	byte[] png = await service.RenderPageAsync(r.Pdf, 1, dpi);
	int width = png[16] << 24 | png[17] << 16 | png[18] << 8 | png[19], height = png[20] << 24 | png[21] << 16 | png[22] << 8 | png[23];
	Sample.Write("page1-" + dpi + "dpi.png", png, width + " x " + height + " px");
	Sample.Expect(png.Length > 100 && width > 0, "PNG at " + dpi + " dpi");
}
// the last page (the Swiss QR-bill payment part)
Sample.Write("page" + pages + "-150dpi.png", await service.RenderPageAsync(r.Pdf, pages, 150));

return Sample.ExitCode;
