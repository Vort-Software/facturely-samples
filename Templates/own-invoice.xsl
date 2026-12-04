<?xml version="1.0" encoding="UTF-8"?>
<!-- "Own" template: a short UBL invoice layout written by your team (compiled with TemplateTrust.BuiltIn).
     XSLT 1.0 -> XSL-FO; the engine lays the FO out to PDF. -->
<xsl:stylesheet version="1.0"
    xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
    xmlns:fo="http://www.w3.org/1999/XSL/Format"
    xmlns:inv="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2"
    xmlns:cac="urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2"
    xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2"
    exclude-result-prefixes="inv cac cbc">

  <xsl:output method="xml" encoding="UTF-8"/>

  <xsl:template match="/inv:Invoice">
    <fo:root font-family="Segoe UI, Arial" font-size="10pt">
      <fo:layout-master-set>
        <fo:simple-page-master master-name="A4" page-width="210mm" page-height="297mm" margin="20mm">
          <fo:region-body margin-bottom="12mm"/>
          <fo:region-after extent="10mm"/>
        </fo:simple-page-master>
      </fo:layout-master-set>
      <fo:page-sequence master-reference="A4">
        <fo:static-content flow-name="xsl-region-after">
          <fo:block text-align="end" font-size="8pt" color="#666">Page <fo:page-number/></fo:block>
        </fo:static-content>
        <fo:flow flow-name="xsl-region-body">
          <fo:block font-size="20pt" font-weight="bold" color="#1F4E79" space-after="4mm">INVOICE <xsl:value-of select="cbc:ID"/></fo:block>
          <fo:block space-after="6mm">Issue date: <xsl:value-of select="cbc:IssueDate"/>
            <xsl:if test="cbc:DueDate"> · Due: <xsl:value-of select="cbc:DueDate"/></xsl:if></fo:block>

          <fo:table table-layout="fixed" width="100%" space-after="8mm">
            <fo:table-column column-width="50%"/>
            <fo:table-column column-width="50%"/>
            <fo:table-body>
              <fo:table-row>
                <fo:table-cell><xsl:apply-templates select="cac:AccountingSupplierParty/cac:Party"><xsl:with-param name="title" select="'Seller'"/></xsl:apply-templates></fo:table-cell>
                <fo:table-cell><xsl:apply-templates select="cac:AccountingCustomerParty/cac:Party"><xsl:with-param name="title" select="'Buyer'"/></xsl:apply-templates></fo:table-cell>
              </fo:table-row>
            </fo:table-body>
          </fo:table>

          <fo:table table-layout="fixed" width="100%" border-bottom="0.5pt solid #1F4E79">
            <fo:table-column column-width="55%"/>
            <fo:table-column column-width="15%"/>
            <fo:table-column column-width="15%"/>
            <fo:table-column column-width="15%"/>
            <fo:table-header>
              <fo:table-row background-color="#1F4E79" color="white" font-weight="bold">
                <fo:table-cell padding="2pt"><fo:block>Item</fo:block></fo:table-cell>
                <fo:table-cell padding="2pt"><fo:block text-align="end">Qty</fo:block></fo:table-cell>
                <fo:table-cell padding="2pt"><fo:block text-align="end">Price</fo:block></fo:table-cell>
                <fo:table-cell padding="2pt"><fo:block text-align="end">Amount</fo:block></fo:table-cell>
              </fo:table-row>
            </fo:table-header>
            <fo:table-body>
              <xsl:for-each select="cac:InvoiceLine">
                <fo:table-row>
                  <fo:table-cell padding="2pt"><fo:block><xsl:value-of select="cac:Item/cbc:Name"/></fo:block></fo:table-cell>
                  <fo:table-cell padding="2pt"><fo:block text-align="end"><xsl:value-of select="cbc:InvoicedQuantity"/></fo:block></fo:table-cell>
                  <fo:table-cell padding="2pt"><fo:block text-align="end"><xsl:value-of select="format-number(cac:Price/cbc:PriceAmount, '#,##0.00')"/></fo:block></fo:table-cell>
                  <fo:table-cell padding="2pt"><fo:block text-align="end"><xsl:value-of select="format-number(cbc:LineExtensionAmount, '#,##0.00')"/></fo:block></fo:table-cell>
                </fo:table-row>
              </xsl:for-each>
            </fo:table-body>
          </fo:table>

          <fo:block text-align="end" space-before="4mm">Net: <xsl:value-of select="format-number(cac:LegalMonetaryTotal/cbc:TaxExclusiveAmount, '#,##0.00')"/></fo:block>
          <fo:block text-align="end">VAT: <xsl:value-of select="format-number(cac:TaxTotal/cbc:TaxAmount, '#,##0.00')"/></fo:block>
          <fo:block text-align="end" font-weight="bold" font-size="12pt">Total due: <xsl:value-of select="format-number(cac:LegalMonetaryTotal/cbc:PayableAmount, '#,##0.00')"/>
            <xsl:text> </xsl:text><xsl:value-of select="cbc:DocumentCurrencyCode"/></fo:block>
        </fo:flow>
      </fo:page-sequence>
    </fo:root>
  </xsl:template>

  <xsl:template match="cac:Party">
    <xsl:param name="title"/>
    <fo:block font-weight="bold" color="#1F4E79"><xsl:value-of select="$title"/></fo:block>
    <fo:block><xsl:value-of select="cac:PartyLegalEntity/cbc:RegistrationName | cac:PartyName/cbc:Name"/></fo:block>
    <fo:block><xsl:value-of select="cac:PostalAddress/cbc:StreetName"/></fo:block>
    <fo:block><xsl:value-of select="cac:PostalAddress/cbc:PostalZone"/><xsl:text> </xsl:text><xsl:value-of select="cac:PostalAddress/cbc:CityName"/></fo:block>
    <fo:block><xsl:value-of select="cac:PostalAddress/cac:Country/cbc:IdentificationCode"/></fo:block>
  </xsl:template>

</xsl:stylesheet>
