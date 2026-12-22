using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes;

/// <summary>
/// Base class of all fixes. A rule only describes how to edit one finding; single fix, fix-all and the CLI all run
/// through <see cref="FixDocumentAsync"/>, so they always agree (ADR-0005).
/// </summary>
public abstract class PuthukkonCodeFixProvider(string ruleId, string title) : CodeFixProvider
{
    private static readonly FixAllProvider DocumentFixAll = FixAllProvider.Create(FixAllInDocumentAsync);

    /// <summary>The rule this provider fixes.</summary>
    public string RuleId { get; } = ruleId;

    /// <inheritdoc />
    public sealed override ImmutableArray<string> FixableDiagnosticIds { get; } = ImmutableArray.Create(ruleId);

    /// <inheritdoc />
    public sealed override FixAllProvider GetFixAllProvider() => DocumentFixAll;

    /// <inheritdoc />
    public sealed override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        foreach (var diagnostic in context.Diagnostics)
        {
            if (!IsFixable(diagnostic))
                continue;

            var single = ImmutableArray.Create(diagnostic);
            context.RegisterCodeFix(
                CodeAction.Create(title, ct => FixDocumentAsync(context.Document, single, ct), equivalenceKey: RuleId),
                diagnostic);
        }

        return Task.CompletedTask;
    }

    /// <summary>True when the analyzer decided that a fix is safe for this occurrence.</summary>
    public static bool IsFixable(Diagnostic diagnostic) => diagnostic.Properties.ContainsKey(DiagnosticProperties.Fix);

    /// <summary>Applies the fix for all given findings of this rule to one document.</summary>
    public async Task<Document> FixDocumentAsync(Document document, ImmutableArray<Diagnostic> diagnostics, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        if (root is null || model is null)
            return document;

        var editor = new SyntaxEditor(root, document.Project.Solution.Services);
        var context = new FixContext(document, root, model, editor, cancellationToken);
        foreach (var diagnostic in diagnostics.Where(IsFixable).OrderBy(d => d.Location.SourceSpan.Start))
        {
            cancellationToken.ThrowIfCancellationRequested();
            Apply(context, diagnostic, root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true));
        }

        var newRoot = FixSyntax.Tidy((CompilationUnitSyntax)editor.GetChangedRoot());
        foreach (var ns in context.UsingsToAdd)
            newRoot = Usings.Add(newRoot, model, ns);

        var result = document.WithSyntaxRoot(newRoot);
        result = await Simplifier.ReduceAsync(result, Simplifier.Annotation, cancellationToken: cancellationToken).ConfigureAwait(false);
        var trimmed = await Usings.TrimAsync(document, result, context.UsingsToTrim, cancellationToken).ConfigureAwait(false);
        if (trimmed != result)
        {
            // With the old using gone, names such as JsonSerializer are no longer ambiguous.
            result = await Simplifier.ReduceAsync(trimmed, Simplifier.Annotation, cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        return await Formatter.FormatAsync(result, Formatter.Annotation, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Queues the edits for one finding on <see cref="FixContext.Editor"/>.</summary>
    /// <param name="context">The document being fixed.</param>
    /// <param name="diagnostic">The finding; its properties carry what the analyzer already worked out.</param>
    /// <param name="node">The innermost node at the diagnostic location, in the original tree.</param>
    protected abstract void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node);

    private static Task<Document?> FixAllInDocumentAsync(FixAllContext context, Document document, ImmutableArray<Diagnostic> diagnostics)
    {
        if (context.CodeFixProvider is not PuthukkonCodeFixProvider provider)
            throw new InvalidOperationException("Unexpected code fix provider.");

        return Fix();

        async Task<Document?> Fix() =>
            await provider.FixDocumentAsync(document, diagnostics, context.CancellationToken).ConfigureAwait(false);
    }
}
