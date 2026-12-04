<?xml version="1.0" encoding="UTF-8"?>
<!-- "Foreign" template: what a client uploads (compiled with TemplateTrust.User - sandboxed).
     Plain XSLT + XSL-FO works as usual; the client's own layout of a UBL invoice. -->
<xsl:stylesheet version="1.0"
    xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
    xmlns:fo="http://www.w3.org/1999/XSL/Format"
    xmlns:inv="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2"
    xmlns:cac="urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2"
    xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2"
    exclude-result-prefixes="inv cac cbc">

  <xsl:template match="/inv:Invoice">
    <fo:root font-family="Georgia, Times New Roman" font-size="11pt">
      <fo:layout-master-set>
        <fo:simple-page-master master-name="Letter" page-width="8.5in" page-height="11in" margin="1in">
          <fo:region-body/>
        </fo:simple-page-master>
      </fo:layout-master-set>
      <fo:page-sequence master-reference="Letter">
        <fo:flow flow-name="xsl-region-body">
          <fo:block font-size="16pt" text-align="center" border-bottom="1pt solid black" space-after="12pt">
            <xsl:value-of select="cac:AccountingSupplierParty/cac:Party/cac:PartyName/cbc:Name"/>
          </fo:block>
          <fo:block>Bill to: <xsl:value-of select="cac:AccountingCustomerParty/cac:Party/cac:PartyName/cbc:Name"/></fo:block>
          <fo:block space-after="12pt">Invoice <xsl:value-of select="cbc:ID"/> of <xsl:value-of select="cbc:IssueDate"/></fo:block>
          <xsl:for-each select="cac:InvoiceLine">
            <fo:block text-align-last="justify">
              <xsl:value-of select="cac:Item/cbc:Name"/>
              <fo:leader leader-pattern="dots"/>
              <xsl:value-of select="cbc:LineExtensionAmount"/>
            </fo:block>
          </xsl:for-each>
          <fo:block text-align-last="justify" font-weight="bold" space-before="12pt">
            Total <fo:leader leader-pattern="space"/>
            <xsl:value-of select="cac:LegalMonetaryTotal/cbc:PayableAmount"/><xsl:text> </xsl:text><xsl:value-of select="cbc:DocumentCurrencyCode"/>
          </fo:block>
        </fo:flow>
      </fo:page-sequence>
    </fo:root>
  </xsl:template>

</xsl:stylesheet>
