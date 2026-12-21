// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text;
using System.Xml;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// Writes the core properties part (<c>docProps/core.xml</c>) by hand, so its name, relationship and timestamps are fixed and the
/// same input gives the same bytes. Only the title and the created and modified times are written; no author.
/// </summary>
internal static class CorePropertiesXml
{
    private const string CorePropertiesNamespace = "http://schemas.openxmlformats.org/package/2006/metadata/core-properties";
    private const string DublinCoreNamespace = "http://purl.org/dc/elements/1.1/";
    private const string DublinCoreTermsNamespace = "http://purl.org/dc/terms/";
    private const string SchemaInstanceNamespace = "http://www.w3.org/2001/XMLSchema-instance";
    private const string CorePropertiesPrefix = "cp";
    private const string DublinCorePrefix = "dc";
    private const string DublinCoreTermsPrefix = "dcterms";
    private const string SchemaInstancePrefix = "xsi";
    private const string XmlnsPrefix = "xmlns";
    private const string RootElement = "coreProperties";
    private const string TitleElement = "title";
    private const string CreatedElement = "created";
    private const string ModifiedElement = "modified";
    private const string TypeAttribute = "type";
    private const string DateTimeType = "dcterms:W3CDTF";
    private const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    /// <param name="title">The document title, usually the subject</param>
    /// <param name="timestampUtc">The created and modified time</param>
    internal static byte[] Write(string title, DateTimeOffset timestampUtc)
    {
        var timestamp = timestampUtc.UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture);
        using var stream = new MemoryStream();
        var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false) };
        using (var writer = XmlWriter.Create(stream, settings))
        {
            writer.WriteStartDocument(standalone: true);
            writer.WriteStartElement(CorePropertiesPrefix, RootElement, CorePropertiesNamespace);
            writer.WriteAttributeString(XmlnsPrefix, DublinCorePrefix, null, DublinCoreNamespace);
            writer.WriteAttributeString(XmlnsPrefix, DublinCoreTermsPrefix, null, DublinCoreTermsNamespace);
            writer.WriteAttributeString(XmlnsPrefix, SchemaInstancePrefix, null, SchemaInstanceNamespace);
            writer.WriteElementString(DublinCorePrefix, TitleElement, DublinCoreNamespace, XmlTextSanitizer.Clean(title));
            WriteTimestamp(writer, CreatedElement, timestamp);
            WriteTimestamp(writer, ModifiedElement, timestamp);
            writer.WriteEndElement();
            writer.WriteEndDocument();
        }

        return stream.ToArray();
    }

    private static void WriteTimestamp(XmlWriter writer, string element, string timestamp)
    {
        writer.WriteStartElement(DublinCoreTermsPrefix, element, DublinCoreTermsNamespace);
        writer.WriteAttributeString(SchemaInstancePrefix, TypeAttribute, SchemaInstanceNamespace, DateTimeType);
        writer.WriteString(timestamp);
        writer.WriteEndElement();
    }
}
