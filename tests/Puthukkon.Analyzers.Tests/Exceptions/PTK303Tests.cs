using System.Threading.Tasks;
using Puthukkon.Analyzers.Exceptions;
using Puthukkon.CodeFixes.Exceptions;

namespace Puthukkon.Analyzers.Tests.Exceptions;

public class PTK303Tests : RuleTests<PTK303_ParseInTryAnalyzer, PTK303_ParseInTryCodeFix>
{
    protected override string Positive =>
        """
        class C { int M(string s) { {|PTK303:try|} { return int.Parse(s); } catch { return 0; } } }
        """;

    [Fact]
    public Task Uses_TryParse() => Fix(
        """
        using System;
        class C
        {
            int M(string s)
            {
                // read it
                {|PTK303:try|}
                {
                    return int.Parse(s);
                }
                catch (Exception)
                {
                    return -1;
                }
            }

            void N(string s)
            {
                DateTime d;
                {|PTK303:try|} { d = DateTime.Parse(s); } catch { d = DateTime.MinValue; }
            }
        }
        """,
        """
        using System;
        class C
        {
            int M(string s)
            {
                // read it
                return int.TryParse(s, out var value) ? value : -1;
            }

            void N(string s)
            {
                DateTime d;
                if (!DateTime.TryParse(s, out d)) d = DateTime.MinValue;
            }
        }
        """);

    [Fact]
    public Task Partial_catches_and_other_work() => Check(
        """
        using System;
        class C
        {
            int A(string s) { {|PTK303:try|} { return int.Parse(s); } catch (FormatException) { return 0; } }
            int B(string s) { {|PTK303:try|} { return int.Parse(s); } catch (Exception e) { Console.WriteLine(e); return 0; } }
            long D(string s) { {|PTK303:try|} { return int.Parse(s); } catch { return 0; } }
            int E(string s) { try { Console.WriteLine(); return int.Parse(s); } catch { return 0; } }
            int F(string s) { try { return Parse(s); } catch { return 0; } }
            static int Parse(string s) => 1;
        }
        """);
}
