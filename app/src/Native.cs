using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace CamReady;
internal static class Native
{
 [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 internal static void DarkTitleBar(Window w) {int dark=1;DwmSetWindowAttribute(Handle(w),20,ref dark,sizeof(int));}
 [DllImport("user32.dll",SetLastError=true)] internal static extern bool SetWindowDisplayAffinity(IntPtr hwnd,uint affinity);
 [DllImport("user32.dll",SetLastError=true)] internal static extern bool GetWindowDisplayAffinity(IntPtr hwnd,out uint affinity);
 [DllImport("user32.dll",SetLastError=true)] internal static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
 [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr hwnd,int id);
 [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] internal static extern IntPtr GetWindowLongPtr(IntPtr hwnd,int index);
 [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")] internal static extern IntPtr SetWindowLongPtr(IntPtr hwnd,int index,IntPtr value);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindow(string? cls,string title);
 [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
 internal static IntPtr Handle(Window w)=>new WindowInteropHelper(w).EnsureHandle();
 internal static void ClickThrough(Window w,bool enabled) { var h=Handle(w); long style=GetWindowLongPtr(h,-20).ToInt64(); SetWindowLongPtr(h,-20,new IntPtr(enabled?style|0x20|0x08000000:style&~0x20&~0x08000000)); }
 internal static bool ParseHotkey(string text,out uint mods,out uint key)
 {
  mods=0x4000; key=0; var parts=text.Split('+',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries); if(parts.Length<2)return false;
  for(int i=0;i<parts.Length-1;i++) { switch(parts[i].ToUpperInvariant()) { case "CTRL":mods|=2;break;case "ALT":mods|=1;break;case "SHIFT":mods|=4;break;case "WIN":mods|=8;break;default:return false;} }
  if(!Enum.TryParse<Key>(parts[^1],true,out var k)||k==Key.None)return false;
  key=(uint)KeyInterop.VirtualKeyFromKey(k); return key!=0;
 }
}
