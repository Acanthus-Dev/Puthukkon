using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Performance;

/// <summary>PTK171: ArrayList / Hashtable → List&lt;T&gt; / Dictionary&lt;TKey, TValue&gt;.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK171_NonGenericCollectionAnalyzer() : UsageAnalyzer(Descriptors.PTK171, Usage.New("System.Collections.ArrayList"), Usage.New("System.Collections.Hashtable"));
