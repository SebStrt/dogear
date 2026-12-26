# Moves the REAL cursor for about 10 s on the right monitor. Warn the user first. Quit Dogear before running it.
param([string]$sp,[string]$exe)
if (Get-Process Dogear -ErrorAction SilentlyContinue) { "Dogear is already running; quit it first (tray icon)."; exit 1 }
New-Item -ItemType Directory -Force "$sp\shots" | Out-Null
Add-Type -ReferencedAssemblies System.Windows.Forms,System.Drawing -TypeDefinition @'
using System;using System.Drawing;using System.Windows.Forms;using System.Threading;using System.Runtime.InteropServices;
public class T:Form{
 [DllImport("user32")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
 [DllImport("user32")]static extern void mouse_event(uint f,int x,int y,uint d,IntPtr e);
 [DllImport("user32")]static extern bool SetCursorPos(int x,int y);[DllImport("user32")]static extern bool GetCursorPos(out Point p);
 [DllImport("user32")]static extern bool SetWindowPos(IntPtr h,IntPtr a,int x,int y,int w,int hh,uint f);
 public static string Dir,Log="";int clicks;static Rectangle M;
 protected override bool ShowWithoutActivation{get{return true;}}
 T(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;BackColor=Color.SteelBlue;StartPosition=FormStartPosition.Manual;Bounds=M;
  MouseDown+=(s,e)=>{clicks++;if(e.X<80&&e.Y<80){var d=new DataObject(DataFormats.FileDrop,new[]{@"C:\Windows\win.ini"});var r=DoDragDrop(d,DragDropEffects.Copy);Log+="drag result: "+r+"\n";}};}
 static void Go(int x,int y,int ms){Point p;GetCursorPos(out p);int n=Math.Max(1,ms/8);for(int i=1;i<=n;i++){Move2(p.X+(x-p.X)*i/n,p.Y+(y-p.Y)*i/n);Thread.Sleep(8);}}
 static void Move2(int x,int y){var v=SystemInformation.VirtualScreen;mouse_event(0x8001|0x4000,(int)Math.Ceiling((x-v.X)*65536.0/v.Width),(int)Math.Ceiling((y-v.Y)*65536.0/v.Height),0,IntPtr.Zero);}
 static void Dn(){mouse_event(2,0,0,0,IntPtr.Zero);}static void Up(){mouse_event(4,0,0,0,IntPtr.Zero);}
 static void Shot(string n){using(var b=new Bitmap(1040,1040))using(var g=Graphics.FromImage(b)){g.CopyFromScreen(M.Right-1040,M.Bottom-1040,0,0,b.Size);b.Save(Dir+"\\90-"+n+".png");}}
 public static void Run(string dir){Dir=dir;SetThreadDpiAwarenessContext(new IntPtr(-4));foreach(var s in Screen.AllScreens)if(s.Bounds.Right>M.Right)M=s.Bounds;Point old;GetCursorPos(out old);
  var f=new T();f.Shown+=(a,b)=>{SetWindowPos(f.Handle,new IntPtr(-1),M.X,M.Y,M.Width,M.Height,0x10);new Thread(()=>{SetThreadDpiAwarenessContext(new IntPtr(-4));try{Log+="monitor "+M+"\n";int R=M.Right,B=M.Bottom;Thread.Sleep(300);
   Go(R-5,B-5,200);Thread.Sleep(350);Shot("r-hover");Dn();Thread.Sleep(40);Up();Thread.Sleep(250);Log+="click reaches what is below: "+(f.clicks==1)+"\n";
   Dn();Go(R-200,B-190,250);Up();Thread.Sleep(1000);Shot("r-open");int c=f.clicks;Go(R-800,B-300,150);Dn();Up();Thread.Sleep(700);Log+="outside click also reached the window: "+(f.clicks==c+1)+"\n";Shot("r-closed");
   Go(M.X+40,M.Y+40,200);Dn();Go(M.X+140,M.Y+140,120);Go(R-60,B-60,350);Thread.Sleep(150);Go(R-64,B-66,60);Thread.Sleep(900);Go(R-220,B-240,120);Up();Thread.Sleep(600);Shot("r-dropped");
   Go(R-800,B-300,120);Dn();Up();Thread.Sleep(650);
   Go(R-4,B-4,150);Dn();Go(R-300,B-300,200);Go(R-560,B-560,250);Go(R-760,B-620,200);Thread.Sleep(150);Up();Thread.Sleep(700);Shot("r-torn");
   Go(R-700,B-608,80);Dn();Go(R-300,B-300,250);Go(R-60,B-60,250);Thread.Sleep(150);Shot("r-filing");Up();Thread.Sleep(900);Shot("r-filed");
  }catch(Exception e){Log+=e;Up();}SetCursorPos(old.X,old.Y);f.BeginInvoke((Action)f.Close);}).Start();};Application.Run(f);}
}
'@
$env:DOGEAR_DATA="$sp\data3"; $env:DOGEAR_VISIBLE="1"
$p=Start-Process $exe -PassThru; Start-Sleep -Milliseconds 2500
[T]::Run("$sp\shots"); [T]::Log
"shelf saved: " + (Test-Path "$sp\data3\shelf.dat"); $p.Refresh(); "alive: " + (-not $p.HasExited) + "  memory MB: " + [int]($p.WorkingSet64/1MB)
$c0=$p.TotalProcessorTime.TotalMilliseconds; Start-Sleep 4; $p.Refresh(); "idle CPU %: " + [math]::Round(($p.TotalProcessorTime.TotalMilliseconds-$c0)/4000*100/[Environment]::ProcessorCount,2)
Stop-Process -Id $p.Id; Get-Content "$sp\data3\log.txt"
