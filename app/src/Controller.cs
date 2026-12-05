using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CamReady;
public sealed class Controller
{
 public Settings Settings {get;}=Settings.Load();
 public CameraService Camera {get;}=new();
 public OverlayWindow Overlay {get;}
 public MainWindow Panel {get;}
 public List<CameraItem> Cameras {get;private set;}=new();
 public bool Visible {get;private set;}=true;
 public string Status {get;private set;}="Kamera kaynakları aranıyor…";
 public bool Connected {get;private set;}
 public string HotkeyWarning {get;private set;}="";
 public bool Exiting {get;private set;}
 public bool Busy {get;private set;}
 private TrayService? tray;
 private readonly DispatcherTimer saveTimer=new(){Interval=TimeSpan.FromMilliseconds(450)};
 private HwndSource? source;
 private readonly Dictionary<int,string> actions=new();
 private readonly Dictionary<string,string> activeHotkeys=new();
 public event Action? Changed;
 public Controller()
 {
  Overlay=new(this);Panel=new(this);
  Camera.Fps=Settings.Fps;
  Camera.Frame+=frame=>{Overlay.SetFrame(frame);Panel.SetFrame(frame);};
  Camera.Status+=(message,connected)=>{Status=message;Connected=connected;Panel.UpdateStatus();Notify();};
  saveTimer.Tick+=(_,_)=>{saveTimer.Stop();Settings.Save();};
 }
 public async Task StartAsync(bool autoCamera=true)
 {
  Panel.Show();source=HwndSource.FromHwnd(Native.Handle(Panel));source.AddHook(Hook);
  if(!Environment.GetCommandLineArgs().Contains("--ui-review"))SetAffinity(Panel,true);
  Native.DarkTitleBar(Panel);
  RegisterInitialHotkeys();
  Overlay.Show();Overlay.Apply();Overlay.RestorePosition();
  await BuildTrayAsync();Notify();
  await RefreshCamerasAsync(autoCamera);
 }
 public void SetAffinity(Window w,bool hidden)
 {
  bool ok=Native.SetWindowDisplayAffinity(Native.Handle(w),hidden?0x11u:0);
  if(!ok) { int error=Marshal.GetLastWin32Error();Settings.Log($"Display affinity {w.Title}: {error}");if(w==Overlay&&hidden)Panel.SetPrivacyError($"Windows gizleme isteğini kabul etmedi (hata {error})."); }
 }
 public async Task RefreshCamerasAsync(bool start=true)
 {
  if(Busy)return; Busy=true;Notify();
  try
  {
   Cameras=await CameraService.FindAsync();
   var selected=Cameras.FirstOrDefault(c=>c.Id==Settings.CameraId)??Cameras.FirstOrDefault();
   Settings.CameraId=selected?.Id??"";Panel.SetCameras(Cameras,selected);
   if(selected==null) {await Camera.StopAsync();Overlay.SetFrame(null);Panel.SetFrame(null);Status="Kamera bulunamadı. Aygıtını bağlayıp Aygıtları yenile düğmesine bas.";Connected=false;Panel.UpdateStatus();}
   else if(start) await Camera.StartAsync(selected,Settings.Shared);
   else {Status="Kamera hazır · Başlatmak için Kamerayı aç düğmesini kullan.";Connected=false;Panel.UpdateStatus();}
   SaveSoon();
  }
  catch(Exception ex) {Status="Kamera listesi alınamadı: "+ex.Message;Connected=false;Settings.Log(Status);Panel.UpdateStatus();}
  finally {Busy=false;Notify();}
 }
 public async Task ConnectAsync()
 {
  if(Busy)return;
  var selected=Cameras.FirstOrDefault(c=>c.Id==Settings.CameraId);
  if(selected==null){await RefreshCamerasAsync();return;}
  Busy=true;Notify();
  try {await Camera.StartAsync(selected,Settings.Shared);}finally{Busy=false;Notify();}
 }
 public async Task TogglePowerAsync()
 {
  if(Busy)return;
  if(Camera.Running){Busy=true;Notify();try {await Camera.StopAsync();Overlay.SetFrame(null);Panel.SetFrame(null);}finally{Busy=false;Notify();}}
  else await ConnectAsync();
 }
 public void Apply() {Overlay.Apply();Camera.Fps=Settings.Fps;Panel.UpdateSettings();SaveSoon();Notify();}
 public void SaveSoon() {saveTimer.Stop();saveTimer.Start();}
 public void Notify() {Changed?.Invoke();tray?.Update(new TrayState(Visible,Settings.Private,Settings.Locked,Camera.Frozen,Settings.Mirror,Settings.Topmost,Camera.Running,Busy));}
 public void ShowPanel() {Panel.Show();Panel.WindowState=WindowState.Normal;Panel.Activate();}
 public void ToggleVisible() {Visible=!Visible;if(Visible)Overlay.Show();else Overlay.Hide();Notify();}
 public void TogglePrivate(){Settings.Private=!Settings.Private;Apply();}
 public void ToggleLock(){Settings.Locked=!Settings.Locked;Apply();}
 public void ToggleFreeze(){Camera.Frozen=!Camera.Frozen;Panel.UpdateSettings();Notify();}
 public void ShowOverlay() {if(!Visible)ToggleVisible();}
 private async Task BuildTrayAsync()
 {
  tray=new TrayService(Panel.Dispatcher,HandleTrayCommand);await tray.StartAsync();
 }
 internal Task<TrayProbe> ProbeTrayAsync()=>tray!.ProbeAsync();
 internal Task<TrayProbe> ClickTrayAsync(TrayCommand command)=>tray!.ProbeAsync(command);
 private void HandleTrayCommand(TrayCommand command)
 {
  if(Exiting)return;
  switch(command)
  {
   case TrayCommand.Panel:ShowPanel();break;
   case TrayCommand.Visibility:ToggleVisible();break;
   case TrayCommand.Private:TogglePrivate();break;
   case TrayCommand.Lock:ToggleLock();break;
   case TrayCommand.Freeze:ToggleFreeze();break;
   case TrayCommand.Mirror:Settings.Mirror=!Settings.Mirror;Apply();break;
   case TrayCommand.Topmost:Settings.Topmost=!Settings.Topmost;Apply();break;
   case TrayCommand.Power:_=TogglePowerAsync();break;
   case TrayCommand.Reconnect:_=ConnectAsync();break;
   case TrayCommand.BottomRight:Overlay.Place(OverlayCorner.BottomRight);ShowOverlay();break;
   case TrayCommand.Exit:_=ExitAsync();break;
  }
 }
 public ContextMenu BuildWpfMenu()
 {
  var menu=new ContextMenu();
  void Add(string text,Action action,bool? check=null) {var item=new MenuItem{Header=text,IsCheckable=check.HasValue,IsChecked=check??false};item.Click+=(_,_)=>action();menu.Items.Add(item);}
  Add("CamReady ayarları",ShowPanel);menu.Items.Add(new Separator());Add("Yayında gizle",TogglePrivate,Settings.Private);Add("Tıklamaları geçir / kilitle",ToggleLock,Settings.Locked);Add("Dondur",ToggleFreeze,Camera.Frozen);Add("Ayna",()=>{Settings.Mirror=!Settings.Mirror;Apply();},Settings.Mirror);Add("Kamerayı gizle",ToggleVisible);Add("Yeniden bağlan",()=>_=ConnectAsync());menu.Items.Add(new Separator());Add("Çıkış",()=>_=ExitAsync());return menu;
 }
 private IntPtr Hook(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool handled)
 {
  if(msg==0x8033){ShowPanel();handled=true;}
  if(msg==0x8034){_=ExitAsync();handled=true;}
  if(msg==0x0312&&actions.TryGetValue(w.ToInt32(),out var action)) {switch(action) {case "Panel":ShowPanel();break;case "Görünürlük":ToggleVisible();break;case "Yayında gizle":TogglePrivate();break;case "Kilitle":ToggleLock();break;case "Dondur":ToggleFreeze();break;}handled=true;}
  return IntPtr.Zero;
 }
 private void UnregisterAll() {foreach(int id in actions.Keys)Native.UnregisterHotKey(Native.Handle(Panel),id);actions.Clear();}
 private bool Register(Dictionary<string,string> keys,out string error)
 {
  error="";int id=200;
  foreach(var pair in keys)
  {
   if(!Native.ParseHotkey(pair.Value,out uint mods,out uint key)||!Native.RegisterHotKey(Native.Handle(Panel),id,mods,key)) {error=$"{pair.Key}: {pair.Value} geçersiz veya başka bir uygulamada kullanılıyor.";return false;}
   actions[id++]=pair.Key;
  }
  return true;
 }
 private void RegisterInitialHotkeys()
 {
  foreach(var pair in Settings.Hotkeys)
  {
   int id=200+actions.Count;
   if(Native.ParseHotkey(pair.Value,out uint mods,out uint key)&&Native.RegisterHotKey(Native.Handle(Panel),id,mods,key)){actions[id]=pair.Key;activeHotkeys[pair.Key]=pair.Value;}
   else HotkeyWarning+=$"{pair.Key}: {pair.Value} kaydedilemedi. ";
  }
  Panel.SetHotkeyMessage(HotkeyWarning);
 }
 public bool UpdateHotkeys(Dictionary<string,string> proposed,out string error)
 {
  error="";
  var combos=new HashSet<(uint,uint)>();
  foreach(var p in proposed)if(!Native.ParseHotkey(p.Value,out uint m,out uint k)||!combos.Add((m,k))) {error="Her işlem için geçerli ve farklı bir kısayol gir.";return false;}
  var old=new Dictionary<string,string>(activeHotkeys);UnregisterAll();
  if(!Register(proposed,out error)){UnregisterAll();Register(old,out _);return false;}
  activeHotkeys.Clear();foreach(var p in proposed)activeHotkeys[p.Key]=p.Value;
  Settings.Hotkeys=new(proposed);Settings.Save();HotkeyWarning="";return true;
 }
 public async Task ExitAsync()
 {
  if(Exiting)return;Exiting=true;saveTimer.Stop();Settings.Save();UnregisterAll();if(tray!=null)await tray.StopAsync();
  await Camera.StopAsync();Overlay.Close();Panel.Close();Application.Current.Shutdown();
 }
}
