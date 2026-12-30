using System;
using System.IO;
using System.Diagnostics;
class OrionTray{
 [STAThread]static void Main(){var dir=AppDomain.CurrentDomain.BaseDirectory;
 if(Process.GetProcessesByName("OrionHUD").Length==0)Process.Start(new ProcessStartInfo(Path.Combine(dir,"OrionHUD.exe"),"--tray"){UseShellExecute=false,WorkingDirectory=dir});}}
