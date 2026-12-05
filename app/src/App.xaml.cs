using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;

namespace CamReady;
public partial class App:Application
{
 private Mutex? mutex;
 protected override async void OnStartup(StartupEventArgs e)
 {
  base.OnStartup(e);
  DispatcherUnhandledException+=(_,args)=>{Settings.Log(args.Exception.ToString());MessageBox.Show("CamReady beklenmeyen bir sorunla karşılaştı. Ayrıntı: app/data/camready.log\n\n"+args.Exception.Message,"CamReady",MessageBoxButton.OK,MessageBoxImage.Warning);args.Handled=true;};
  mutex=new Mutex(true,"Local\\CamReady.Portable",out bool first);
  if(!first) {var hwnd=Native.FindWindow(null,"CamReady");if(hwnd!=IntPtr.Zero)Native.PostMessage(hwnd,e.Args.Contains("--quit")?0x8034u:0x8033u,IntPtr.Zero,IntPtr.Zero);Shutdown();return;}
  if(e.Args.Contains("--quit")){Shutdown();return;}
  try
  {
   var controller=new Controller();
   if(e.Args.Contains("--tray-test")) {await TrayVerification.RunAsync(controller);return;}
   if(e.Args.Contains("--self-test")||e.Args.Contains("--layout-test")||e.Args.Contains("--position-test")) {await Verification.RunAsync(controller);return;}
   var export=e.Args.FirstOrDefault(x=>x.StartsWith("--export-ui="));
   await controller.StartAsync(!e.Args.Contains("--no-camera")&&!e.Args.Contains("--ui-review")&&export==null);
   if(export!=null)
   {
    var page=e.Args.FirstOrDefault(x=>x.StartsWith("--page="));if(page!=null)controller.Panel.Navigate(page[7..]);
    await Task.Delay(250);controller.Panel.UpdateLayout();
    var root=(FrameworkElement)controller.Panel.Content;
    var bitmap=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(root);
    var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
    string destination=Path.GetFullPath(export[12..]);Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
    using(var stream=File.Create(destination))encoder.Save(stream);
    await controller.ExitAsync();
   }
  }
  catch(Exception ex) {Settings.Log(ex.ToString());MessageBox.Show(ex.Message,"CamReady başlatılamadı");Shutdown(1);}
 }
 protected override void OnExit(ExitEventArgs e) {mutex?.Dispose();base.OnExit(e);}
}
