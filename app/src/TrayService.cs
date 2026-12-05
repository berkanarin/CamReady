using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace CamReady;
internal enum TrayCommand { Panel, Visibility, Private, Lock, Freeze, Mirror, Topmost, Power, Reconnect, BottomRight, Exit }
internal sealed record TrayState(bool Visible,bool Private,bool Locked,bool Frozen,bool Mirror,bool Topmost,bool Running,bool Busy);
internal sealed record TrayProbe(double QueueMs,double RefreshMs,int ItemCount,bool ReusedItems,int ThreadId,bool PrivateChecked);

// The tray owns a WinForms message loop on a separate STA thread. It never reads
// WPF controls or waits synchronously for the camera/UI dispatcher.
internal sealed class TrayService
{
 private readonly Dispatcher dispatcher;
 private readonly Action<TrayCommand> action;
 private readonly TaskCompletionSource ready=new(TaskCreationOptions.RunContinuationsAsynchronously);
 private readonly TaskCompletionSource stopped=new(TaskCreationOptions.RunContinuationsAsynchronously);
 private readonly Dictionary<TrayCommand,Forms.ToolStripMenuItem> items=new();
 private TrayState state=new(true,false,false,false,true,true,false,false);
 private Forms.Control? pump;
 private Forms.ContextMenuStrip? menu;
 private Forms.NotifyIcon? icon;
 private Forms.ToolStripItem[] originalItems=Array.Empty<Forms.ToolStripItem>();
 private int stopping;
 internal TrayService(Dispatcher dispatcher,Action<TrayCommand> action) {this.dispatcher=dispatcher;this.action=action;}
 internal Task StartAsync()
 {
  var thread=new Thread(Run){IsBackground=true,Name="CamReady tray"};thread.SetApartmentState(ApartmentState.STA);thread.Start();return ready.Task;
 }
 internal void Update(TrayState value)=>Volatile.Write(ref state,value);
 private void Dispatch(TrayCommand command)
 {
  if(Volatile.Read(ref stopping)!=0||dispatcher.HasShutdownStarted)return;
  dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(()=>action(command)));
 }
 private void Run()
 {
  Icon? ownedIcon=null;
  try
  {
   using var context=new Forms.ApplicationContext();
   using var control=new Forms.Control();pump=control;_=control.Handle;
   using var contextMenu=new Forms.ContextMenuStrip();menu=contextMenu;
   void Add(TrayCommand command,string label) {var item=new Forms.ToolStripMenuItem(label);item.Click+=(_,_)=>Dispatch(command);items.Add(command,item);contextMenu.Items.Add(item);}
   void Separator()=>contextMenu.Items.Add(new Forms.ToolStripSeparator());
   contextMenu.SuspendLayout();
   Add(TrayCommand.Panel,"CamReady'yi aç");Separator();
   Add(TrayCommand.Visibility,"Kamera görünür");Add(TrayCommand.Private,"Yayında gizle · Sadece ben");
   Add(TrayCommand.Lock,"Konumu kilitle / tıklamaları geçir");Add(TrayCommand.Freeze,"Görüntüyü dondur");
   Add(TrayCommand.Mirror,"Ayna görüntüsü");Add(TrayCommand.Topmost,"Her zaman üstte");Separator();
   Add(TrayCommand.Power,"Kamerayı aç");Add(TrayCommand.Reconnect,"Yeniden bağlan");
   Add(TrayCommand.BottomRight,"Görüntüyü sağ alta getir");Separator();Add(TrayCommand.Exit,"Çıkış");
   contextMenu.ResumeLayout(true);
   originalItems=contextMenu.Items.Cast<Forms.ToolStripItem>().ToArray();
   contextMenu.Opening+=(_,_)=>RefreshMenu();
   try {ownedIcon=new Icon(Path.Combine(AppContext.BaseDirectory,"..","assets","camready.ico"));}catch{}
   using var notify=new Forms.NotifyIcon {Text="CamReady · Yüzen kamera",Icon=ownedIcon??SystemIcons.Application,ContextMenuStrip=contextMenu,Visible=true};icon=notify;
   notify.DoubleClick+=(_,_)=>Dispatch(TrayCommand.Panel);
   RefreshMenu();_=contextMenu.Handle; // Create the menu window before its first click.
   ready.TrySetResult();
   Forms.Application.Run(context);
   notify.Visible=false;
  }
  catch(Exception ex) {Settings.Log("Tray: "+ex);ready.TrySetException(ex);}
  finally {icon=null;menu=null;pump=null;ownedIcon?.Dispose();stopped.TrySetResult();}
 }
 private void RefreshMenu()
 {
  var s=Volatile.Read(ref state);
  items[TrayCommand.Visibility].Checked=s.Visible;items[TrayCommand.Private].Checked=s.Private;
  items[TrayCommand.Lock].Checked=s.Locked;items[TrayCommand.Freeze].Checked=s.Frozen;
  items[TrayCommand.Mirror].Checked=s.Mirror;items[TrayCommand.Topmost].Checked=s.Topmost;
  items[TrayCommand.Power].Text=s.Running?"Kamerayı kapat":"Kamerayı aç";
  items[TrayCommand.Power].Enabled=!s.Busy;items[TrayCommand.Reconnect].Enabled=!s.Busy;
 }
 internal Task<TrayProbe> ProbeAsync(TrayCommand? click=null)
 {
  var completion=new TaskCompletionSource<TrayProbe>(TaskCreationOptions.RunContinuationsAsynchronously);
  var timer=Stopwatch.StartNew();
  try
  {
   var control=pump??throw new InvalidOperationException("Tray is not running.");
   control.BeginInvoke(new Action(()=>
   {
    try
    {
     double queued=timer.Elapsed.TotalMilliseconds;var refresh=Stopwatch.StartNew();RefreshMenu();refresh.Stop();
     if(click.HasValue)items[click.Value].PerformClick();
     var current=menu!.Items.Cast<Forms.ToolStripItem>().ToArray();
     completion.TrySetResult(new TrayProbe(queued,refresh.Elapsed.TotalMilliseconds,current.Length,originalItems.SequenceEqual(current),Environment.CurrentManagedThreadId,items[TrayCommand.Private].Checked));
    }
    catch(Exception ex){completion.TrySetException(ex);}
   }));
  }
  catch(Exception ex){completion.TrySetException(ex);}
  return completion.Task;
 }
 internal Task StopAsync()
 {
  if(Interlocked.Exchange(ref stopping,1)!=0)return stopped.Task;
  try
  {
   pump?.BeginInvoke(new Action(()=>{menu?.Close();if(icon!=null)icon.Visible=false;Forms.Application.ExitThread();}));
  }
  catch(InvalidOperationException){} // The loop may already have stopped.
  return stopped.Task;
 }
}
