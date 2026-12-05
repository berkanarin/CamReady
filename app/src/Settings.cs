using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace CamReady;
public sealed class Settings
{
 public string CameraId { get; set; } = "";
 public bool Shared { get; set; } = true;
 public string Shape { get; set; } = "Yuvarlak";
 public string Ratio { get; set; } = "16:9";
 public double Width { get; set; } = 300;
 public double Left { get; set; } = -9999;
 public double Top { get; set; } = -9999;
 public double Opacity { get; set; } = 1;
 public double Zoom { get; set; } = 1;
 public bool Fit { get; set; } = false;
 public double PanX { get; set; } = 0;
 public double PanY { get; set; } = 0;
 public bool HoverFade { get; set; } = false;
 public double HoverOpacity { get; set; } = .65;
 public double Radius { get; set; } = 28;
 public bool Mirror { get; set; } = true;
 public bool Private { get; set; } = false;
 public bool Locked { get; set; } = false;
 public bool Border { get; set; } = false;
 public bool Topmost { get; set; } = true;
 public int Fps { get; set; } = 30;
 public Dictionary<string,string> Hotkeys { get; set; } = new() { ["Panel"]="Ctrl+Alt+C", ["Görünürlük"]="Ctrl+Alt+V", ["Yayında gizle"]="Ctrl+Alt+H", ["Kilitle"]="Ctrl+Alt+L", ["Dondur"]="Ctrl+Alt+F" };
 public static string DataDir => Path.Combine(AppContext.BaseDirectory, "..", "data");
 public static string FilePath => Path.Combine(DataDir,"settings.json");
 public static Settings Load()
 {
  try { var s=JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); s.Width=Math.Clamp(s.Width,140,900); s.Opacity=Math.Clamp(s.Opacity,.2,1); s.Zoom=Math.Clamp(s.Zoom,1,2.5); s.Radius=Math.Clamp(s.Radius,0,100); s.Fps=s.Fps==15?15:30; s.Locked=false; return s; }
  catch { return new(); }
 }
 public void Save() { try { Directory.CreateDirectory(DataDir); var temp=FilePath+".tmp"; File.WriteAllText(temp,JsonSerializer.Serialize(this,new JsonSerializerOptions{WriteIndented=true})); File.Move(temp,FilePath,true); } catch(Exception ex) { Log(ex.Message); } }
 public static void Log(string message) { try { Directory.CreateDirectory(DataDir); var file=Path.Combine(DataDir,"camready.log"); if(File.Exists(file)&&new FileInfo(file).Length>2_000_000) File.Move(file,file+".old",true); File.AppendAllText(file,$"{DateTime.Now:s} {message}\n"); } catch {} }
}
