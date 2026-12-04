// Payment QR codes: the built-in templates print an EPC QR code (GiroCode, EUR + SEPA credit transfer) or a Swiss QR-bill (CHF / EUR
// + Swiss IBAN) when the invoice qualifies. ConvertResult.PaymentQr tells which one was printed and its exact content - e.g. to
// store it, to show it on a web page or to check it.
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
using Facturely.Localization;
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args);

foreach (var (file, culture, mode, expected) in new[]
{
	("invoice-ubl-epc.xml", "de-DE", PaymentQrMode.Auto, PaymentQr.Epc),
	("invoice-ubl-swiss.xml", "de-CH", PaymentQrMode.Auto, PaymentQr.Swiss),
	("invoice-cii.xml", "de-DE", PaymentQrMode.Auto, PaymentQr.Epc),
	("invoice-ubl.xml", "en-GB", PaymentQrMode.Auto, null),          // paid by card: no payment code
	("invoice-ubl-epc.xml", "de-DE", PaymentQrMode.None, null),      // switched off
})
{
	Sample.Title(file + ", PaymentQrMode." + mode);
	byte[] xml = Sample.Data(file);
	CompiledTemplate template = service.GetBuiltInTemplate(FacturelyService.DetectSyntax(xml));
	// PaymentQrMode: Auto (by the invoice data), Epc, SwissQrBill, None - a setting of the invoice localization
	var locale = new LocaleSettings(culture.Substring(0, 2), culture, new LocaleOptions(PaymentQr: mode));
	ConvertResult r = await service.ConvertAsync(template, xml, "pdf", locale);
	if (Sample.Report("pdf", r))
		Sample.Write("paymentqr-" + Path.GetFileNameWithoutExtension(file) + "-" + mode.ToString().ToLowerInvariant() + ".pdf", r.Pdf);
	if (r.PaymentQr == null)
		Console.WriteLine("  payment QR: none");
	else
		Console.WriteLine("  payment QR: " + r.PaymentQr.Kind + "\n    " + r.PaymentQr.Payload.Replace("\n", "\n    "));
	Sample.Expect(r.Success && r.PaymentQr?.Kind == expected, "payment QR " + (expected ?? "none"));
}

return Sample.ExitCode;
