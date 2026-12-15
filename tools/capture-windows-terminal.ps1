param(
    [string] $OutputPath,
    [ValidateRange(1, 2)] [int] $Demo = 2,
    [switch] $Motion,
    [switch] $About,
    [string] $PackageReference
)

$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'This visual check requires Windows Terminal on Windows.' }
$root = Split-Path $PSScriptRoot -Parent
$app = Join-Path $root 'src/MoaidHathot/bin/Release/net10.0/MoaidHathot.dll'
if (-not (Test-Path $app)) { throw 'Build the Release configuration first.' }
if (-not $OutputPath) {
    $name = if ($About) { 'windows-terminal-profile.png' }
        elseif ($Demo -eq 1) { 'windows-terminal.png' } else { 'windows-terminal-demo2.png' }
    $OutputPath = Join-Path $root "artifacts/preview/$name"
}
[IO.Directory]::CreateDirectory((Split-Path $OutputPath -Parent)) | Out-Null
$title = 'Moaid local preview ' + [Guid]::NewGuid().ToString('N').Substring(0, 8)

Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class CardWindowCapture {
    public delegate bool EnumProc(IntPtr window, IntPtr parameter);
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc callback, IntPtr parameter);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr window, StringBuilder text, int length);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr window, IntPtr dc, uint flags);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window, uint message, IntPtr wparam, IntPtr lparam);
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
    public static IntPtr Find(string title) {
        IntPtr found = IntPtr.Zero;
        EnumWindows((window, parameter) => {
            var text = new StringBuilder(512);
            GetWindowText(window, text, text.Capacity);
            if (text.ToString().Contains(title)) { found = window; return false; }
            return true;
        }, IntPtr.Zero);
        return found;
    }
}
'@

[CardWindowCapture]::SetProcessDpiAwarenessContext([IntPtr]::new(-4)) | Out-Null
$dotnet = (Get-Command dotnet).Source
$motionOption = if ($Motion) { '' } else { '--no-motion' }
$aboutOption = if ($About) { '--about' } else { '' }
$launch = if ($PackageReference) {
    "`"$dotnet`" tool exec --source `"$(Join-Path $root 'artifacts/packages')`" `"$PackageReference`" --"
} else { "`"$dotnet`" `"$app`"" }
$originalWindow = [CardWindowCapture]::GetForegroundWindow()
$arguments = "-w new --pos 80,80 --size 120,40 new-tab --title `"$title`" --suppressApplicationTitle -d `"$root`" $launch --demo $Demo $motionOption $aboutOption --duration 10"
Start-Process wt.exe -ArgumentList $arguments | Out-Null
$watch = [Diagnostics.Stopwatch]::StartNew()
$window = [IntPtr]::Zero
while ($window -eq [IntPtr]::Zero -and $watch.Elapsed.TotalSeconds -lt 7) {
    Start-Sleep -Milliseconds 100
    $window = [CardWindowCapture]::Find($title)
}
if ($window -eq [IntPtr]::Zero) { throw 'The preview window did not appear.' }
if ($originalWindow -ne [IntPtr]::Zero) {
    [CardWindowCapture]::SetForegroundWindow($originalWindow) | Out-Null
}

try {
    Start-Sleep -Milliseconds 1200
    $rect = [CardWindowCapture+Rect]::new()
    [CardWindowCapture]::GetWindowRect($window, [ref] $rect) | Out-Null
    $bitmap = [Drawing.Bitmap]::new($rect.Right - $rect.Left, $rect.Bottom - $rect.Top)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    try {
        $dc = $graphics.GetHdc()
        try { $captured = [CardWindowCapture]::PrintWindow($window, $dc, 2) }
        finally { $graphics.ReleaseHdc($dc) }
        if (-not $captured) { throw 'Windows could not capture the preview window.' }
        $bitmap.Save($OutputPath, [Drawing.Imaging.ImageFormat]::Png)
        Write-Host "Captured the actual Windows Terminal window: $OutputPath"
    }
    finally { $graphics.Dispose(); $bitmap.Dispose() }
    # Let --duration end the app, exercising normal terminal cleanup as well.
    Start-Sleep -Milliseconds ([Math]::Max(0, 11000 - [int]$watch.ElapsedMilliseconds))
}
finally {
    # Only the uniquely titled preview window created above can be closed here.
    if ([CardWindowCapture]::Find($title) -ne [IntPtr]::Zero) {
        [CardWindowCapture]::PostMessage($window, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
    }
}
