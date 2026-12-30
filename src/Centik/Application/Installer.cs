using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Centik;

internal static class Installer
{
    internal static string InstallDirectory=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Centik");
    internal static string ShortcutPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Centik.lnk");
    private const string UninstallKey=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Centik";
    public static void Run(string[] args)
    {
        bool silent=args.Contains("--silent");
        if(silent)
        {
            try {Install();if(args.Contains("--launch"))Launch();}
            catch(Exception ex) {File.WriteAllText(Path.Combine(Path.GetDirectoryName(Environment.ProcessPath)!,"install-error.txt"),ex.ToString());Environment.ExitCode=1;}
            return;
        }
        var application=new Application();application.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("/Centik;component/Theme.xaml",UriKind.Relative)});
        var window=new Window{Title="Çentik Kurulumu",Width=560,Height=440,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=UI.Brush("#141312"),Foreground=UI.Ink};
        window.Icon=System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Assets/island.ico"));window.SourceInitialized+=(_,_)=>Native.DarkTitleBar(window);
        var panel=new StackPanel{Margin=new(36)};panel.Children.Add(UI.T("Çentik",36,UI.Accent));panel.Children.Add(UI.T("Ekranında yaşayan küçük bot ve yan dok.",15,UI.Muted));
        panel.Children.Add(new Border{Height=26});panel.Children.Add(UI.Wrap("Görev geri sayımı, saat, pil, su hatırlatıcısı, notlar, pano ve kısayol dosyaları; hepsi botun bir tık ötesinde.\n\nYalnızca bu Windows kullanıcısı için kurulur, yönetici izni gerekmez. Windows ile başlatma varsayılan olarak kapalıdır.",14));
        var state=UI.Wrap("Konum: "+InstallDirectory,11,UI.Muted);state.Margin=new(0,20,0,12);panel.Children.Add(state);
        var launch=new CheckBox{Content="Kurulumdan sonra Çentik'i aç",IsChecked=true,Foreground=UI.Ink};panel.Children.Add(launch);
        var button=UI.Button("Çentik'i kur",()=>{},true);button.Margin=new(0,14,0,0);button.HorizontalAlignment=HorizontalAlignment.Left;button.Click+=(_,_)=>
        {
            button.IsEnabled=false;
            try {Install();if(launch.IsChecked==true)Launch();window.Close();}
            catch(Exception ex) {state.Text="Kurulum başarısız: "+ex.Message;button.IsEnabled=true;}
        };panel.Children.Add(button);window.Content=panel;application.Run(window);
    }
    private static void Launch()=>Process.Start(new ProcessStartInfo(Path.Combine(InstallDirectory,"Centik.exe")){UseShellExecute=true});
    internal static void Install()
    {
        var target=Path.GetFullPath(InstallDirectory);var expected=Path.GetFullPath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Centik"));
        if(!string.Equals(target,expected,StringComparison.OrdinalIgnoreCase))throw new IOException("Geçersiz kurulum konumu.");
        foreach(var process in Process.GetProcessesByName("Centik"))
        {
            using(process)
            {
                try {if(string.Equals(process.MainModule?.FileName,Path.Combine(target,"Centik.exe"),StringComparison.OrdinalIgnoreCase))throw new IOException("Güncellemeden önce Çentik'i sistem tepsisinden kapatın.");}
                catch(System.ComponentModel.Win32Exception) { }
            }
        }
        Directory.CreateDirectory(target);
        string source=Environment.ProcessPath!;string executable=Path.Combine(target,"Centik.exe");
        if(!Path.GetFileName(source).StartsWith("Centik",StringComparison.OrdinalIgnoreCase))throw new IOException("Uygulamayı kurmak için Centik-win-x64-Setup.exe dosyasını kullanın.");
        if(!string.Equals(source,executable,StringComparison.OrdinalIgnoreCase))
        {
            File.Copy(source,executable+".new",true);File.Move(executable+".new",executable,true);
        }
        File.WriteAllText(Path.Combine(target,"Uninstall.ps1"),Uninstaller,new System.Text.UTF8Encoding(true));
        foreach(var name in new[]{"LICENSE","DOTNET-LICENSE.txt","DOTNET-ThirdPartyNotices.txt"})
        {
            using var license=typeof(Installer).Assembly.GetManifestResourceStream("Centik."+name);
            if(license!=null){using var reader=new StreamReader(license);File.WriteAllText(Path.Combine(target,name),reader.ReadToEnd());}
        }
        object? shell=null,shortcut=null;
        try
        {
            var type=Type.GetTypeFromProgID("WScript.Shell") ?? throw new IOException("Windows kısayol hizmeti kullanılamıyor.");
            shell=Activator.CreateInstance(type);dynamic dynamicShell=shell!;shortcut=dynamicShell.CreateShortcut(ShortcutPath);dynamic link=shortcut;
            link.TargetPath=executable;link.WorkingDirectory=target;link.Description="Çentik: bot ve yan dok";link.IconLocation=executable+",0";link.Save();
        }
        finally {if(shortcut!=null)Marshal.FinalReleaseComObject(shortcut);if(shell!=null)Marshal.FinalReleaseComObject(shell);}
        using var key=Registry.CurrentUser.CreateSubKey(UninstallKey);
        key.SetValue("DisplayName","Çentik");key.SetValue("DisplayVersion",typeof(App).Assembly.GetName().Version!.ToString(3));key.SetValue("Publisher","Çentik");key.SetValue("InstallLocation",target);key.SetValue("DisplayIcon",executable);
        key.SetValue("UninstallString","powershell.exe -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File \""+Path.Combine(target,"Uninstall.ps1")+"\"");
        key.SetValue("QuietUninstallString","powershell.exe -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File \""+Path.Combine(target,"Uninstall.ps1")+"\" -Quiet");
        key.SetValue("NoModify",1,RegistryValueKind.DWord);key.SetValue("NoRepair",1,RegistryValueKind.DWord);key.SetValue("EstimatedSize",(int)(new FileInfo(executable).Length/1024),RegistryValueKind.DWord);
        // On update, retain autostart preference while updating a prior executable path to the installed copy.
        using var startup=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true);
        if(startup?.GetValue("Centik")!=null)startup!.SetValue("Centik","\""+executable+"\" --background");
    }
    private const string Uninstaller="""
param([switch]$Quiet)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$islandTarget = [IO.Path]::GetFullPath((Join-Path $env:LOCALAPPDATA 'Programs\Centik'))
$scriptFolder = [IO.Path]::GetFullPath($PSScriptRoot)
if ($scriptFolder -ne $islandTarget) { throw 'Invalid uninstaller location.' }
if (-not $Quiet) {
    $answer = [Windows.Forms.MessageBox]::Show('Çentik kaldırılsın mı? Kişisel tercihleriniz saklanır.', 'Çentik', 'YesNo', 'Question')
    if ($answer -ne 'Yes') { exit 0 }
}
Get-Process -Name Centik -ErrorAction SilentlyContinue | ForEach-Object {
    if ($_.Path -and (Join-Path $islandTarget 'Centik.exe') -eq [IO.Path]::GetFullPath($_.Path)) { Stop-Process -Id $_.Id -Force }
}
Start-Sleep -Milliseconds 700
$startupKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
foreach ($valueName in @('Centik')) {
    $startupValue = (Get-ItemProperty -LiteralPath $startupKey -Name $valueName -ErrorAction SilentlyContinue).$valueName
    if ($startupValue -and $startupValue.Contains($islandTarget)) { Remove-ItemProperty -LiteralPath $startupKey -Name $valueName }
}
$shortcutFile = Join-Path ([Environment]::GetFolderPath('Programs')) 'Centik.lnk'
if (Test-Path -LiteralPath $shortcutFile) { Remove-Item -LiteralPath $shortcutFile -Force }
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Centik'
if (Test-Path -LiteralPath $uninstallKey) { Remove-Item -LiteralPath $uninstallKey -Force }
# Only the exact dedicated application directory may be removed. Preferences live elsewhere.
if ($islandTarget -ne [IO.Path]::GetFullPath((Join-Path $env:LOCALAPPDATA 'Programs\Centik'))) { throw 'Invalid removal location.' }
Remove-Item -LiteralPath $islandTarget -Recurse -Force
if (-not $Quiet) { [Windows.Forms.MessageBox]::Show('Çentik kaldırıldı.','Çentik') | Out-Null }
""";
}
