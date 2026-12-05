using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CamReady;
internal static class Verification
{
 internal static async Task RunAsync(Controller c)
 {
  var original=JsonSerializer.Serialize(c.Settings);
  var results=new List<object>();
  void Check(string name,bool passed,string detail="")=>results.Add(new{name,passed,detail});
  try
  {
   c.Settings.HoverFade=false;
   await c.StartAsync(false);
   Check("Panel and overlay initialized",c.Panel.IsVisible&&c.Overlay.IsVisible);
   string[] pageNames={"Camera","Appearance","Window","Privacy","Shortcuts","Help"};
   for(int i=0;i<pageNames.Length;i++)
   {
    c.Panel.Navigate(i.ToString());
    var page=(FrameworkElement)c.Panel.FindName(pageNames[i]+"Page");var nav=(System.Windows.Controls.RadioButton)c.Panel.FindName(pageNames[i]+"Nav");
    Check("Settings navigation "+pageNames[i],page.Visibility==Visibility.Visible&&nav.IsChecked==true);
   }
   c.Panel.Navigate("0");
   foreach(var position in new[]{(Name:"PositionTopLeft",Left:true,Top:true),(Name:"PositionTopRight",Left:false,Top:true),(Name:"PositionBottomLeft",Left:true,Top:false),(Name:"PositionBottomRight",Left:false,Top:false)})
   {
    var area=System.Windows.Forms.Screen.FromHandle(Native.Handle(c.Overlay)).WorkingArea;
    var dpi=VisualTreeHelper.GetDpi(c.Overlay);
    double expectedX=position.Left?area.Left/dpi.DpiScaleX+28:area.Right/dpi.DpiScaleX-c.Overlay.Width-28;
    double expectedY=position.Top?area.Top/dpi.DpiScaleY+28:area.Bottom/dpi.DpiScaleY-c.Overlay.Height-28;
    var button=(System.Windows.Controls.Button)c.Panel.FindName(position.Name);
    button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent,button));
    await Task.Delay(80);
    Check("Quick position "+button.Content,Math.Abs(c.Overlay.Left-expectedX)<1&&Math.Abs(c.Overlay.Top-expectedY)<1,$"actual={c.Overlay.Left:0.##},{c.Overlay.Top:0.##}; expected={expectedX:0.##},{expectedY:0.##}");
   }
   if(Environment.GetCommandLineArgs().Contains("--position-test"))return;
   foreach(var shape in new[]{"Yuvarlak","Yuvarlatılmış kare","Yuvarlatılmış dikdörtgen","Dikdörtgen"})
   {
    c.Settings.Shape=shape;c.Settings.Ratio="16:9";c.Settings.Width=320;c.Apply();
    double ratio=OverlayWindow.Ratio(c.Settings);
    Check("Shape: "+shape,Math.Abs(c.Overlay.Height-320/ratio)<.01&&c.Overlay.WindowStyle==WindowStyle.None);
   }
   c.Settings.Opacity=.55;c.Apply();Check("Opacity",Math.Abs(c.Overlay.Opacity-.55)<.001);
   c.Settings.Private=true;c.Apply();
   Check("Capture exclusion enabled",Native.GetWindowDisplayAffinity(Native.Handle(c.Overlay),out uint affinity)&&affinity==0x11,$"affinity={affinity}");
   c.Settings.Private=false;c.Apply();
   Check("Capture exclusion disabled",Native.GetWindowDisplayAffinity(Native.Handle(c.Overlay),out affinity)&&affinity==0);
   Check("Panel always excluded",Native.GetWindowDisplayAffinity(Native.Handle(c.Panel),out affinity)&&affinity==0x11);
   c.Settings.Locked=true;c.Apply();Check("Click-through enabled",(Native.GetWindowLongPtr(Native.Handle(c.Overlay),-20).ToInt64()&0x20)!=0);
   c.Settings.Locked=false;c.Apply();Check("Click-through disabled",(Native.GetWindowLongPtr(Native.Handle(c.Overlay),-20).ToInt64()&0x20)==0);
   c.ToggleVisible();Check("Hide overlay",!c.Overlay.IsVisible);c.ToggleVisible();Check("Restore overlay",c.Overlay.IsVisible);
   var bad=new Dictionary<string,string>(c.Settings.Hotkeys);bad["Panel"]="Ctrl+Alt+L";
   Check("Duplicate shortcuts rejected",!c.UpdateHotkeys(bad,out _));
   Check("Shortcuts registered",c.HotkeyWarning.Length==0,c.HotkeyWarning);
   c.Settings.Shape="Yuvarlak";c.Settings.Width=210;c.Settings.Mirror=true;c.Settings.Opacity=1;c.Settings.Zoom=1;c.Settings.Border=false;c.Apply();
   var pixels=new byte[640*480*4];for(int i=0;i<pixels.Length;i+=4){pixels[i]=220;pixels[i+1]=180;pixels[i+2]=40;pixels[i+3]=255;}
   c.Overlay.SetFrame(BitmapSource.Create(640,480,96,96,PixelFormats.Bgra32,null,pixels,640*4));
   await Task.Delay(100);var rendered=c.Overlay.RenderProbe();
   byte[] output=new byte[rendered.PixelWidth*rendered.PixelHeight*4];rendered.CopyPixels(output,rendered.PixelWidth*4,0);
   int left=(105*rendered.PixelWidth+20)*4,right=(105*rendered.PixelWidth+190)*4;
   Check("Mask fills both sides",output[left]>200&&output[right]>200,$"left BGRA={string.Join(',',output.Skip(left).Take(4))}; right BGRA={string.Join(',',output.Skip(right).Take(4))}");
   var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(rendered));Directory.CreateDirectory(Settings.DataDir);using(var stream=File.Create(Path.Combine(Settings.DataDir,"mask-probe.png")))encoder.Save(stream);
   foreach(var shape in new[]{"Yuvarlak","Yuvarlatılmış kare","Yuvarlatılmış dikdörtgen","Dikdörtgen"})
   foreach(var mirror in new[]{false,true})
   foreach(var ratio in new[]{"16:9","4:3","1:1","9:16"})
   {
    c.Settings.Shape=shape;c.Settings.Mirror=mirror;c.Settings.Ratio=ratio;c.Settings.Width=240;c.Settings.Fit=false;c.Settings.PanX=0;c.Settings.PanY=0;c.Apply();
    var probe=c.Overlay.RenderProbe();byte[] buf=new byte[probe.PixelWidth*probe.PixelHeight*4];probe.CopyPixels(buf,probe.PixelWidth*4,0);
    int l=((probe.PixelHeight/2)*probe.PixelWidth+20)*4,r=((probe.PixelHeight/2)*probe.PixelWidth+probe.PixelWidth-21)*4;
    bool filled=buf[l]>200&&buf[r]>200;
    bool corners=shape=="Dikdörtgen"?buf[3]==255:buf[3]==0;
    Check($"Viewport {shape} {ratio} mirror={mirror}",filled&&corners,$"filled={filled}; cornerAlpha={buf[3]}");
   }
   // A split-color frame verifies mirroring direction, beyond simple coverage.
   for(int y=0;y<480;y++)for(int x=0;x<640;x++){int p=(y*640+x)*4;pixels[p]=(byte)(x<320?240:20);pixels[p+1]=40;pixels[p+2]=(byte)(x<320?20:240);}
   c.Overlay.SetFrame(BitmapSource.Create(640,480,96,96,PixelFormats.Bgra32,null,pixels,640*4));
   c.Settings.Shape="Yuvarlak";c.Settings.Mirror=true;c.Settings.Width=240;c.Apply();var flipped=c.Overlay.RenderProbe();var fb=new byte[240*240*4];flipped.CopyPixels(fb,240*4,0);
   Check("Mirrored image direction",fb[(120*240+50)*4+2]==240&&fb[(120*240+190)*4]==240);
   c.Settings.Mirror=false;c.Apply();flipped=c.Overlay.RenderProbe();flipped.CopyPixels(fb,240*4,0);
   Check("Normal image direction",fb[(120*240+50)*4]==240&&fb[(120*240+190)*4+2]==240);
   if(Environment.GetCommandLineArgs().Contains("--layout-test"))return;
   Check("Camera enumeration",c.Cameras.Count>0,$"{c.Cameras.Count} color source group(s)");
   if(c.Cameras.Count>0)
   {
    c.Settings.Shared=true;await c.ConnectAsync();await Task.Delay(4000);
    Check("Shared camera frames",c.Camera.Frames>0,$"frames={c.Camera.Frames}; {c.Status}");
    if(c.Camera.Frames>0)
    {
     long before=c.Camera.Frames;c.Camera.Frozen=true;await Task.Delay(500);Check("Freeze",c.Camera.Frames<=before+1);c.Camera.Frozen=false;
     var second=new CameraService();string state="";second.Status+=(s,_)=>state=s;
     await second.StartAsync(c.Cameras.First(x=>x.Id==c.Settings.CameraId),true);await Task.Delay(2500);
     Check("Two simultaneous shared readers",second.Frames>0&&c.Camera.Frames>before,$"second frames={second.Frames}; {state}");await second.StopAsync();
     await c.TogglePowerAsync();Check("Camera release",!c.Camera.Running);
    }
   }
  }
  catch(Exception ex){Check("Unexpected exception",false,ex.ToString());}
  finally
  {
   var restored=JsonSerializer.Deserialize<Settings>(original)!;
   foreach(var p in typeof(Settings).GetProperties().Where(p=>p.CanWrite))p.SetValue(c.Settings,p.GetValue(restored));
   Directory.CreateDirectory(Settings.DataDir);
   File.WriteAllText(Path.Combine(Settings.DataDir,"verification.json"),JsonSerializer.Serialize(new{timestamp=DateTimeOffset.Now,os=Environment.OSVersion.ToString(),results},new JsonSerializerOptions{WriteIndented=true}));
   await c.ExitAsync();
  }
 }
}
