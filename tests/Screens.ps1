$s=(Get-Content Orion.cs -Raw).Replace('Local\Orion.LocalRecorder.HUD','Local\Orion.Isolated.Nav').Replace('F.Application.Run(loop);','var alarm=new F.Timer{Interval=600};alarm.Tick+=delegate{alarm.Stop();sw.Start();menu.Items[0].PerformClick();};alarm.Start();F.Application.Run(loop);').Replace('void Wake(int i)','public static System.Diagnostics.Stopwatch sw=new System.Diagnostics.Stopwatch();void Wake(int i)').Replace('var w=new Orion();if(command','var w=new Orion();w.pref=w.testDir;Directory.CreateDirectory(w.pref);w.fx=false;w.effects=w.transitions=true;w.light=false;w.ContentRendered+=async delegate{await w.CheckNav();};if(command').Replace('ClearHeader();LostActivation();','ClearHeader();')
Set-Content NavOrion.cs $s -Encoding utf8
(Get-Content ui.cmd -Raw).Replace('/main:UiTest','/main:OrionBoot').Replace('UiTest.exe UiTest.cs Orion.cs','Screens.exe Screens.cs NavOrion.cs')|Set-Content Nav.cmd -Encoding ascii
.\Nav.cmd;if(!$LASTEXITCODE){.\Screens.exe --tray}

if($LASTEXITCODE){throw 'navigation'}
# Simulate an opted-in cold tray launch without touching a user's preferences or network.
$s=$s.Replace('menu.Items[0].PerformClick();','Wake(6);').Replace('w.SetupFeed();app.Run();','w.SaveFeed(w.repo,1,0);w.queryFeed=x=>null;w.SetupFeed();w.schedule.Interval=TimeSpan.FromMilliseconds(100);w.ColdTest();app.Run();')
Set-Content NavOrion.cs $s -Encoding utf8
.\Nav.cmd;if($LASTEXITCODE){throw 'cold build'}
.\Screens.exe --tray
if($LASTEXITCODE){throw 'cold tray'}
