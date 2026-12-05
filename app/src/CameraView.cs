using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CamReady;
// Draw into one fixed viewport. WPF Image's overflow layout clip and a negative
// RenderTransform can otherwise clip different sides of a mirrored fill image.
public sealed class CameraView:FrameworkElement
{
 private BitmapSource? frame;
 private Settings settings=new();
 public void SetFrame(BitmapSource? value) {frame=value;InvalidateVisual();}
 public void Configure(Settings value) {settings=value;InvalidateVisual();}
 protected override void OnRender(DrawingContext dc)
 {
  base.OnRender(dc);
  double w=ActualWidth,h=ActualHeight;if(w<=0||h<=0)return;
  var bounds=new Rect(0,0,w,h);
  double radius=settings.Shape=="Yuvarlak"?Math.Min(w,h)/2:settings.Shape=="Dikdörtgen"?0:Math.Min(settings.Radius,Math.Min(w,h)/2);
  dc.PushClip(new RectangleGeometry(bounds,radius,radius));
  dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(30,30,38)),null,bounds);
  if(frame!=null)
  {
   double scale=(settings.Fit?Math.Min(w/frame.PixelWidth,h/frame.PixelHeight):Math.Max(w/frame.PixelWidth,h/frame.PixelHeight))*settings.Zoom;
   double fw=frame.PixelWidth*scale,fh=frame.PixelHeight*scale;
   double x=(w-fw)/2+settings.PanX*Math.Max(0,fw-w)/2;
   double y=(h-fh)/2+settings.PanY*Math.Max(0,fh-h)/2;
   if(settings.Mirror)dc.PushTransform(new ScaleTransform(-1,1,w/2,h/2));
   dc.DrawImage(frame,new Rect(x,y,fw,fh));
   if(settings.Mirror)dc.Pop();
  }
  if(settings.Border)dc.DrawRoundedRectangle(null,new Pen(new SolidColorBrush(Color.FromRgb(210,190,255)),3),new Rect(1.5,1.5,Math.Max(0,w-3),Math.Max(0,h-3)),Math.Max(0,radius-1.5),Math.Max(0,radius-1.5));
  dc.Pop();
 }
}
