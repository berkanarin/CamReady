using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.MediaProperties;
using Windows.Storage.Streams;

namespace CamReady;
public sealed record CameraItem(string Id,string Name,MediaFrameSourceGroup Group) { public override string ToString()=>Name; }
public sealed class CameraService
{
 private MediaCapture? capture;
 private MediaFrameReader? reader;
 private readonly SemaphoreSlim gate=new(1,1);
 private int processing;
 private long lastFrame;
 private int generation;
 public int Fps { get; set; }=30;
 public bool Frozen { get; set; }
 public bool Running { get; private set; }
 public long Frames { get; private set; }
 public event Action<BitmapSource>? Frame;
 public event Action<string,bool>? Status;
 public static async Task<List<CameraItem>> FindAsync()
 {
  var groups=await MediaFrameSourceGroup.FindAllAsync();
  return groups.Where(g=>g.SourceInfos.Any(s=>s.SourceKind==MediaFrameSourceKind.Color)).Select(g=>new CameraItem(g.Id,g.DisplayName,g)).ToList();
 }
 public async Task StartAsync(CameraItem camera,bool shared)
 {
  await gate.WaitAsync();
  try
  {
   await StopCoreAsync(); Frames=0;
   Status?.Invoke("Kameraya bağlanılıyor…",false);
   capture=new MediaCapture();
   await capture.InitializeAsync(new MediaCaptureInitializationSettings { SourceGroup=camera.Group, SharingMode=shared?MediaCaptureSharingMode.SharedReadOnly:MediaCaptureSharingMode.ExclusiveControl, StreamingCaptureMode=StreamingCaptureMode.Video, MemoryPreference=MediaCaptureMemoryPreference.Cpu });
   capture.Failed+=CaptureFailed;
   var source=capture.FrameSources.Values.Where(s=>s.Info.SourceKind==MediaFrameSourceKind.Color).OrderBy(s=>s.Info.MediaStreamType==MediaStreamType.VideoPreview?0:1).FirstOrDefault();
   if(source==null)throw new InvalidOperationException("Bu aygıtta renkli kamera akışı bulunamadı.");
   var format=source.CurrentFormat?.VideoFormat;
   if(format!=null&&format.Width>960)
    reader=await capture.CreateFrameReaderAsync(source,MediaEncodingSubtypes.Bgra8,new BitmapSize { Width=960,Height=(uint)Math.Max(1,Math.Round(960.0*format.Height/format.Width)) });
   else reader=await capture.CreateFrameReaderAsync(source,MediaEncodingSubtypes.Bgra8);
   reader.AcquisitionMode=MediaFrameReaderAcquisitionMode.Realtime;
   reader.FrameArrived+=Arrived;
   var result=await reader.StartAsync();
   if(result!=MediaFrameReaderStartStatus.Success)throw new InvalidOperationException($"Akış başlatılamadı: {result}");
   Running=true;
   Status?.Invoke(shared?"Bağlı · Ortak kamera erişimi":"Bağlı · Kontrollü kamera erişimi",true);
  }
  catch(Exception ex)
  {
   await StopCoreAsync();
   Settings.Log($"Camera {ex.HResult:X8}: {ex.Message}");
   string help=ex.HResult==unchecked((int)0x80070005)?"Kamera izni kapalı. Windows Ayarları > Gizlilik ve güvenlik > Kamera bölümünü kontrol edin.":"Kamera meşgul, bağlantısı kesilmiş veya bu sürücü ortak erişimi desteklemiyor. Toplantıdaki kamerayı kapatıp yeniden bağlanmayı deneyin. Gerekirse aynı sanal kamera kaynağını iki uygulamada da seçin.";
   Status?.Invoke($"Bağlantı kurulamadı (0x{ex.HResult:X8}). {help}",false);
  }
  finally { gate.Release(); }
 }
 private void CaptureFailed(MediaCapture sender,MediaCaptureFailedEventArgs args)
 {
  Running=false;
  Settings.Log($"Capture failed {args.Code:X8}: {args.Message}");
  Application.Current.Dispatcher.BeginInvoke(()=>Status?.Invoke("Kamera akışı kesildi. Aygıtı kontrol edip Yeniden bağlan düğmesine basın.",false));
 }
 private void Arrived(MediaFrameReader sender,MediaFrameArrivedEventArgs args)
 {
  if(Interlocked.CompareExchange(ref processing,1,0)!=0)return;
  bool queued=false;
  int token=generation;
  try
  {
   using var frame=sender.TryAcquireLatestFrame();
   if(frame==null||Frozen)return;
   long now=Environment.TickCount64;
   if(now-lastFrame<1000/Math.Max(Fps,1))return;
   var original=frame.VideoMediaFrame?.SoftwareBitmap;
   if(original==null)return;
   using var bitmap=SoftwareBitmap.Convert(original,BitmapPixelFormat.Bgra8,BitmapAlphaMode.Premultiplied);
   uint length=checked((uint)(bitmap.PixelWidth*bitmap.PixelHeight*4));
   var buffer=new Windows.Storage.Streams.Buffer(length);
   bitmap.CopyToBuffer(buffer);
   var data=new byte[length];
   using(var dr=DataReader.FromBuffer(buffer)) dr.ReadBytes(data);
   var image=BitmapSource.Create(bitmap.PixelWidth,bitmap.PixelHeight,96,96,PixelFormats.Bgra32,null,data,bitmap.PixelWidth*4);
   image.Freeze(); lastFrame=now;
   var op=Application.Current.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(()=>
   {
    try { if(token==generation) { Frames++; Frame?.Invoke(image); } }
    finally { Interlocked.Exchange(ref processing,0); }
   }));
   queued=true;
   if(op.Status==System.Windows.Threading.DispatcherOperationStatus.Aborted)Interlocked.Exchange(ref processing,0);
  }
  catch(Exception ex) { Settings.Log("Frame: "+ex.Message); }
  finally { if(!queued)Interlocked.Exchange(ref processing,0); }
 }
 public async Task StopAsync() { await gate.WaitAsync();try { await StopCoreAsync(); Status?.Invoke("Kamera kapalı · Yeniden bağlan ile açabilirsiniz",false); } finally {gate.Release();} }
 private async Task StopCoreAsync()
 {
  generation++; Running=false;
  if(reader!=null) { reader.FrameArrived-=Arrived;try {await reader.StopAsync();}catch{} reader.Dispose();reader=null; }
  if(capture!=null) {capture.Failed-=CaptureFailed;capture.Dispose();capture=null;}
 }
}
