<?xml version="1.0" encoding="UTF-8"?>
<!-- "Foreign" template that never ends: a named template calling itself without a stop condition. It compiles; at run time the
     sandbox stops it (recursion depth / time limit) and the conversion returns an error - the service keeps running. -->
<xsl:stylesheet version="1.0"
    xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
    xmlns:fo="http://www.w3.org/1999/XSL/Format">

  <xsl:template name="forever">
    <xsl:param name="n" select="0"/>
    <xsl:call-template name="forever"><xsl:with-param name="n" select="$n + 1"/></xsl:call-template>
  </xsl:template>

  <xsl:template match="/">
    <fo:root>
      <fo:layout-master-set>
        <fo:simple-page-master master-name="A4" page-width="210mm" page-height="297mm" margin="20mm"><fo:region-body/></fo:simple-page-master>
      </fo:layout-master-set>
      <fo:page-sequence master-reference="A4">
        <fo:flow flow-name="xsl-region-body"><fo:block><xsl:call-template name="forever"/></fo:block></fo:flow>
      </fo:page-sequence>
    </fo:root>
  </xsl:template>

</xsl:stylesheet>
