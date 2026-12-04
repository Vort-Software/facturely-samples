<?xml version="1.0" encoding="UTF-8"?>
<!-- "Foreign" template with embedded C# (msxsl:script). Scripts would run arbitrary code on the server: the sandbox refuses them
     when the template is compiled (and extension objects other than the invoice formatter are not available either). -->
<xsl:stylesheet version="1.0"
    xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
    xmlns:fo="http://www.w3.org/1999/XSL/Format"
    xmlns:msxsl="urn:schemas-microsoft-com:xslt"
    xmlns:user="urn:example:user">

  <msxsl:script language="C#" implements-prefix="user">
    public string MachineName() { return System.Environment.MachineName; }
  </msxsl:script>

  <xsl:template match="/">
    <fo:root>
      <fo:layout-master-set>
        <fo:simple-page-master master-name="A4" page-width="210mm" page-height="297mm" margin="20mm"><fo:region-body/></fo:simple-page-master>
      </fo:layout-master-set>
      <fo:page-sequence master-reference="A4">
        <fo:flow flow-name="xsl-region-body"><fo:block>Server: <xsl:value-of select="user:MachineName()"/></fo:block></fo:flow>
      </fo:page-sequence>
    </fo:root>
  </xsl:template>

</xsl:stylesheet>
