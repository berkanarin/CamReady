using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CamReady;
internal static class TrayVerification
{
 internal static async Task RunAsync(Controller c)
 {
  var original=JsonSerializer.Serialize(c.Settings);
  var checks=new List<object>();var samples=new List<TrayProbe>();
  void Check(string name,bool passed,string detail="")=>checks.Add(new{name,passed,detail});
  TrayProbe? first=null,blocked=null;
  bool cameraActive=false;long frames=0;
  try
  {
   int uiThread=Environment.CurrentManagedThreadId;
   await c.StartAsync(false);
   first=await c.ProbeTrayAsync();
   Check("Dedicated tray event loop",first.ThreadId!=uiThread,$"tray thread={first.ThreadId}; UI thread={uiThread}");
   Check("Menu prebuilt",first.ItemCount>0&&first.ReusedItems,$"items={first.ItemCount}");
   bool visible=c.Visible;await c.ClickTrayAsync(TrayCommand.Visibility);await Task.Delay(80);
   Check("Tray command reaches WPF dispatcher",c.Visible!=visible);
   await c.ClickTrayAsync(TrayCommand.Visibility);await Task.Delay(80);
   Check("Tray command restores visibility",c.Visible==visible);
   c.TogglePrivate();var changed=await c.ProbeTrayAsync();
   Check("Menu checkmarks reflect current settings",changed.PrivateChecked==c.Settings.Private);c.TogglePrivate();
   if(c.Cameras.Count>0) {await c.ConnectAsync();await Task.Delay(500);cameraActive=c.Camera.Running;}
   long before=c.Camera.Frames;
   for(int i=0;i<24;i++){samples.Add(await c.ProbeTrayAsync());await Task.Delay(25);}
   frames=c.Camera.Frames-before;
   if(c.Cameras.Count>0)Check("Camera continues during tray activity",cameraActive&&frames>0,$"frames during probes={frames}; {c.Status}");
   Check("Menu objects reused across openings",samples.All(x=>x.ReusedItems));
   var independentProbe=Task.Run(async()=>{await Task.Delay(30);return await c.ProbeTrayAsync();});
   Thread.Sleep(250); // Simulate a busy WPF thread; the tray must stay responsive.
   blocked=await independentProbe;
   Check("Tray responds while WPF is blocked",blocked.QueueMs<150,$"queue={blocked.QueueMs:0.###} ms during 250 ms WPF block");
   Check("Menu state refresh stays small",samples.All(x=>x.RefreshMs<50));
  }
  catch(Exception ex){Check("Unexpected exception",false,ex.ToString());}
  finally
  {
   var restored=JsonSerializer.Deserialize<Settings>(original)!;
   foreach(var p in typeof(Settings).GetProperties().Where(p=>p.CanWrite))p.SetValue(c.Settings,p.GetValue(restored));
   Directory.CreateDirectory(Settings.DataDir);
   var ordered=samples.Select(x=>x.QueueMs).OrderBy(x=>x).ToArray();
   File.WriteAllText(Path.Combine(Settings.DataDir,"tray-verification.json"),JsonSerializer.Serialize(new{
    timestamp=DateTimeOffset.Now,measurement="Tray event queue and menu state refresh, not physical mouse-to-screen latency",cameraActive,frames,
    first,blocked,queueMedianMs=ordered.Length>0?ordered[ordered.Length/2]:0,queueMaxMs=ordered.Length>0?ordered[^1]:0,checks
   },new JsonSerializerOptions{WriteIndented=true}));
   await c.ExitAsync();
  }
 }
}
