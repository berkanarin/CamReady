using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace CamReady;
public enum OverlayCorner { TopLeft, TopRight, BottomLeft, BottomRight }
public sealed class OverlayWindow:Window
{
 private readonly Controller owner;
 private readonly Grid surface=new();
 private readonly CameraView image=new();
 private readonly TextBlock placeholder=new() { Text="CamReady\nKamera bekleniyor",TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.White,FontSize=15,Margin=new Thickness(20) };
 private Point dragStart;
 private double initialWidth;
 private bool resizing;
 private bool hovered;
 private readonly DispatcherTimer hoverTimer=new(){Interval=TimeSpan.FromMilliseconds(100)};
 public OverlayWindow(Controller controller)
 {
  owner=controller;
  Title="CamReady · Kamera"; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize; AllowsTransparency=true; Background=Brushes.Transparent; ShowInTaskbar=false; ShowActivated=false;
  surface.Background=Brushes.Transparent;
  surface.Children.Add(image);surface.Children.Add(placeholder);Content=surface;
  SourceInitialized+=(_,_)=>Apply();
  SizeChanged+=(_,_)=>UpdateClip();
  MouseLeftButtonDown+=(_,e)=>
  {
   if(owner.Settings.Locked)return;
   if(e.ClickCount==2) {owner.ShowPanel();return;}
   var p=e.GetPosition(this);
   if((Keyboard.Modifiers&ModifierKeys.Control)!=0||p.X>ActualWidth-36&&p.Y>ActualHeight-36) {resizing=true;dragStart=PointToScreen(p);initialWidth=Width;CaptureMouse();}
   else { try {DragMove();owner.Settings.Left=Left;owner.Settings.Top=Top;owner.SaveSoon();}catch{} }
  };
  MouseMove+=(_,e)=>
  {
   if(resizing) {var p=PointToScreen(e.GetPosition(this));double scale=VisualTreeHelper.GetDpi(this).DpiScaleX;owner.Settings.Width=Math.Clamp(initialWidth+(p.X-dragStart.X)/scale,140,900);Apply();owner.Notify();}
   else {var p=e.GetPosition(this);Cursor=!owner.Settings.Locked&&((Keyboard.Modifiers&ModifierKeys.Control)!=0||p.X>ActualWidth-36&&p.Y>ActualHeight-36)?Cursors.SizeNWSE:Cursors.SizeAll;}
  };
  MouseLeftButtonUp+=(_,_)=>{if(resizing){resizing=false;ReleaseMouseCapture();owner.SaveSoon();}};
  MouseWheel+=(_,e)=>{if(owner.Settings.Locked)return;owner.Settings.Width=Math.Clamp(owner.Settings.Width+(e.Delta>0?20:-20),140,900);owner.Apply();};
  MouseRightButtonUp+=(_,_)=>{var menu=owner.BuildWpfMenu();menu.PlacementTarget=surface;menu.IsOpen=true;};
  Closing+=(_,e)=>{if(!owner.Exiting){e.Cancel=true;if(owner.Visible)owner.ToggleVisible();}};
  hoverTimer.Tick+=(_,_)=>UpdateHover();Loaded+=(_,_)=>hoverTimer.Start();Closed+=(_,_)=>hoverTimer.Stop();
 }
 public void SetFrame(BitmapSource? frame) {image.SetFrame(frame);placeholder.Visibility=frame==null?Visibility.Visible:Visibility.Collapsed;}
 internal BitmapSource RenderProbe()
 {
  UpdateLayout();
  Settings.Log($"Layout: window={ActualWidth}x{ActualHeight}; surface={surface.ActualWidth}x{surface.ActualHeight}; image={image.ActualWidth}x{image.ActualHeight}; desired={image.DesiredSize}; offset={VisualTreeHelper.GetOffset(image)}");
  var bitmap=new RenderTargetBitmap((int)Math.Ceiling(Width),(int)Math.Ceiling(Height),96,96,PixelFormats.Pbgra32);bitmap.Render(surface);return bitmap;
 }
 public void SetPlaceholder(string text) {placeholder.Text=text;}
 public void Apply()
 {
  var s=owner.Settings;
  Width=s.Width; Height=s.Width/Ratio(s);
  Topmost=s.Topmost;BeginAnimation(OpacityProperty,null);Opacity=s.Opacity;
  image.Configure(s);
  UpdateClip();
  UpdateHover(true);
  if(IsLoaded) {Native.ClickThrough(this,s.Locked);owner.SetAffinity(this,s.Private);}
 }
 private void UpdateHover(bool force=false)
 {
  bool inside=false;
  if(IsVisible&&owner.Settings.HoverFade)
  {
   var cursor=System.Windows.Forms.Cursor.Position;
   var p=PointFromScreen(new Point(cursor.X,cursor.Y));
   inside=surface.Clip?.FillContains(p)==true;
  }
  if(force||inside!=hovered)
  {
   hovered=inside;
   double target=owner.Settings.Opacity*(inside?owner.Settings.HoverOpacity:1);
   BeginAnimation(OpacityProperty,new DoubleAnimation(target,TimeSpan.FromMilliseconds(160)));
  }
 }
 public static double Ratio(Settings s)=>s.Shape=="Yuvarlak"||s.Shape=="Yuvarlatılmış kare"?1:s.Ratio switch {"4:3"=>4.0/3,"9:16"=>9.0/16,"1:1"=>1,_=>16.0/9};
 private void UpdateClip()
 {
  double w=Width,h=Height;if(double.IsNaN(w)||double.IsNaN(h))return;
  double r=owner.Settings.Shape=="Yuvarlak"?w/2:owner.Settings.Shape=="Dikdörtgen"?0:Math.Min(owner.Settings.Radius,Math.Min(w,h)/2);
  surface.Clip=new RectangleGeometry(new Rect(0,0,w,h),r,r);
 }
 public void Place(OverlayCorner corner)
 {
  var screen=System.Windows.Forms.Screen.FromHandle(Native.Handle(this));var area=screen.WorkingArea;var dpi=VisualTreeHelper.GetDpi(this);
  double x=area.Left/dpi.DpiScaleX,y=area.Top/dpi.DpiScaleY,w=area.Width/dpi.DpiScaleX,h=area.Height/dpi.DpiScaleY;
  bool left=corner is OverlayCorner.TopLeft or OverlayCorner.BottomLeft;
  bool top=corner is OverlayCorner.TopLeft or OverlayCorner.TopRight;
  Left=left?x+28:x+w-Width-28;Top=top?y+28:y+h-Height-28;
  owner.Settings.Left=Left;owner.Settings.Top=Top;owner.SaveSoon();
 }
 public void RestorePosition()
 {
  Left=owner.Settings.Left;Top=owner.Settings.Top;
  var rect=new Rect(Left,Top,Width,Height);
  bool visible=false;
  foreach(var screen in System.Windows.Forms.Screen.AllScreens)
  {
   var dpi=VisualTreeHelper.GetDpi(this);var a=screen.WorkingArea;
   if(rect.IntersectsWith(new Rect(a.Left/dpi.DpiScaleX,a.Top/dpi.DpiScaleY,a.Width/dpi.DpiScaleX,a.Height/dpi.DpiScaleY)))visible=true;
  }
  if(!visible)Place(OverlayCorner.BottomRight);
 }
}
