# OPML .NET Library Specification

## Overview
A modern .NET library for parsing, manipulating, and serializing OPML (Outline Processor Markup Language) 2.0 documents. The library provides a strongly-typed, immutable object model with functional update patterns.

## Technology Stack
- **Target Framework**: .NET 10 only
- **Language**: C# with modern features (records, pattern matching, init properties, nullable reference types)
- **Testing Framework**: TUnit
- **Dependencies**: 
  - System.Collections.Immutable
  - Microsoft.Extensions.Logging.Abstractions
  - Microsoft.Extensions.Http.Abstractions (for include resolution)

## Architecture Principles

### 1. Object Model
- **Strongly-typed** object model mapping OPML XML to C# records
- **Immutable** design using records with positional parameters
- **Value equality** semantics for all record types
- **Discriminated union pattern** for different outline types (single `Outline` class with `Type` property)

### 2. API Design
- **Async-only** APIs for I/O operations (`ParseAsync`, `SaveAsync`, `GetHeadAsync`, `StreamOutlinesAsync`)
- **Functional update helpers** with `WithUpdated*` naming pattern (no direct `with` expressions)
- **LINQ-style extension methods** for tree navigation in same namespace as core types
- **Explicit validation** separate from parsing via `Validate()` method
- Entry point: **`OpmlDocument` with static factory methods**

### 3. Parsing Strategy
- **Lenient parsing** with warning collection (parse succeeds even with issues)
- **RFC 822 date parsing** with fallback to null on malformed dates
- **Preserve unknown attributes** in dictionary for round-tripping
- **Namespace-aware** parsing with configuration support
- **Auto-detect encoding** from BOM and XML declaration
- **Streaming parser** for large files via `IAsyncEnumerable<OutlineNode>`

### 4. Error Handling
- **Collect warnings/errors** in `ParseResult<OpmlDocument>` with both document and diagnostics
- **Structured error codes** grouped by category (separate enums for parse vs validation errors)
- **Auto-log warnings** via `ILogger` during parsing
- **XmlException bubbles up** for malformed XML (clear distinction from OPML errors)
- **Constructor validation** throws `ArgumentException` for invalid required fields

### 5. Serialization
- **Canonical formatting** with consistent indentation and structure
- **Sensible defaults** with no configuration options
- **Optional validation** before save (configurable)
- **Preserve unknown attributes** and custom data for round-tripping
- **Always serialize as OPML 2.0** (only version supported)

## Core Type System

### Records Structure
All types use **positional records** for immutability and conciseness:

```csharp
public record OpmlDocument(Head Head, Body Body);
public record Body(ImmutableList<Outline> Outlines);
public record Head(string? Title, DateTimeOffset? DateCreated, DateTimeOffset? DateModified, 
                   Head.Owner Owner, Head.Window Window, Head.Dates Dates, string? Docs);
```

### Head Sub-Records (Nested Types)
Grouped logical properties as nested records inside `Head`:
- **`Head.Owner`**: `OwnerName`, `OwnerEmail`, `OwnerId` 
- **`Head.Window`**: `Top`, `Left`, `Bottom`, `Right`, `VertScrollState`
- **`Head.Dates`**: `Created`, `Modified`

Use **Empty pattern** with public static readonly properties (e.g., `Owner.Empty`) for optional groups.

**Ignored Head elements**: `expansionState` (editor-specific metadata)

### Outline Record
```csharp
public record Outline(
    string Text,  // Required - display text
    string? Type, // Optional - rss, link, include, etc.
    // Standard optional attributes
    string? XmlUrl,
    OpmlUrl? HtmlUrl,
    // ... other attributes
    ImmutableList<Outline> Children,
    ImmutableDictionary<string, string> CustomAttributes
);
```

**Text handling**: Two separate properties for raw and decoded versions:
- `TextRaw` - original XML-encoded text
- `Text` - HTML entity decoded text

### Custom Types

#### OpmlUrl
- **Store original string** plus parsed `Uri` if valid
- Lenient parsing (stores invalid URLs for round-tripping)
- Support relative URLs (relative to document base)

#### Category
- Parse slash-separated paths (`"/business/finance"`)
- **Hierarchical queries** only: `IsUnder(string)` method
- Case-sensitive matching
- Normalize paths (handle missing/trailing slashes)

#### OutlineNode (for streaming)
- Contains `Outline` instance
- Metadata: `Depth` (int) and `ParentPath` (string)
- Used in `IAsyncEnumerable<OutlineNode>` streaming

## API Surface

### Parsing
```csharp
// Main parsing (non-streaming)
public static Task<ParseResult<OpmlDocument>> ParseAsync(Stream stream, OpmlParserOptions? options = null, CancellationToken cancellationToken = default);

// Streaming for large files
public static Task<Head> GetHeadAsync(Stream stream, OpmlParserOptions? options = null, CancellationToken cancellationToken = default);
public static IAsyncEnumerable<OutlineNode> StreamOutlinesAsync(Stream stream, OpmlParserOptions? options = null, CancellationToken cancellationToken = default);
```

### OpmlParserOptions
```csharp
public record OpmlParserOptions(
    int MaxDepth = 1000,
    long MaxDocumentSize = 100_000_000,
    int MaxStringLength = 10_000,
    bool NamespaceAware = true,
    IHttpClientFactory? HttpClientFactory = null,
    ILogger? Logger = null
);
```

