# Migration Guide: 0.1-alpha to 0.2.0

Version 0.2.0 removes the dependency on `System.Xml` and uses
[XmlEssentials](https://github.com/CloudNimble/XmlEssentials) (`CloudNimble.Text.Xml`) for reading and writing XML.
The public API (`OpmlDocument`, `ParseAsync`, `GetHeadAsync`, `StreamOutlinesAsync`, `SaveAsync`, and the models) is unchanged.
Most code needs no changes. Check the items below.

## Breaking changes

### 1. Exception type for malformed XML

Malformed XML now throws `CloudNimble.Text.Xml.XmlException`, not `System.Xml.XmlException`.

```csharp
// Before
using System.Xml;
try { await OpmlDocument.ParseAsync(stream); }
catch (XmlException ex) { ... }

// After
using CloudNimble.Text.Xml;
try { await OpmlDocument.ParseAsync(stream); }
catch (XmlException ex) { ... }
```

If your file imports both `System.Xml` and `CloudNimble.Text.Xml`, the name `XmlException` is ambiguous; qualify it or drop the `System.Xml` import.

### 2. UTF-8 only

XmlEssentials reads UTF-8 documents only. Documents in other encodings (for example UTF-16 or ISO-8859-1) are no longer supported. Convert them to UTF-8 before parsing.

### 3. DOCTYPE is rejected

Any document containing a `<!DOCTYPE` declaration fails to parse. This matches the previous behavior (DTD processing was prohibited), but the failure is now always an `XmlException` from XmlEssentials.

## Behavior changes

### `StreamOutlinesAsync` buffers the document

The XmlEssentials reader is a `ref struct` and cannot be used across `await` or `yield`. All parsing methods now read the stream fully into memory first, and `StreamOutlinesAsync` collects outlines before yielding them. The signature and results are the same, but memory use now scales with document size.

### `MaxDocumentSize` limit

`OpmlParserOptions.MaxDocumentSize` is enforced by the reader and is capped at `int.MaxValue` bytes (about 2 GB).

### `MaxStringLength` and entities

Since DTDs are rejected, entity expansion cannot occur. `MaxStringLength` still truncates outline `text` as before.

### Output formatting

`SaveAsync` still writes UTF-8 (no BOM), two-space indentation, and `\n` line endings. Minor whitespace differences from `System.Xml` (for example in empty elements) are possible; the XML is equivalent.

## Dependencies

- Added: `XmlEssentials` 1.0.2 (targets .NET 10 and .NET 11)
- No longer used directly: `System.Xml`
