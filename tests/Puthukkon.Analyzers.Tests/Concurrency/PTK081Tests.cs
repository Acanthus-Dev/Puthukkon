using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Concurrency;

public class PTK081Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System.ComponentModel;
        class C { object o = {|PTK081:new BackgroundWorker()|} { WorkerReportsProgress = true }; BackgroundWorker p = {|PTK081:new()|}; }
        """;

    [Fact]
    public Task Uses_of_an_existing_worker() => Check(
        """
        using System.ComponentModel;
        class C { void M(BackgroundWorker w) => w.RunWorkerAsync(); }
        """);
}
