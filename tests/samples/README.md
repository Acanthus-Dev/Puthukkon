# Samples

Small solutions that the end-to-end tests scan, fix, build and test. They stand on their own: nothing above this folder
is imported.

| Solution | Contents |
|---|---|
| `Legacy472/Legacy472.sln` | .NET Framework 4.7.2 Web API and WPF app with hand-written HTTP, JSON, configuration, ADO.NET and MVVM code |
| `Modern10/Modern10.slnx` | .NET 10 Web API and WPF app with the same older habits copied in |
| `Clean10/Clean10.slnx` | Modern code. Must produce **zero** findings; add code here when a false positive is fixed |

The legacy patterns are deliberate. Do not clean them up. The .NET Framework tests only run on Windows; building works
everywhere.
