using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK219: System.Drawing in server code → ImageSharp / SkiaSharp.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK219_ServerDrawingAnalyzer() : UsageAnalyzer(
    Descriptors.PTK219,
    Usage.New("System.Drawing.Bitmap"), Usage.Call("System.Drawing.Graphics", "FromImage"), Usage.Call("System.Drawing.Image", "FromFile", "FromStream"))
{
    private static readonly string[] Server = ["Microsoft.AspNetCore.Mvc.ControllerBase", "Microsoft.Extensions.Hosting.BackgroundService", "System.Web.HttpContext"];
    private static readonly string[] Desktop = ["System.Windows.FrameworkElement", "System.Windows.Forms.Control"];

    protected override bool AppliesTo(CompilationCapabilities capabilities) => Server.Any(capabilities.HasType) && !Desktop.Any(capabilities.HasType);
}