### Serialization
```csharp
public Task SaveAsync(Stream stream, bool validate = false, CancellationToken cancellationToken = default);
```

### Validation
```csharp
public ValidationResult Validate();
```

**ValidationResult**:
- Contains structured errors/warnings with error codes
- Error codes grouped by category (enums: `ParseErrorCode`, `ValidationErrorCode`)
- Includes message strings with error details

**ParseResult<T>**:
- Includes embedded `ValidationResult`
- Contains parsed document plus warnings from lenient parsing

### Functional Updates (Batch)
```csharp
public OpmlDocument WithUpdatedOutlines(Func<Outline, bool> predicate, params Func<Outline, Outline>[] updaters);
public Body WithUpdatedOutlines(Func<Outline, bool> predicate, params Func<Outline, Outline>[] updaters);
```

Single predicate, apply multiple updater functions efficiently.

### LINQ-Style Navigation (Extension Methods)
In same namespace as `Outline`, automatically available:
```csharp
public static IEnumerable<Outline> Descendants(this Outline outline);
public static IEnumerable<Outline> DescendantsAndSelf(this Outline outline);
public static IEnumerable<Outline> Ancestors(this Outline outline); // if parent tracking added later
```

### Diff Functionality
```csharp
public static DiffResult Diff(Body left, Body right);
```

**DiffResult**: 
- Collection of structured changes (document-level granularity)
- Change types: `OutlineAdded`, `OutlineRemoved`, `OutlineModified`
- **Includes path information** as strings (e.g., "body/outline[2]/outline[0]")
- Compares outline trees only (not head)

### Include Resolution
```csharp
public Task<OpmlDocument> ResolveIncludeAsync(CancellationToken cancellationToken = default);
```

Extension method on `Outline` for `type="include"`:
- Resolves HTTP/HTTPS and file:// URLs
- Returns resolved `OpmlDocument` (users manually integrate)
- Paths relative to document location (if loaded from file)
- Uses `IHttpClientFactory` from parser options

## Collection Types
- **`ImmutableList<T>`** from System.Collections.Immutable for all collections
- **Empty collections instead of null** (never null collections)

## Nullability
- **Nullable reference types enabled** project-wide (`<Nullable>enable</Nullable>`)
- **Aggressive nullability annotations** (non-nullable by default, `?` for optional)
- **Empty collections** preferred over null for collection properties

## Access Modifiers
- **Mixed approach** based on complexity:
  - Simple records: public constructors
  - Complex validation: internal constructors with public factory methods
- **InternalsVisibleTo**: Test assembly only

## Security
- **Configurable security limits** via `OpmlParserOptions` (passed per-parse)
- Limits: max depth, max document size, max string length
- XML entity expansion protection (rely on XML parser defaults + size limits)
- URL validation in include resolution (prevent SSRF)

## Project Structure
```
OPML.sln
├── src/
│   └── OPML/
│       └── OPML.csproj
├── tests/
│   └── OPML.Tests/
│       └── OPML.Tests.csproj
├── benchmarks/
│   └── OPML.Benchmarks/
│       └── OPML.Benchmarks.csproj
└── samples/
    └── OPML.Samples/
        └── OPML.Samples.csproj
```

## Testing Strategy

### Framework & Organization
- **TUnit** test framework
- **Organized by scenario**: RoundTripTests, RealWorldTests, EdgeCaseTests
- **Real-world corpus**: Downloaded on-demand during test runs, cached locally
- **Test sample**: https://opml.org/spec2.opml?format=opml

### Coverage
- Basic parsing with spec sample
- Round-trip testing (parse → serialize → parse, verify equality)
- Real-world OPML files from the wild
- Edge cases (malformed dates, unknown attributes, deep nesting)
- Validation scenarios
- Streaming parser tests

## Benchmarks
- Separate **OPML.Benchmarks** project
- BenchmarkDotNet for parsing and serialization performance
- Memory allocation tracking
- Not part of main test suite

## Documentation

### README.md Sections
1. **Quick start**: Installation and basic usage
2. **Features list**: Key capabilities
3. **API examples**: Parse, create, query, update, diff operations

### Code Documentation
- **XML doc comments**: Summaries on all public APIs
- **Code examples**: In README and sample projects, not XML docs

### Samples
- **OPML.Samples project**: Basic parsing and querying scenario
  - Read OPML file
  - Query for RSS feeds
  - Display outline hierarchy

## Package Metadata
- **Package ID**: `OPML`
- **License**: MIT
- **Target**: net10.0 only
- **Repository URL**: Include in package metadata
- **Tags**: opml, xml, syndication, rss, outline
- **Semantic Versioning**: MAJOR.MINOR.PATCH (strict semver, no breaking changes in minors)

## CI/CD
- **GitHub Actions**: Build and test on every commit/PR
- **NuGet publish**: On tags/releases
- **Source Link**: Enabled for debugging
- **Deterministic builds**: Enabled

## Versioning & Changelog
- **Semantic versioning** with strict guarantees
- **CHANGELOG.md**: Track all changes
- **GitHub releases**: With release notes
- **No community infrastructure** initially (no CODE_OF_CONDUCT, CONTRIBUTING, templates)

## Out of Scope (v1.0)
- OPML 1.0 and 1.1 support (2.0 only)
- XSD schema files
- Auto-resolving includes during parse (manual only)
- Parent references in outline tree (complicates immutability)
- Path-based queries (XPath-like)
- Visitor pattern support
- Merge operations (only diff)
- Diff reversibility/patches