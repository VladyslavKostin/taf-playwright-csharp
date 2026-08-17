// Cross-platform, PowerShell-free stand-in for the generated playwright.ps1 script.
// The official install path (`pwsh bin/.../playwright.ps1 install`) requires PowerShell,
// which isn't guaranteed on macOS/Linux dev machines or CI images. Calling
// Microsoft.Playwright.Program.Main directly, from a plain console app that already has
// a .NET host/runtimeconfig, works everywhere `dotnet run` works.
//
// Usage: dotnet run --project tools/Taf.Playwright.CSharp.BrowserInstaller -- install --with-deps

var playwrightArgs = args.Length > 0 ? args : ["install", "--with-deps"];
return Microsoft.Playwright.Program.Main(playwrightArgs);
