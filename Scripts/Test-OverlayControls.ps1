$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('WindowsLive.OverlayControls.' + [Guid]::NewGuid().ToString('N'))
$helperRoot = Join-Path $testRoot 'Helper'
New-Item -ItemType Directory -Path $helperRoot -Force | Out-Null
@'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0-windows</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><AssemblyName>WindowsLive</AssemblyName></PropertyGroup></Project>
'@ | Set-Content (Join-Path $helperRoot 'Helper.csproj')
@'
if (AppContext.BaseDirectory.Contains("broken")) return 17;
await Task.Delay(650);
using var ready = new EventWaitHandle(true, EventResetMode.ManualReset, $"Local\\WindowsLive_OverlayReady_{Environment.ProcessId}");
await Task.Delay(Timeout.Infinite);
return 0;
'@ | Set-Content (Join-Path $helperRoot 'Program.cs')
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
dotnet build (Join-Path $helperRoot 'Helper.csproj') -c Release -p:NuGetAudit=false --disable-build-servers --nologo
if ($LASTEXITCODE -ne 0) { throw 'Could not build the isolated overlay helper.' }
Copy-Item (Join-Path $projectRoot 'Models/OverlayProcessController.cs') $testRoot
@'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0-windows</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><DefaultItemExcludes>$(DefaultItemExcludes);Helper/**</DefaultItemExcludes></PropertyGroup></Project>
'@ | Set-Content (Join-Path $testRoot 'Controls.csproj')
@'
using System.Diagnostics;
using WindowsLive.Models;

int checks = 0;
void Check(bool condition, string message) { if (!condition) throw new Exception(message); Console.WriteLine("PASS: " + message); checks++; }
string source = Path.Combine(AppContext.BaseDirectory,"..","..","..","Helper","bin","Release","net10.0-windows");
string target = Path.Combine(AppContext.BaseDirectory,"owned");
string unrelated = Path.Combine(AppContext.BaseDirectory,"unrelated");
string broken = Path.Combine(AppContext.BaseDirectory,"broken");
foreach (string directory in new[] {target,unrelated,broken})
{
    Directory.CreateDirectory(directory);
    foreach (string file in Directory.GetFiles(source)) File.Copy(file,Path.Combine(directory,Path.GetFileName(file)),true);
}
var controller = new OverlayProcessController(Path.Combine(target,"WindowsLive.exe"));
using var other = Process.Start(Path.Combine(unrelated,"WindowsLive.exe"))!;
try
{
    var stopped = await controller.GetStatusAsync();
    Check(stopped.ExecutableExists && stopped.ProcessId == null,"Same-named unrelated process is not reported as this overlay");
    var watch = Stopwatch.StartNew();
    var started = await controller.StartAsync();
    Check(started.IsReady && watch.ElapsedMilliseconds >= 500,"Start waits for actual readiness instead of a fixed short delay");
    var again = await controller.StartAsync();
    Check(again.ProcessId == started.ProcessId,"Repeated Start does not create a duplicate notch");
    var concurrent = await Task.WhenAll(controller.StartAsync(),controller.StartAsync());
    Check(concurrent.All(s=>s.ProcessId==started.ProcessId),"Concurrent commands are serialized");
    var restarted = await controller.RestartAsync();
    Check(restarted.IsReady && restarted.ProcessId != started.ProcessId,"Restart waits for the old process to exit and a new ready process");
    Check(!other.HasExited,"Restart preserves an unrelated copy with the same process name");
    Check((await controller.StopAsync()).ProcessId == null,"Stop confirms the owned overlay has exited");
    Check(!other.HasExited,"Stop preserves the unrelated process");
    Check((await controller.StopAsync()).ProcessId == null,"Repeated Stop succeeds when already stopped");
    try { await new OverlayProcessController(Path.Combine(target,"missing.exe")).StartAsync(); throw new Exception("Missing executable was accepted"); }
    catch(FileNotFoundException) { Check(true,"Missing executable produces an actionable error"); }
    try { await new OverlayProcessController(Path.Combine(broken,"WindowsLive.exe")).StartAsync(); throw new Exception("Crashed process was accepted"); }
    catch(InvalidOperationException) { Check(true,"Startup crash is detected rather than reported as Running"); }
    Console.WriteLine($"{checks} overlay controls checks passed using isolated helpers; the installed notch was untouched.");
}
finally
{
    await controller.StopAsync();
    if(!other.HasExited) {other.Kill(); await other.WaitForExitAsync();}
}
'@ | Set-Content (Join-Path $testRoot 'Program.cs')
dotnet run --project (Join-Path $testRoot 'Controls.csproj') -c Release -p:NuGetAudit=false --disable-build-servers
if ($LASTEXITCODE -ne 0) { throw 'Overlay controls checks failed.' }
