<?xml version="1.0" encoding="UTF-8"?>
<!-- A client's template (compiled with TemplateTrust.User) with a logo. The logo is the parameter "logo": by default the file logo.png
     in the client's resources folder (this folder); the caller can pass another file name or a data: URI
     (LocaleSettings.Parameters["logo"]). -->
<xsl:stylesheet version="1.0"
    xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
    xmlns:fo="http://www.w3.org/1999/XSL/Format"
    xmlns:inv="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2"
    xmlns:cac="urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2"
    xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2"
    exclude-result-prefixes="inv cac cbc">

  <xsl:param name="logo" select="'logo.png'"/>

  <xsl:template match="/inv:Invoice">
    <fo:root font-family="Arial" font-size="10pt">
      <fo:layout-master-set>
        <fo:simple-page-master master-name="A4" page-width="210mm" page-height="297mm" margin="20mm"><fo:region-body/></fo:simple-page-master>
      </fo:layout-master-set>
      <fo:page-sequence master-reference="A4">
        <fo:flow flow-name="xsl-region-body">
          <fo:block space-after="8mm"><fo:external-graphic src="url('{$logo}')" content-width="35mm"/></fo:block>
          <fo:block font-size="16pt" font-weight="bold" space-after="4mm">Invoice <xsl:value-of select="cbc:ID"/></fo:block>
          <fo:block space-after="6mm">Date <xsl:value-of select="cbc:IssueDate"/> · Customer
            <xsl:value-of select="cac:AccountingCustomerParty/cac:Party/cac:PartyLegalEntity/cbc:RegistrationName"/></fo:block>
          <xsl:for-each select="cac:InvoiceLine">
            <fo:block><xsl:value-of select="cac:Item/cbc:Name"/>: <xsl:value-of select="cbc:LineExtensionAmount"/>
              <xsl:text> </xsl:text><xsl:value-of select="cbc:LineExtensionAmount/@currencyID"/></fo:block>
          </xsl:for-each>
          <fo:block font-weight="bold" space-before="4mm">Total <xsl:value-of select="cac:LegalMonetaryTotal/cbc:PayableAmount"/>
            <xsl:text> </xsl:text><xsl:value-of select="cbc:DocumentCurrencyCode"/></fo:block>
        </fo:flow>
      </fo:page-sequence>
    </fo:root>
  </xsl:template>

</xsl:stylesheet>
