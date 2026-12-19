param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    New-Item -ItemType Directory -Force .\dist | Out-Null
    & .\tools\icon.ps1
    $flags = @("/resource:design\hero\Q.jpg,Q.jpg","/resource:design\hero\W.png,W.png","/resource:design\hero\E.jpg,E.jpg","/resource:design\hero\R.jpg,R.jpg","/resource:src\Panel.xaml,Panel.xaml","/resource:src\Menu.xaml,Menu.xaml","/lib:$framework\WPF","/r:System.Windows.Forms.dll","/r:System.Drawing.dll","/r:Microsoft.CSharp.dll","/r:System.Web.Extensions.dll","/r:System.Xaml.dll","/r:WindowsBase.dll","/r:PresentationCore.dll","/r:PresentationFramework.dll","/resource:design\v2\engineer-master.png,engineer.png","/resource:design\v2\fall.png,fall.png","/resource:design\v2\crutches.png,crutches.png","/resource:design\v2\walk.png,walk.png","/resource:design\v2\daily.png,daily.png","/resource:design\v2\fatigue.png,fatigue.png","/resource:design\v2\phone.png,phone.png","/resource:design\v2\gaming.png,gaming.png","/resource:design\v2\overtime.png,overtime.png","/resource:design\v2\call.png,call.png","/resource:design\v2\leave.png,leave.png","/resource:design\v2\breaks.png,breaks.png")
    & "$framework\csc.exe" /nologo /optimize+ /codepage:65001 /target:winexe /win32icon:dist\pet.ico @flags /out:.\dist\CripBroPet.exe src\Hero.cs src\HeroArt.cs src\Poison.cs src\Panel.cs src\Install.cs src\Update.cs src\Desktop.cs src\DesktopDialog.cs src\BreakArt.cs src\CompanyCall.cs src\CallArt.cs src\Ringtone.cs src\RingDialog.cs src\Devices.cs src\Fatigue.cs src\Routine.cs src\Motion.cs src\Walk.cs src\Pet.cs
    if ($LASTEXITCODE) { throw 'Pet build failed' }
    if ($Test) {
        & "$framework\csc.exe" /nologo /codepage:65001 @flags /main:Check /out:.\dist\PetCheck.exe src\Hero.cs src\HeroArt.cs src\Poison.cs src\Panel.cs src\Install.cs src\Update.cs src\Desktop.cs src\DesktopDialog.cs src\BreakArt.cs src\CompanyCall.cs src\CallArt.cs src\Ringtone.cs src\RingDialog.cs src\Devices.cs src\Fatigue.cs src\Routine.cs src\Motion.cs src\Walk.cs src\Pet.cs tools\Check.cs tools\HeroCheck.cs
        if ($LASTEXITCODE) { throw "Test build failed" }
        & .\dist\PetCheck.exe
        if ($LASTEXITCODE) { throw "Pet test failed" }
    }
} finally { Pop-Location }
