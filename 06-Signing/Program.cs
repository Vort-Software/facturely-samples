// Signing PDFs (PAdES). A customer's private key must never reach your server. Two ways keep it where it is:
//   1. deferred signing - the server prepares the PDF and a digest, the customer's side signs the digest (browser, signing app,
//      smart card), the server completes the PDF with the signature value;
//   2. an IPdfSigner - your adapter to a key vault / HSM / remote signing service; the library passes it only the digest.
// The test certificates here are self-signed and made in memory at start; nothing is read from or written to a certificate store.
//
//   dotnet run [-- --license KEY --fonts DIR --out DIR]
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Facturely.XmlServer;

FacturelyService service = Sample.CreateService(args);
ConvertResult invoice = await service.ConvertAsync(service.GetBuiltInTemplate(InvoiceSyntax.Ubl), Sample.Data("invoice-ubl.xml"), "pdfa-3b");
Sample.Report("pdfa-3b", invoice);

// --- 1. Deferred signing ---------------------------------------------------------------------------------------------------
Sample.Title("deferred signing (the customer's key stays with the customer)");
var customer = new CustomerSide("CN=Jane Customer, O=Contoso Retail SARL");

// server, step 1: only the PUBLIC certificate is needed
var request = new SignatureRequest
{
	Certificate = customer.PublicCertificate,
	Options = new SignatureOptions { Reason = "Invoice approved", Location = "Lyon", Level = PadesLevel.BaselineB },
};
PreparedSignature prepared = await service.PrepareSignatureAsync(invoice.Pdf, request);
if (!prepared.Success) { Sample.Errors("prepare", prepared.Errors); return 1; }
Console.WriteLine("  server: prepared PDF " + prepared.Pdf.Length + " bytes; digest (" + prepared.DigestAlgorithm + ", " + prepared.KeyAlgorithm + ") " +
	Convert.ToHexString(prepared.Digest));

// customer, step 2: sign the digest (sent to the browser / signing app; only these few bytes travel)
byte[] signatureValue = customer.SignDigest(prepared.Digest, prepared.DigestAlgorithm);
Console.WriteLine("  customer: signature value " + signatureValue.Length + " bytes");

// server, step 3: put the value in. The prepared PDF and the request can be kept between two HTTP calls (stateless form:
// CompleteSignatureAsync(preparedPdf, signatureValue, request)). A value made with another key is refused.
SignResult signed = await service.CompleteSignatureAsync(prepared, signatureValue);
if (signed.Success) Sample.Write("signed-deferred.pdf", signed.Pdf, "PAdES " + signed.Level);
else Sample.Errors("complete", signed.Errors);
Sample.Expect(signed.Success, "deferred signature completed");

SignResult wrong = await service.CompleteSignatureAsync(prepared, new CustomerSide("CN=Somebody Else").SignDigest(prepared.Digest, prepared.DigestAlgorithm));
Console.WriteLine("  a value of another key: " + (wrong.Success ? "accepted?!" : "refused - " + wrong.Errors[0].Text));
Sample.Expect(!wrong.Success, "a foreign signature value is refused");

// --- 2. An external signer (key vault / HSM / remote service) -------------------------------------------------------------
Sample.Title("IPdfSigner (the key lives in a vault)");
var vault = new VaultSigner();
ConvertResult sealedPdf = await service.ConvertAsync(service.GetBuiltInTemplate(InvoiceSyntax.Cii), Sample.Data("invoice-cii.xml"), new ConvertOptions
{
	Format = "facturx",
	// sign while converting; SignAsync(pdf, signature) signs any existing PDF the same way
	Signature = new PdfSignature(vault, new SignatureOptions { Reason = "Issued by Woodgrove Office Furniture", SignerName = "Billing service" }),
});
if (Sample.Report("facturx + signature", sealedPdf)) Sample.Write("signed-vault-facturx.pdf", sealedPdf.Pdf, "the vault was asked " + vault.Calls + " time(s)");
Sample.ExpectLicensed(sealedPdf.Success && vault.Calls == 1, "signed through the vault");

// Levels BaselineT / LT / LTA add an RFC 3161 time-stamp (SignatureOptions.TimestampUrl) and validation data - they need
// network access to your time-stamp authority. A test run is encrypted and is never signed; the page-by-page mode cannot sign.
// For the service's own seal from a PFX or the Windows certificate store see PdfSigners - not for customers' keys.

return Sample.ExitCode;

/// <summary>Stands for the customer's browser / signing app: holds the private key, gives out only the public certificate.</summary>
sealed class CustomerSide
{
	readonly X509Certificate2 key;

	public CustomerSide(string subject)
	{
		using RSA rsa = RSA.Create(2048);
		var req = new CertificateRequest(subject, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
		req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation, true));
		key = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
	}

#pragma warning disable SYSLIB0057 // X509CertificateLoader is .NET 9+; this also builds for .NET 8
	public X509Certificate2 PublicCertificate => new X509Certificate2(key.RawData);
#pragma warning restore SYSLIB0057

	public byte[] SignDigest(byte[] digest, string algorithm)
	{
		using RSA rsa = key.GetRSAPrivateKey();
		return rsa.SignHash(digest, new HashAlgorithmName(algorithm), RSASignaturePadding.Pkcs1);
	}
}

/// <summary>
/// An IPdfSigner over a "vault": here an ECDSA key in memory; in production a call to Azure Key Vault, AWS KMS, an HSM (PKCS#11)
/// or a remote qualified signature service that signs a digest.
/// </summary>
sealed class VaultSigner : IPdfSigner
{
	readonly ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
	public int Calls;

	public VaultSigner()
	{
		var req = new CertificateRequest("CN=Woodgrove e-seal (test), O=Woodgrove Office Furniture GmbH", key, HashAlgorithmName.SHA256);
		Certificate = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
	}

	public X509Certificate2 Certificate { get; }
	public IReadOnlyList<X509Certificate2> Chain => Array.Empty<X509Certificate2>();

	public Task<byte[]> SignAsync(byte[] digest, string digestAlgorithm, CancellationToken cancellationToken)
	{
		Calls++;
		return Task.FromResult(key.SignHash(digest));   // ECDSA, IEEE P1363 r || s (DER is accepted as well)
	}
}
