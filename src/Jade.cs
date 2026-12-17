using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;
using System.Numerics;

[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
public class State {
 public object[][] rows=new object[0][];
 public bool pin,boot;
 public int alpha=23;
}
public class Request { public string cmd; public State data; }
class Jade:Form {
 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int t,int f);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder b,int n);
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Jade39");
 static string dataFile=Path.Combine(folder,"tasks.json");
 static string position=Path.Combine(folder,"window.txt");
 readonly JavaScriptSerializer json=new JavaScriptSerializer();
 readonly WebView2 web=new WebView2();
 readonly NotifyIcon tray=new NotifyIcon();
 readonly Timer watch=new Timer{Interval=650};
 readonly StringBuilder foregroundClass=new StringBuilder(80);
 bool compact,desktopActive;
 int idleTicks;
 void MemoryMode(bool low){
  if(!low)idleTicks=0;
  if(!ready||low==compact||web.IsDisposed||web.CoreWebView2==null)return;
  web.CoreWebView2.MemoryUsageTargetLevel=low?CoreWebView2MemoryUsageTargetLevel.Low:CoreWebView2MemoryUsageTargetLevel.Normal;
  compact=low;
 }
 State state=new State();
 bool ready;
 void SyncViewport(){
  if(!ready||WindowState!=FormWindowState.Normal||web.CoreWebView2==null)return;
  web.CoreWebView2.PostWebMessageAsJson(json.Serialize(new{viewport=true,w=ClientSize.Width,h=ClientSize.Height}));
 }
 Point origin;
 Rectangle start;
 bool tracking,resizing;
 void BeginTracking(bool resize){
  tracking=true;resizing=resize;
  origin=Cursor.Position;start=Bounds;
 }
 void Track(bool end){
  if(!tracking)return;
  Point now=Cursor.Position;
  int dx=now.X-origin.X,dy=now.Y-origin.Y;
  if(resizing){
   Size next=new Size(Math.Max(MinimumSize.Width,start.Width+dx),Math.Max(MinimumSize.Height,start.Height+dy));
   if(Size!=next)Size=next;
  }else Location=new Point(start.Left+dx,start.Top+dy);
  if(end){tracking=false;Remember();}
 }
 int ScalePx(int px){return (int)Math.Round(px*GetDpiForWindow(Handle)/96.0);}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x200080;return p;}}
 [ComImport,Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface DesktopInterop{
  void CreateDesktopWindowTarget(IntPtr hwnd,[MarshalAs(UnmanagedType.Bool)]bool top,out DesktopWindowTarget target);
 }
 [StructLayout(LayoutKind.Sequential)]struct Options{public int size,thread,apt;}
 [DllImport("CoreMessaging.dll")]static extern int CreateDispatcherQueueController(Options options,out IntPtr controller);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int value,int size);
 IntPtr controller;
 Compositor compositor;
 DesktopWindowTarget target;
 SpriteVisual glass;
 CompositionRoundedRectangleGeometry geometry;
 void SetupGlass(){
  Marshal.ThrowExceptionForHR(CreateDispatcherQueueController(new Options{size=12,thread=2,apt=2},out controller));
  compositor=new Compositor();
  ((DesktopInterop)(object)compositor).CreateDesktopWindowTarget(Handle,false,out target);
  int yes=1;
  Marshal.ThrowExceptionForHR(DwmSetWindowAttribute(Handle,17,ref yes,4));
  glass=compositor.CreateSpriteVisual();
  geometry=compositor.CreateRoundedRectangleGeometry();
  glass.Clip=compositor.CreateGeometricClip(geometry);
  glass.Brush=compositor.CreateHostBackdropBrush();
  target.Root=glass;
  Round();
 }
 static void Write(string path,string text){
  string temp=path+".tmp";
  File.WriteAllText(temp,text,new UTF8Encoding(false));
  if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);
 }
 static bool Boot(){
  using(var key=Registry.CurrentUser.OpenSubKey(RunKey))
   return key!=null && (string)key.GetValue("Jade39")=="\""+Application.ExecutablePath+"\"";
 }
 static void Startup(bool enable){
  using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){
   if(enable)key.SetValue("Jade39","\""+Application.ExecutablePath+"\"");
   else key.DeleteValue("Jade39",false);
  }
 }
 [DllImport("gdi32.dll")] static extern IntPtr ExtCreateRegion(IntPtr transform,int bytes,int[] data);
 int[] maskData;
 int maskRadius;
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h,IntPtr region,bool redraw);
 void Round(){
  if(!IsHandleCreated||Width<100||WindowState!=FormWindowState.Normal)return;
  // RGNDATAHEADER and non-overlapping, top-to-bottom RECTs in device pixels.
  int r=ScalePx(32), count=2*r+1;
  if(glass!=null){
   glass.Size=geometry.Size=new Vector2(ClientSize.Width,ClientSize.Height);
   geometry.CornerRadius=new Vector2(r,r);
  }
  if(maskData==null||maskRadius!=r){
   maskRadius=r;
   maskData=new int[8+4*count];
   maskData[0]=32;maskData[1]=1;maskData[2]=count;maskData[3]=16*count;
   for(int y=0;y<r;y++){
    double dy=r-y-0.5;
    // Only bound hit testing. Leave a full pixel for the compositor to antialias.
    int x=Math.Max(0,(int)Math.Round(r-Math.Sqrt((r+1.0)*(r+1.0)-dy*dy)));
    maskData[8+4*y]=maskData[8+4*(2*r-y)]=x;
   }
  }
  int w=ClientSize.Width,h=ClientSize.Height;
  if(w<2*r||h<=2*r)return;
  maskData[6]=w;maskData[7]=h;
  for(int i=0;i<count;i++){
   int p=8+4*i;
   maskData[p+1]=i<=r?i:h-count+i;
   maskData[p+2]=w-maskData[p];
   maskData[p+3]=i<r?i+1:h-count+i+1;
  }
  IntPtr mask=ExtCreateRegion(IntPtr.Zero,maskData.Length*4,maskData);
  if(mask!=IntPtr.Zero && SetWindowRgn(Handle,mask,true)==0)DeleteObject(mask);
 }
 protected override void WndProc(ref Message msg){
  base.WndProc(ref msg);
  if(msg.Msg==0x02E0)Round(); // WM_DPICHANGED, including a move between monitors
 }
 void Layer(bool switching=false){
  desktopActive=false;
  TopMost=state.pin;
  // On unpin, stay above normal windows until the user switches focus.
  if(!state.pin)SetWindowPos(Handle,switching?IntPtr.Zero:new IntPtr(1),0,0,0,0,19);
 }
 void Locate(bool reset){
  var area=Screen.PrimaryScreen.WorkingArea;
  MinimumSize=new Size(ScalePx(320),ScalePx(330));
  var r=new Rectangle(area.Right-ScalePx(436),area.Top+ScalePx(48),ScalePx(408),ScalePx(414));
  if(!reset&&File.Exists(position)){
   string[] v=File.ReadAllText(position).Split(',');
   int x,y,w,h;
   if(v.Length==4&&int.TryParse(v[0],out x)&&int.TryParse(v[1],out y)&&int.TryParse(v[2],out w)&&int.TryParse(v[3],out h)){
    r=new Rectangle(x,y,w,h);area=Screen.FromRectangle(r).WorkingArea;
   }
  }
  r.Width=Math.Min(area.Width,Math.Max(MinimumSize.Width,r.Width));
  r.Height=Math.Min(area.Height,Math.Max(MinimumSize.Height,r.Height));
  r.X=Math.Min(area.Right-r.Width,Math.Max(area.Left,r.X));
  r.Y=Math.Min(area.Bottom-r.Height,Math.Max(area.Top,r.Y));
  Bounds=r;Round();
 }
 void Remember(){
  if(ready&&WindowState==FormWindowState.Normal)Write(position,string.Join(",",Left,Top,Width,Height));
 }
 void Reveal(){Show();WindowState=FormWindowState.Normal;Activate();web.Focus();}
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]
 static extern uint PrivateExtractIcons(string path,int idx,int w,int h,out IntPtr icon,out uint id,uint count,uint flags);
 static Icon MakeIcon(int size){
  IntPtr h;uint id;
  if(PrivateExtractIcons(Application.ExecutablePath,0,size,size,out h,out id,1,0)!=1||h==IntPtr.Zero)
   return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  try{return (Icon)Icon.FromHandle(h).Clone();}finally{DestroyIcon(h);}
 }
 void UpdateTrayIcon(){
  var previous=tray.Icon;
  tray.Icon=MakeIcon(SystemInformation.SmallIconSize.Width);
  if(previous!=null)previous.Dispose();
 }
 Jade(){
  Text="‘39的待办";Icon=MakeIcon(SystemInformation.IconSize.Width);StartPosition=FormStartPosition.Manual;
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;BackColor=Color.FromArgb(217,231,224);
  Directory.CreateDirectory(folder);
  if(File.Exists(dataFile))state=json.Deserialize<State>(File.ReadAllText(dataFile));
  if(state==null||state.rows==null)throw new InvalidDataException("待办数据无法读取，已保留原文件。");
  state.boot=Boot();
  web.Dock=DockStyle.Fill;web.DefaultBackgroundColor=Color.Transparent;Controls.Add(web);
  Locate(false);
  SizeChanged+=delegate{Round();SyncViewport();};
  ResizeEnd+=delegate{Remember();};
  Activated+=delegate{MemoryMode(false);};
  VisibleChanged+=delegate{MemoryMode(!Visible);};
  Deactivate+=delegate{if(ready&&!state.pin)Layer();};
  var menu=new ContextMenuStrip();
  menu.Items.Add("显示待办",null,delegate{Reveal();});
  menu.Items.Add("隐藏",null,delegate{Hide();});
  menu.Items.Add("恢复默认位置和大小",null,delegate{Reveal();Locate(true);Remember();});
  menu.Items.Add("退出",null,delegate{Close();});
  tray.Text=Text;tray.ContextMenuStrip=menu;UpdateTrayIcon();tray.DoubleClick+=delegate{Reveal();};tray.Visible=true;
  watch.Tick+=delegate{
   if(!Visible)return;
   if(tracking||Bounds.Contains(Cursor.Position))MemoryMode(false);
   else if(idleTicks<12&&++idleTicks==12)MemoryMode(true);
   if(state.pin||ContainsFocus){desktopActive=false;return;}
   foregroundClass.Clear();
   GetClassName(GetForegroundWindow(),foregroundClass,80);
   string name=foregroundClass.ToString();
   bool desktop=name=="Progman"||name=="WorkerW";
   if(desktop&&(!desktopActive||WindowState==FormWindowState.Minimized)){
    if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
    SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,19);
   }
   desktopActive=desktop;
  };
  FormClosed+=delegate{watch.Stop();var small=tray.Icon;tray.Dispose();small.Dispose();Remember();ready=false;};
 }
 protected override async void OnShown(EventArgs e){
  base.OnShown(e);
  try{
   BackColor=Color.Black;
   SetupGlass();
   // The only document is the embedded UI. Keep optional browser downloads
   // and persistent shader caches out of this app's dedicated profile.
   var options=new CoreWebView2EnvironmentOptions(
    "--disable-component-update --disable-gpu-shader-disk-cache --disk-cache-size=1048576");
   var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(folder,"WebView"),options);
   await web.EnsureCoreWebView2Async(env);
   var core=web.CoreWebView2;
   core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreDevToolsEnabled=false;
   core.Settings.IsZoomControlEnabled=false;core.Settings.AreBrowserAcceleratorKeysEnabled=false;
   core.Settings.IsStatusBarEnabled=false;web.AllowExternalDrop=false;
   core.NavigationStarting+=(o,a)=>{if(ready||(a.Uri!="about:blank"&&!a.Uri.StartsWith("data:text/html")))a.Cancel=true;};
   core.NewWindowRequested+=(o,a)=>a.Handled=true;
   core.WebMessageReceived+=(o,a)=>{
    try{
     var msg=json.Deserialize<Request>(a.WebMessageAsJson);
     MemoryMode(false);
     if(msg.cmd=="ready"){
      ready=true;Layer();watch.Start();SyncViewport();core.PostWebMessageAsJson(json.Serialize(state));
     }else if(msg.cmd=="save"){
      State next=msg.data;
      if(next.boot!=state.boot)Startup(next.boot);
      Write(dataFile,json.Serialize(next));
      bool changed=state.pin!=next.pin;state=next;if(changed)Layer(true);
     }else if(msg.cmd=="move"||msg.cmd=="resize"){
      BeginTracking(msg.cmd=="resize");
     }else if(msg.cmd=="track"||msg.cmd=="end"){
      Track(msg.cmd=="end");
     }
    }catch(Exception ex){
     core.PostWebMessageAsJson(json.Serialize(new{error=true,boot=Boot()}));Fail(ex);
    }
   };
   using(var r=new StreamReader(typeof(Jade).Assembly.GetManifestResourceStream("ui"))){
    string html=r.ReadToEnd();
    core.NavigateToString(html);
   }
  }catch(Exception ex){Fail(ex);Close();}
 }
 void Fail(Exception ex){
  MessageBox.Show(ex.Message,Text);
 }
 [STAThread]static void Main(string[] args){
  bool first;
  using(var mutex=new System.Threading.Mutex(true,"Local\\Jade39False",out first)){
   if(!first)return;
   try{SetProcessDpiAwarenessContext(new IntPtr(-4));Application.EnableVisualStyles();Application.Run(new Jade());}
   catch(Exception e){MessageBox.Show(e.Message,"‘39的待办");}
  }
 }
}
