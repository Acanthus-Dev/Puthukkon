# Limits

Puthukkon rewrites patterns that it can recognise with certainty. This page says where it does not help.

## What it does not do

- It reads C# only. Visual Basic, XAML and configuration files are left alone.
- It does not upgrade target frameworks or project files.
- It does not restructure code across files, for example to move `HttpClient` into dependency injection. It gives a hint instead.
- It has no rules of your own. For banning your own APIs, use Microsoft's `BannedApiAnalyzers`.

## What a clean scan means

A scan without findings means that none of the known patterns was found. It does not mean that the code is modern, correct or secure. [PTK061](../rules/PTK061.md) finds some SQL built from strings, for example, but it does not replace a security review.

`puthukkon scan` also leaves out info rules by default. Add `--severity info` to see them.

## Hints and fixes

About two thirds of the rules are hints without an automatic fix. Where a fix exists, it is offered only if it fits your code. The rule page lists the cases under "When the fix is not offered".

## Preview

Puthukkon is in preview. It is tested with sample projects for .NET Framework 4.7.2 and .NET 10, and has not yet been tried on a wide range of real solutions. You may see false positives. Please [report them](https://github.com/Acanthus-Dev/Puthukkon/issues) with the smallest code that shows the problem, the target framework and the rule ID.

## Privacy

The analyzers and the tool send nothing: there is no telemetry and no AI. The tool opens your solution with MSBuild, which runs the solution's own build logic, so scan only code that you would also build. Commands that build or add packages use your configured NuGet feeds.
