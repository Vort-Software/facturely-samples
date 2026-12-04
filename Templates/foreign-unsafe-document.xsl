<?xml version="1.0" encoding="UTF-8"?>
<!-- "Foreign" template that tries to read a file on the server with document().
     As a client's template (TemplateTrust.User) the sandbox refuses it: the error comes back in CompiledTemplate.Errors
     or ConvertResult.Errors, nothing is read, the service keeps running. -->
<xsl:stylesheet version="1.0"
    xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
    xmlns:fo="http://www.w3.org/1999/XSL/Format">

  <xsl:template match="/">
    <fo:root>
      <fo:layout-master-set>
        <fo:simple-page-master master-name="A4" page-width="210mm" page-height="297mm" margin="20mm">
          <fo:region-body/>
        </fo:simple-page-master>
      </fo:layout-master-set>
      <fo:page-sequence master-reference="A4">
        <fo:flow flow-name="xsl-region-body">
          <fo:block>Server file: <xsl:value-of select="document('file:///C:/Windows/win.ini')"/></fo:block>
        </fo:flow>
      </fo:page-sequence>
    </fo:root>
  </xsl:template>

</xsl:stylesheet>
