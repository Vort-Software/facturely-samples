// ZUGFeRD-csharp writes the invoice XML, Facturely.XmlServer makes the PDF from it.
//
// For projects that build invoices with ZUGFeRD-csharp (s2industries.ZUGFeRD): the InvoiceDescriptor code stays as it is. The XML goes to
// Facturely.XmlServer, which lays out the readable invoice and embeds the XML in the same call. ZUGFeRD.PDF-csharp, in comparison,
// embeds the XML into a PDF that you have already made with another library.
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
using Facturely.XmlServer;
using s2industries.ZUGFeRD;

FacturelyService service = Sample.CreateService(args);
InvoiceDescriptor invoice = CreateInvoice();

// --- 1. ZUGFeRD / Factur-X: CII XML, profile EN 16931 ("Comfort" in ZUGFeRD-csharp).
Sample.Title("CII, profile EN 16931 -> ZUGFeRD / Factur-X (facturx)");
byte[] cii = ToXml(invoice, Profile.Comfort, ZUGFeRDFormats.CII);
Sample.Write("zugferd-csharp-cii.xml", cii);
ConvertResult r = await service.ConvertAsync(service.GetBuiltInTemplate(FacturelyService.DetectSyntax(cii)), cii, new ConvertOptions
{
	Format = "facturx",
	Locale = new LocaleSettings("de", "de-DE"),
});
if (Sample.Report("facturx", r)) Sample.Write("zugferd-csharp-facturx.pdf", r.Pdf, "attached: " + string.Join(", ", r.Attachments));
Sample.Expect(r.Success, "the CII invoice converted");
Sample.ExpectLicensed(r.Attachments.Contains("factur-x.xml"), "factur-x.xml embedded");

// --- 2. XRechnung as UBL: the XML is what you send to the recipient; the PDF is the readable copy with the XML inside.
Sample.Title("UBL, XRechnung -> PDF/A-3b with the XML inside (pdfa-3b+xml)");
byte[] ubl = ToXml(invoice, Profile.XRechnung, ZUGFeRDFormats.UBL);
Sample.Write("zugferd-csharp-xrechnung.xml", ubl);
r = await service.ConvertAsync(service.GetBuiltInTemplate(FacturelyService.DetectSyntax(ubl)), ubl, new ConvertOptions
{
	Format = "pdfa-3b+xml",
	Locale = new LocaleSettings("de", "de-DE"),
});
if (Sample.Report("pdfa-3b+xml", r)) Sample.Write("zugferd-csharp-xrechnung.pdf", r.Pdf, "attached: " + string.Join(", ", r.Attachments));
Sample.Expect(r.Success, "the UBL invoice converted");
Sample.ExpectLicensed(r.Attachments.Any(a => a.EndsWith(".xml")), "the UBL XML embedded");

return Sample.ExitCode;

static byte[] ToXml(InvoiceDescriptor invoice, Profile profile, ZUGFeRDFormats format)
{
	using var stream = new MemoryStream();
	invoice.Save(stream, ZUGFeRDVersion.Version23, profile, format);
	return stream.ToArray();
}

// Your existing ZUGFeRD-csharp code. All names and numbers are made up.
static InvoiceDescriptor CreateInvoice()
{
	InvoiceDescriptor d = InvoiceDescriptor.CreateInvoice("RE-2027-0001", new DateTime(2027, 1, 15), CurrencyCodes.EUR);
	d.ReferenceOrderNo = "04011000-12345-03";                       // buyer reference (Leitweg-ID for public buyers)
	d.BusinessProcess = "urn:fdc:peppol.eu:2017:poacc:billing:01:1.0";
	d.ActualDeliveryDate = new DateTime(2027, 1, 12);

	d.SetSeller("Muster Software GmbH", "10115", "Berlin", "Beispielstraße 1", CountryCodes.DE);
	d.SetSellerContact("Erika Muster", "", "rechnung@example.com", "+49 30 0000000");
	d.SetSellerElectronicAddress("rechnung@example.com", ElectronicAddressSchemeIdentifiers.ElectronicMailSmtp);
	d.AddSellerTaxRegistration("DE123456789", TaxRegistrationSchemeID.VA);

	d.SetBuyer("Beispiel Handel AG", "20095", "Hamburg", "Musterweg 7", CountryCodes.DE);
	d.SetBuyerElectronicAddress("einkauf@example.com", ElectronicAddressSchemeIdentifiers.ElectronicMailSmtp);

	d.AddTradeLineItem(name: "Wartung Software", netUnitPrice: 95.00m, description: "Januar 2027", unitCode: QuantityCodes.HUR,
		billedQuantity: 8m, lineTotalAmount: 760.00m, taxType: TaxTypes.VAT, categoryCode: TaxCategoryCodes.S, taxPercent: 19m);
	d.AddTradeLineItem(name: "Lizenz Lagerverwaltung", netUnitPrice: 240.00m, description: "1 Jahr", unitCode: QuantityCodes.H87,
		billedQuantity: 1m, lineTotalAmount: 240.00m, taxType: TaxTypes.VAT, categoryCode: TaxCategoryCodes.S, taxPercent: 19m);

	d.AddApplicableTradeTax(1000.00m, 19m, 190.00m, TaxTypes.VAT, TaxCategoryCodes.S);
	d.SetTotals(lineTotalAmount: 1000.00m, taxBasisAmount: 1000.00m, taxTotalAmount: 190.00m, grandTotalAmount: 1190.00m, duePayableAmount: 1190.00m);
	d.SetPaymentMeans(PaymentMeansTypeCodes.SEPACreditTransfer);
	d.AddCreditorFinancialAccount("DE89370400440532013000", "COBADEFFXXX", name: "Muster Software GmbH");
	d.AddTradePaymentTerms("Zahlbar innerhalb von 14 Tagen ohne Abzug.", new DateTime(2027, 1, 29));
	return d;
}
