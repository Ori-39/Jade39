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

[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
public class State {
 public object[][] rows=new object[0][];
 public bool pin,boot,doneCollapsed,pendingCollapsed;
 public int alpha=23;
 public bool adaptive=true;
 public int glassAlpha=54;
}
class Jade:Form {
 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int t,int f);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd,uint cmd);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder b,int n);
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Jade39");
 static string dataFile=Path.Combine(folder,"tasks.json");
 static string position=Path.Combine(folder,"window.txt");
 readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=32*1024*1024};
 readonly WebView2 web=new WebView2();
 readonly NotifyIcon tray=new NotifyIcon();
 readonly Timer watch=new Timer{Interval=180};
 int memoryTick;
 DateTime displayedDay=DateTime.Today;
 Point lastCursor;
 readonly StringBuilder foregroundClass=new StringBuilder(80);
 static bool IsDesktopClass(StringBuilder name,string expected){
  if(name.Length!=expected.Length)return false;
  for(int i=0;i<name.Length;i++)if(name[i]!=expected[i])return false;
  return true;
 }
 bool compact;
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
 [ComImport,Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface DesktopWallpaper{
  void SetWallpaper(IntPtr id,IntPtr file);
  void GetWallpaper([MarshalAs(UnmanagedType.LPWStr)]string id,[MarshalAs(UnmanagedType.LPWStr)]out string path);
  void GetMonitorDevicePathAt(uint i,[MarshalAs(UnmanagedType.LPWStr)]out string id);
  void GetMonitorDevicePathCount(out uint count);
  void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)]string id,out NativeRect rect);
  void SetBackgroundColor(uint color);
  void GetBackgroundColor(out uint color);
  void SetPosition(int mode);
  void GetPosition(out int mode);
 }
 [StructLayout(LayoutKind.Sequential)]struct NativeRect{public int left,top,right,bottom;}
 sealed class WallpaperMap{
  public Rectangle screen,area;
  public int mode,w,h;
  public Color background;
  public Color[] pixels;
  public Color Sample(int x,int y){
   if(pixels==null)return background;
   double u=x-area.Left,v=y-area.Top;
   if(mode==1){u=((u%w)+w)%w;v=((v%h)+h)%h;}
   else if(mode==2){u=u*w/area.Width;v=v*h/area.Height;}
   else{
    double sx=(double)area.Width/w,sy=(double)area.Height/h;
    double scale=mode==0?1:mode==3?Math.Min(sx,sy):Math.Max(sx,sy);
    u=(u-area.Width*.5)/scale+w*.5;v=(v-area.Height*.5)/scale+h*.5;
   }
   if(u<0||v<0||u>=w||v>=h)return background;
   return pixels[(int)(v*128/h)*128+(int)(u*128/w)];
  }
  public void Decode(string file){
   using(var stream=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
   using(var original=Image.FromStream(stream))
   using(var mini=new Bitmap(128,128)){
    w=original.Width;h=original.Height;
    using(var g=Graphics.FromImage(mini)){
     g.Clear(background);g.InterpolationMode=InterpolationMode.HighQualityBilinear;
     g.DrawImage(original,new Rectangle(0,0,128,128));
    }
    pixels=new Color[128*128];
    for(int i=0;i<pixels.Length;i++)pixels[i]=mini.GetPixel(i%128,i/128);
   }
  }
  public static WallpaperMap Read(Rectangle screen,Rectangle virtualArea){
   var api=(DesktopWallpaper)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD")));
   try{
    var map=new WallpaperMap{screen=screen,area=screen};
    uint count,color;api.GetMonitorDevicePathCount(out count);api.GetBackgroundColor(out color);api.GetPosition(out map.mode);
    map.background=Color.FromArgb((int)(color&255),(int)(color>>8&255),(int)(color>>16&255));
    if(map.mode==5)map.area=virtualArea;
    for(uint i=0;i<count;i++){
     string id,file;NativeRect rect;
     api.GetMonitorDevicePathAt(i,out id);api.GetMonitorRECT(id,out rect);
     if(rect.left!=screen.Left||rect.top!=screen.Top||rect.right<=rect.left)continue;
     api.GetWallpaper(id,out file);
     if(!String.IsNullOrEmpty(file))map.Decode(file);
     return map;
    }
    return null;
   }finally{Marshal.ReleaseComObject(api);}
  }
 }
 WallpaperMap wallpaper;
 bool loading,dirty=true,needsSample,darkGlass;
 Color toneColor;
 string lastTone;
 readonly Timer tintTimer=new Timer{Interval=65};
 void QueueGlass(bool reload=false){
  if(reload)dirty=true;
  if(!ready||!state.adaptive||!Visible||WindowState!=FormWindowState.Normal)return;
  needsSample=true;
  if(!loading&&!tintTimer.Enabled)tintTimer.Start();
 }
 async void RefreshGlass(){
  tintTimer.Stop();
  if(!ready||!state.adaptive||loading||!needsSample)return;
  needsSample=false;
  Rectangle screen=Screen.FromRectangle(Bounds).Bounds;
  if(dirty||wallpaper==null||wallpaper.screen!=screen){
   loading=true;dirty=false;
   Rectangle desktop=SystemInformation.VirtualScreen;
   try{wallpaper=await System.Threading.Tasks.Task.Run(()=>WallpaperMap.Read(screen,desktop));}
   catch(Exception){wallpaper=null;}
   loading=false;
   if(!ready||IsDisposed||!state.adaptive)return;
   if(dirty||Screen.FromRectangle(Bounds).Bounds!=screen){QueueGlass();return;}
   if(wallpaper==null){lastTone=null;web.CoreWebView2.PostWebMessageAsJson("{\"tone\":null}");return;}
  }
  Rectangle area=Rectangle.Intersect(Bounds,screen);
  if(area.IsEmpty)return;
  int red=0,green=0,blue=0,lo=255,hi=0;
  for(int i=0;i<12;i++)for(int j=0;j<12;j++){
   Color c=wallpaper.Sample(area.Left+(2*i+1)*area.Width/24,area.Top+(2*j+1)*area.Height/24);
   red+=c.R;green+=c.G;blue+=c.B;
   int l=(c.R*21+c.G*72+c.B*7)/100;lo=Math.Min(lo,l);hi=Math.Max(hi,l);
  }
  red/=144;green/=144;blue/=144;toneColor=Color.FromArgb(red,green,blue);
  int light=(red*21+green*72+blue*7)/100;
  darkGlass=light<(lastTone==null?120:darkGlass?134:106);
  int guard=hi-lo>130?16:hi-lo>85?8:0;
  string msg=json.Serialize(new{tone=new{red,green,blue,dark=darkGlass,guard}});
  if(lastTone!=msg){lastTone=msg;web.CoreWebView2.PostWebMessageAsJson(msg);}
 }
 protected override void WndProc(ref Message msg){
  base.WndProc(ref msg);
  if(ready&&(msg.Msg==0x1A||msg.Msg==0x7E||msg.Msg==0x31A))QueueGlass(true);
  if(msg.Msg==0x02E0)Round(); // WM_DPICHANGED, including a move between monitors
 }
 void Layer(bool switching=false){
  TopMost=state.pin;
  // Only start at the bottom. Let Windows manage stacking after focus changes.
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
 sealed class TrayPopup:Form{
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
  // One clipped host backdrop, with a per-pixel alpha foreground for text and icons.
  sealed class Frost:Form{
   protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x82000A0;return p;}}
   protected override bool ShowWithoutActivation{get{return true;}}
  }
  readonly Frost frost=new Frost{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,TopMost=true,StartPosition=FormStartPosition.Manual,AutoScaleMode=AutoScaleMode.None};
  DesktopWindowTarget surface;
  SpriteVisual blur;
  CompositionRoundedRectangleGeometry clip;
  readonly Color tint;
  [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref Point pos,ref Size size,IntPtr src,ref Point zero,uint key,ref uint blend,uint flags);
  [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
  [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
  [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
  readonly Timer timer=new Timer{Interval=15};
  readonly System.Diagnostics.Stopwatch clock=new System.Diagnostics.Stopwatch();
  readonly Jade owner;
  readonly bool dark,showList;
  int hot=-1,pressed=-1,choice=-1;
  bool leaving,released;
  double level,hover0,hover1;
  float scale;
  Rectangle final;
  // Sample only while opening. Keep no screen data after selecting contrast.
  static bool DarkBehind(Rectangle area,bool fallback){
   try{
    using(var b=new Bitmap(area.Width,area.Height)){
     using(var g=Graphics.FromImage(b))g.CopyFromScreen(area.Location,Point.Empty,b.Size);
     int light=0;
     for(int y=1;y<10;y+=2)for(int x=1;x<10;x+=2){
      Color c=b.GetPixel(x*b.Width/10,y*b.Height/10);
      light+=c.R*21+c.G*72+c.B*7;
     }
     return light<25*12500;
    }
   }catch(System.ComponentModel.Win32Exception){return fallback;}
  }
  public TrayPopup(Jade app,Point point,bool night){
   owner=app;dark=night;showList=!app.Visible||app.WindowState==FormWindowState.Minimized;
   FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
   AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
   Location=point;scale=GetDpiForWindow(Handle)/96f;
   Rectangle area=Screen.FromPoint(point).WorkingArea;
   int w=(int)Math.Round(92*scale),h=(int)Math.Round(68*scale),gap=(int)(7*scale);
   int x=Math.Min(area.Right-w-gap,Math.Max(area.Left+gap,point.X-w/2));
   int y=point.Y-area.Top>h+gap?point.Y-h-gap:area.Top+gap;
   final=new Rectangle(x,Math.Min(area.Bottom-h-gap,y),w,h);
   Bounds=frost.Bounds=final;
   int transparency=Math.Max(0,Math.Min(100,app.state.adaptive?app.state.glassAlpha:app.state.alpha));
   if(transparency>45)dark=DarkBehind(final,night);
   Color paper=Hex(dark?"162C26":"F6FAF5");
   Color sample=app.state.adaptive&&app.lastTone!=null?app.toneColor:paper;
   tint=Color.FromArgb(255-(int)Math.Round(2.09*transparency),(paper.R*84+sample.R*16)/100,(paper.G*84+sample.G*16)/100,(paper.B*84+sample.B*16)/100);
   var c=app.compositor;
   ((DesktopInterop)(object)c).CreateDesktopWindowTarget(frost.Handle,false,out surface);
   int yes=1;
   DwmSetWindowAttribute(frost.Handle,17,ref yes,4);
   blur=c.CreateSpriteVisual();clip=c.CreateRoundedRectangleGeometry();
   blur.Clip=c.CreateGeometricClip(clip);blur.Brush=c.CreateHostBackdropBrush();
   blur.Size=clip.Size=new Vector2(w,h);clip.CornerRadius=new Vector2(12*scale);
   blur.Opacity=0;surface.Root=blur;
   AccessibleName="待办菜单";
   timer.Tick+=delegate{Animate();};
   Deactivate+=delegate{Dismiss(-1);};
   FormClosed+=delegate{
    timer.Stop();owner.popup=null;
    if(owner.IsDisposed||owner.Disposing)return;
    if(choice==0){if(showList)owner.Reveal();else owner.Hide();}
    if(choice==1)owner.Close();
   };
  }
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80080;return p;}}
  protected override void Dispose(bool disposing){
   if(disposing&&!released){
    released=true;
    // Frost owns this menu. Detach before disposing it to avoid recursive Form.Dispose.
    if(Owner==frost)Owner=null;
    timer.Dispose();
    if(surface!=null)surface.Dispose();
    if(blur!=null)blur.Dispose();
    if(clip!=null)clip.Dispose();
    frost.Dispose();
   }
   base.Dispose(disposing);
  }
  public void Open(){frost.Show();Show(frost);}
  protected override void OnShown(EventArgs e){
   base.OnShown(e);SetForegroundWindow(Handle);Activate();Start();
  }
  void Start(){if(!released&&!timer.Enabled){clock.Restart();timer.Start();}}
  void Animate(){
   if(released)return;
   double dt=Math.Max(1,clock.Elapsed.TotalMilliseconds);clock.Restart();
   level=Math.Min(1,Math.Max(0,level+dt*(leaving?-1.0/105:1.0/150)));
   if(leaving&&level==0){timer.Stop();Close();return;}
   double fade=1-Math.Pow(1-level,3);
   blur.Opacity=(float)fade;
   int pad=(int)Math.Round((1-fade)*3*scale);
   var bounds=Rectangle.Inflate(final,-pad,-pad);
   bounds.Offset(0,pad);
   if(frost.Bounds!=bounds){
    frost.Bounds=bounds;blur.Size=clip.Size=new Vector2(bounds.Width,bounds.Height);
   }
   hover0=Math.Min(1,Math.Max(0,hover0+(hot==0?dt:-dt)/100));
   hover1=Math.Min(1,Math.Max(0,hover1+(hot==1?dt:-dt)/100));
   Render(bounds,fade);
   if(level==1&&!leaving&&hover0==(hot==0?1:0)&&hover1==(hot==1?1:0))timer.Stop();
  }
  static GraphicsPath Rounded(float x,float y,float w,float h,float r){
   var path=new GraphicsPath();float d=r*2;
   path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
   path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
   path.CloseFigure();return path;
  }
  void Render(Rectangle bounds,double fade){
   using(var bitmap=new Bitmap(bounds.Width,bounds.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
    using(var g=Graphics.FromImage(bitmap))PaintMenu(g,bounds.Size);
    IntPtr dc=CreateCompatibleDC(IntPtr.Zero),handle=bitmap.GetHbitmap(Color.FromArgb(0)),old=SelectObject(dc,handle);
    try{
     Point pos=bounds.Location,zero=Point.Empty;Size size=bounds.Size;
     uint blend=0x01000000u|((uint)Math.Round(255*fade)<<16);
     UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref zero,0,ref blend,2);
    }finally{SelectObject(dc,old);DeleteObject(handle);DeleteDC(dc);}
   }
  }
  static Color Hex(string s){return ColorTranslator.FromHtml("#"+s);}
  void PaintMenu(Graphics g,Size size){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   g.ScaleTransform(size.Width/92f,size.Height/68f);
   using(var bg=new SolidBrush(tint))
   using(var edge=Rounded(0,0,92,68,12))g.FillPath(bg,edge);
   using(var border=new Pen(Color.FromArgb(dark?40:30,dark?Color.White:Hex("285A47")),.8f))
   using(var edge=Rounded(.5f,.5f,91,67,11.5f))g.DrawPath(border,edge);
   using(var font=new Font("Microsoft YaHei UI",13,FontStyle.Regular,GraphicsUnit.Pixel))
   using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=StringAlignment.Near}){
    for(int i=0;i<2;i++){
     var saved=g.Save();g.TranslateTransform(0,19+30*i);
     double amount=i==0?hover0:hover1;
     Color accent=Hex(i==0?(dark?"A3EACA":"175E49"):(dark?"FFB5A8":"A03F35"));
     using(var fill=new SolidBrush(Color.FromArgb((int)(amount*(dark?34:26)),accent)))
     using(var plate=Rounded(4,-14,84,28,8))g.FillPath(fill,plate);
     if(pressed==i){g.TranslateTransform(2,0);g.ScaleTransform(.96f,.96f);}
     Color ink=hot==i?accent:Hex(dark?"EEF8F3":"1C392F");
     using(var pen=new Pen(ink,1.65f){StartCap=LineCap.Round,EndCap=LineCap.Round})
     using(var brush=new SolidBrush(ink)){
      var icon=g.Save();g.TranslateTransform(-3,0);g.ScaleTransform(.86f,.86f);
      if(i==0){
       g.DrawBezier(pen,22,0,26,-8,35,-8,39,0);
       g.DrawBezier(pen,22,0,26,8,35,8,39,0);
       g.DrawEllipse(pen,28,-2.5f,5,5);
       if(!showList)g.DrawLine(pen,23,-7,38,7);
      }else{
       g.DrawArc(pen,23.5f,-7,14,14,-53,286);
       g.DrawLine(pen,30.5f,-8,30.5f,0);
      }
      g.Restore(icon);g.DrawString(i==1?"退出":showList?"显示":"隐藏",font,brush,new RectangleF(39,-15,48,30),fmt);
     }
     g.Restore(saved);
    }
   }
  }
  int Hit(Point p){float y=p.Y*68f/Height;return !ClientRectangle.Contains(p)||y<4||y>=64?-1:y<34?0:1;}
  void Hover(int i){if(hot!=i){hot=i;Cursor=i<0?Cursors.Default:Cursors.Hand;Start();}}
  protected override void OnMouseMove(MouseEventArgs e){Hover(Hit(e.Location));}
  protected override void OnMouseLeave(EventArgs e){Hover(-1);}
  protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){pressed=Hit(e.Location);Start();}}
  protected override void OnMouseUp(MouseEventArgs e){
   int i=Hit(e.Location);
   if(e.Button==MouseButtons.Left&&pressed==i&&i>=0)Dismiss(i);
   pressed=-1;Start();
  }
  protected override bool ProcessCmdKey(ref Message msg,Keys key){
   if(key==Keys.Escape){Dismiss(-1);return true;}
   if(key==Keys.Up||key==Keys.Down||key==Keys.Tab){Hover(hot<0?(key==Keys.Up?1:0):1-hot);return true;}
   if(key==Keys.Enter||key==Keys.Space){if(hot>=0)Dismiss(hot);return true;}
   return base.ProcessCmdKey(ref msg,key);
  }
  public void Dismiss(int action){if(leaving)return;leaving=true;choice=action;Start();}
 }
 TrayPopup popup;
 void OpenTray(Point point){
  if(popup!=null){popup.Dismiss(-1);return;}
  bool night=state.adaptive&&lastTone!=null?darkGlass:
   Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0;
  popup=new TrayPopup(this,point,night);
  popup.Open();
 }
 void Reveal(){Show();WindowState=FormWindowState.Normal;BringToFront();Activate();web.Focus();}
 void KeepAboveDesktop(){
  if(!ready||state.pin||!Visible||tracking)return;
  IntPtr desktop=GetForegroundWindow();
  if(desktop==IntPtr.Zero||desktop==Handle)return;
  if(desktop!=GetShellWindow()){
   foregroundClass.Clear();
   GetClassName(desktop,foregroundClass,80);
   if(!IsDesktopClass(foregroundClass,"WorkerW")&&!IsDesktopClass(foregroundClass,"Progman"))return;
  }
  if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
  // Show Desktop can raise Explorer above an unminimized tool window.
  IntPtr next=GetWindow(desktop,0);
  for(int i=0;next!=IntPtr.Zero&&i<512;i++,next=GetWindow(next,2)){
   if(next==Handle)return;
   if(next!=desktop)continue;
   if(GetForegroundWindow()==desktop){
    // Explorer may ignore HWND_TOP while Show Desktop is active.
    // Cross the topmost boundary without activating, then immediately drop it.
    SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x0013);
    SetWindowPos(Handle,new IntPtr(-2),0,0,0,0,0x0013);
   }
   break;
  }
 }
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
  tintTimer.Tick+=delegate{RefreshGlass();};
  LocationChanged+=delegate{QueueGlass();};
  SizeChanged+=delegate{Round();SyncViewport();QueueGlass();};
  ResizeEnd+=delegate{Remember();};
  Activated+=delegate{MemoryMode(false);};
  VisibleChanged+=delegate{watch.Enabled=ready&&Visible;MemoryMode(!Visible);QueueGlass();};
  tray.Text=Text;UpdateTrayIcon();
  tray.MouseUp+=delegate(object o,MouseEventArgs e){if(e.Button==MouseButtons.Right)OpenTray(Cursor.Position);};
  tray.MouseDoubleClick+=delegate(object o,MouseEventArgs e){if(e.Button==MouseButtons.Left)Reveal();};
  tray.Visible=true;
  watch.Tick+=delegate{
   if(!Visible)return;
   KeepAboveDesktop();
   if(++memoryTick<4)return;
   memoryTick=0;
   var now=Cursor.Position;
   if(tracking||(now!=lastCursor&&Bounds.Contains(now)))MemoryMode(false);
   else if(idleTicks<12&&++idleTicks==12)MemoryMode(true);
   lastCursor=now;
   // Do not wake the WebView every 15 seconds just to compare dates.
   var day=DateTime.Today;
   if(day!=displayedDay){
    displayedDay=day;
    web.CoreWebView2.PostWebMessageAsJson("{\"dayChanged\":true}");
   }
  };
  FormClosed+=delegate{watch.Stop();tintTimer.Dispose();if(popup!=null)popup.Dispose();var small=tray.Icon;tray.Dispose();small.Dispose();Remember();ready=false;};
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
     string message=a.TryGetWebMessageAsString();
     if(message==null)return;
     bool saving=message.StartsWith("save\n",StringComparison.Ordinal);
     string cmd=saving?"save":message;
     MemoryMode(false);
     if(cmd=="ready"){
      if(ready)return;
      ready=true;Layer();if(Visible)watch.Start();SyncViewport();core.PostWebMessageAsJson(json.Serialize(state));
      // The embedded UI now owns the rows. The host only uses the settings.
      state.rows=null;
      QueueGlass(true);
     }else if(saving){
      // Both JSON values come from JSON.stringify in the embedded page.
      // Parse just the settings, keep the full snapshot for atomic replacement.
      int split=message.IndexOf('\n',5);
      if(split<=5||split+1>=message.Length||message[split+1]!='{'||message.Length-split-1>json.MaxJsonLength)
       throw new InvalidDataException("保存数据格式或大小异常，已保留原文件。");
      State next=json.Deserialize<State>(message.Substring(5,split-5));
      if(next.boot!=state.boot)Startup(next.boot);
      Write(dataFile,message.Substring(split+1));
      bool toggle=state.adaptive!=next.adaptive;
      bool changed=state.pin!=next.pin;state=next;if(changed)Layer(true);
      if(toggle){lastTone=null;wallpaper=null;QueueGlass(true);}
     }else if(cmd=="move"||cmd=="resize"){
      BeginTracking(cmd=="resize");
     }else if(cmd=="track"||cmd=="end"){
      Track(cmd=="end");
     }
    }catch(Exception ex){
     core.PostWebMessageAsJson(json.Serialize(new{error=true,boot=Boot()}));Fail(ex);
    }
   };
   using(var input=typeof(Jade).Assembly.GetManifestResourceStream("ui.gz"))
   using(var unpack=new System.IO.Compression.GZipStream(input,System.IO.Compression.CompressionMode.Decompress))
   using(var r=new StreamReader(unpack)){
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
