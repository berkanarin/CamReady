using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CamReady;
public partial class MainWindow:Window
{
 private readonly Controller controller;
 private bool syncing=true;
 private readonly Dictionary<string,TextBox> hotkeyBoxes=new();
 public MainWindow(Controller c)
 {
  controller=c;InitializeComponent();
  BrandIcon.Source=new BitmapImage(new Uri(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory,"..","assets","camready.png"))));
  foreach(var pair in c.Settings.Hotkeys) {HotkeyFields.Children.Add(new TextBlock{Text=pair.Key});var box=new TextBox{Text=pair.Value,MinWidth=340};System.Windows.Automation.AutomationProperties.SetName(box,pair.Key+" kısayolu");hotkeyBoxes[pair.Key]=box;HotkeyFields.Children.Add(box);}
  c.Changed+=()=>{UpdateSettings();UpdateStatus();};
  Closing+=(_,e)=>{if(!c.Exiting){e.Cancel=true;Hide();}};
  StateChanged+=(_,_)=>{if(WindowState==WindowState.Minimized)Hide();};
  UpdateSettings();syncing=false;Navigate("0");
 }
 public void UpdateSettings()
 {
  bool old=syncing;syncing=true;var s=controller.Settings;
  Select(ShapeCombo,s.Shape);Select(RatioCombo,s.Ratio);AccessCombo.SelectedIndex=s.Shared?0:1;
  SizeSlider.Value=s.Width;OpacitySlider.Value=s.Opacity*100;ZoomSlider.Value=s.Zoom;RadiusSlider.Value=s.Radius;PanXSlider.Value=s.PanX;PanYSlider.Value=s.PanY;FitCheck.IsChecked=s.Fit;HoverCheck.IsChecked=s.HoverFade;HoverSlider.Value=s.HoverOpacity*100;HoverSlider.IsEnabled=s.HoverFade;
  PrivateCheck.IsChecked=s.Private;LockCheck.IsChecked=s.Locked;MirrorCheck.IsChecked=s.Mirror;TopCheck.IsChecked=s.Topmost;BorderCheck.IsChecked=s.Border;FreezeCheck.IsChecked=controller.Camera.Frozen;
  FpsCombo.SelectedIndex=s.Fps==15?1:0;
  SizeText.Text=$"{s.Width:0} × {s.Width/OverlayWindow.Ratio(s):0}";OpacityText.Text=$"%{s.Opacity*100:0}";ZoomText.Text=$"{s.Zoom:0.0}×";
  PreviewSizeText.Text=$"{s.Shape} · {s.Width:0} × {s.Width/OverlayWindow.Ratio(s):0}";HoverValueText.Text=$"%{s.HoverOpacity*100:0}";
  bool square=s.Shape=="Yuvarlak"||s.Shape=="Yuvarlatılmış kare";RatioCombo.IsEnabled=!square;RadiusSlider.IsEnabled=s.Shape.StartsWith("Yuvarlatılmış");
  PrivacyText.Text=s.Private?"Windows yakalamadan hariç tutma etkin. CamReady’yi yalnızca sen göreceksin; toplantı önizlemesiyle doğrula.":"Kamera penceren tam ekran paylaşımına dahil edilir.";
  VisibilityButton.Content=controller.Visible?"Kamerayı gizle":"Kamerayı göster";
  PreviewImage.Configure(s);double previewRatio=OverlayWindow.Ratio(s);PreviewImage.Width=Math.Min(280,160*previewRatio);PreviewImage.Height=PreviewImage.Width/previewRatio;
  FooterText.Text=(controller.Visible?"Görünür":"Gizli")+"  ·  "+(s.Private?"Yayından hariç":"Paylaşıma dahil")+(s.Locked?"  ·  Kilitli":"")+(controller.Camera.Frozen?"  ·  Donduruldu":"");
  syncing=old;
 }
 public void UpdateStatus()
 {
  StatusText.Text=controller.Status;StatusText.ToolTip=controller.Status;StatusDot.Foreground=new SolidColorBrush((Color)ColorConverter.ConvertFromString(controller.Connected?"#9EE0B5":"#EDC786"));
  CameraPowerButton.Content=controller.Camera.Running?"Kamerayı kapat":"Kamerayı aç";CameraPowerButton.IsEnabled=!controller.Busy;CameraCombo.IsEnabled=!controller.Busy;AccessCombo.IsEnabled=!controller.Busy;
 }
 public void SetPrivacyError(string text){PrivacyText.Text=text;}
 public void SetFrame(BitmapSource? source) {if(!IsVisible&&source!=null)return;PreviewImage.SetFrame(source);PreviewImage.Visibility=source==null?Visibility.Collapsed:Visibility.Visible;PreviewPlaceholder.Visibility=source==null?Visibility.Visible:Visibility.Collapsed;}
 public void SetCameras(List<CameraItem> cameras,CameraItem? selected) {bool old=syncing;syncing=true;CameraCombo.ItemsSource=cameras;CameraCombo.SelectedItem=selected;syncing=old;}
 public void SetHotkeyMessage(string text)=>HotkeyMessage.Text=text;
 private static void Select(ComboBox combo,string value){foreach(ComboBoxItem item in combo.Items)if((string)item.Content==value){combo.SelectedItem=item;return;}}
 private static string Selected(ComboBox combo)=>(combo.SelectedItem as ComboBoxItem)?.Content?.ToString()??"";
 private void Visibility_Click(object s,RoutedEventArgs e)=>controller.ToggleVisible();
 private void Minimize_Click(object s,RoutedEventArgs e)=>Hide();
 private async void Reconnect_Click(object s,RoutedEventArgs e)=>await controller.ConnectAsync();
 private async void Refresh_Click(object s,RoutedEventArgs e)=>await controller.RefreshCamerasAsync();
 private async void Power_Click(object s,RoutedEventArgs e)=>await controller.TogglePowerAsync();
 private async void Exit_Click(object s,RoutedEventArgs e)=>await controller.ExitAsync();
 private async void Camera_Changed(object s,SelectionChangedEventArgs e){if(syncing||CameraCombo.SelectedItem is not CameraItem camera)return;controller.Settings.CameraId=camera.Id;controller.SaveSoon();await controller.ConnectAsync();}
 private async void Access_Changed(object s,SelectionChangedEventArgs e){if(syncing)return;controller.Settings.Shared=AccessCombo.SelectedIndex==0;controller.SaveSoon();await controller.ConnectAsync();}
 private void Shape_Changed(object s,SelectionChangedEventArgs e){if(syncing)return;controller.Settings.Shape=Selected(ShapeCombo);controller.Apply();}
 private void Ratio_Changed(object s,SelectionChangedEventArgs e){if(syncing)return;controller.Settings.Ratio=Selected(RatioCombo);controller.Apply();}
 private void Fps_Changed(object s,SelectionChangedEventArgs e){if(syncing)return;controller.Settings.Fps=FpsCombo.SelectedIndex==1?15:30;controller.Apply();}
 private void Setting_Changed(object s,RoutedEventArgs e){if(syncing)return;var cfg=controller.Settings;cfg.Private=PrivateCheck.IsChecked==true;cfg.Locked=LockCheck.IsChecked==true;cfg.Mirror=MirrorCheck.IsChecked==true;cfg.Topmost=TopCheck.IsChecked==true;cfg.Border=BorderCheck.IsChecked==true;cfg.Fit=FitCheck.IsChecked==true;cfg.HoverFade=HoverCheck.IsChecked==true;controller.Apply();}
 private void Slider_Changed(object s,RoutedPropertyChangedEventArgs<double> e){if(syncing)return;var cfg=controller.Settings;cfg.Width=SizeSlider.Value;cfg.Opacity=OpacitySlider.Value/100;cfg.Zoom=ZoomSlider.Value;cfg.Radius=RadiusSlider.Value;cfg.PanX=PanXSlider.Value;cfg.PanY=PanYSlider.Value;cfg.HoverOpacity=HoverSlider.Value/100;controller.Apply();}
 private void Freeze_Changed(object s,RoutedEventArgs e){if(syncing)return;controller.Camera.Frozen=FreezeCheck.IsChecked==true;controller.Notify();}
 private void Position_Click(object s,RoutedEventArgs e){controller.Overlay.Place((OverlayCorner)((Button)s).Tag);controller.ShowOverlay();}
 private void SaveHotkeys_Click(object s,RoutedEventArgs e){bool ok=controller.UpdateHotkeys(hotkeyBoxes.ToDictionary(p=>p.Key,p=>p.Value.Text.Trim()),out var error);HotkeyMessage.Text=ok?"Kısayollar kaydedildi. Tüm uygulamalarda kullanabilirsin.":error;}
 private void Nav_Checked(object sender,RoutedEventArgs e) {if(CameraPage==null)return;Navigate(((RadioButton)sender).Tag.ToString()??"0");}
 internal void Navigate(string page)
 {
  var panels=new FrameworkElement[]{CameraPage,AppearancePage,WindowPage,PrivacyPage,ShortcutsPage,HelpPage};
  int index=int.TryParse(page,out int n)?Math.Clamp(n,0,panels.Length-1):0;
  for(int i=0;i<panels.Length;i++)panels[i].Visibility=i==index?Visibility.Visible:Visibility.Collapsed;
  string[] titles={"Kamera","Görünüm","Pencere","Ekran paylaşımı","Kısayollar","Yardım"};
  string[] descriptions={"Kaynağını seç ve görüntüyü başlat.","Maskeyi, boyutu ve kadrajı ayarla.","Saydamlığı ve pencere davranışını yönet.","Kamera görüntüsünü kimlerin göreceğini seç.","Sık kullandığın işlemlere tuş ata.","Kamera penceresi ve bağlantı hakkında."};
  PageTitle.Text=titles[index];PageDescription.Text=descriptions[index];
  var navs=new RadioButton[]{CameraNav,AppearanceNav,WindowNav,PrivacyNav,ShortcutsNav,HelpNav};
  if(navs[index].IsChecked!=true)navs[index].IsChecked=true;
  PageScroll.ScrollToTop();
 }
}
