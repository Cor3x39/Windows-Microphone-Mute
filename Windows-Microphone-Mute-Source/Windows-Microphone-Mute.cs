using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Forms;
using System.Threading;
using System.IO;
[ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Enumerator { void List(int flow,uint state,out Devices result); }
[ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Devices { void Count(out uint count); void Item(uint n,out Device d); }
[ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Device { void Activate(ref Guid id,uint ctx,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object obj); void Store(); void Id([MarshalAs(UnmanagedType.LPWStr)]out string id); }
[ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Volume {
 void Register(); void Unregister(); void Count(); void Master(); void Scalar(); void Read(); void GetScalar(); void Channel(); void ChannelScalar(); void GetChannel(); void GetChannelScalar();
 void SetMute([MarshalAs(UnmanagedType.Bool)]bool value,ref Guid context);
 void GetMute([MarshalAs(UnmanagedType.Bool)]out bool value);
}
class WindowsMicrophoneMute : Form {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] static extern IntPtr FindWindow(string cls,string name);
 [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point pt);
 [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,int mode);
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")]
 static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int width,int height,uint flags);
 static readonly IntPtr HWND_TOPMOST=new IntPtr(-1);
 const uint SWP_NOSIZE=1, SWP_NOMOVE=2, SWP_NOACTIVATE=16;

 // Explorer can move above another topmost window without moving the tray icon.
 // Only raise our button if the taskbar itself is receiving the click.
 void RestoreClickTarget(){
  if(!Visible || target.IsEmpty || Bounds!=target || menu.Visible)return;
  Point center=new Point(target.Left+target.Width/2,target.Top+target.Height/2);
  IntPtr front=GetAncestor(WindowFromPoint(center),2);
  if(front!=IntPtr.Zero && front!=Handle && front==FindWindow("Shell_TrayWnd",null))
   SetWindowPos(Handle,HWND_TOPMOST,0,0,0,0,SWP_NOMOVE|SWP_NOSIZE|SWP_NOACTIVATE);
 }
 static Rectangle Target(){
  var h=FindWindow("Shell_TrayWnd",null);
  if(h==IntPtr.Zero)return Rectangle.Empty;
  var root=AutomationElement.FromHandle(h);
  var list=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ClassNameProperty,"SystemTray.AccentText"));
  foreach(AutomationElement el in list){
   var c=el.Current;
   if(c.AutomationId!="SystemTrayIcon" || c.IsOffscreen || !(c.Name.StartsWith("Gizlilik Mikrofon",StringComparison.OrdinalIgnoreCase)||c.Name.StartsWith("Privacy Microphone",StringComparison.OrdinalIgnoreCase)))continue;
   var b=c.BoundingRectangle;
   if(b.Width>10 && b.Width<150 && b.Height>10 && b.Height<200)return new Rectangle((int)b.X,(int)b.Y,(int)b.Width,(int)b.Height);
  }
  return Rectangle.Empty;
 }
 static void Free(object o){if(o!=null)Marshal.ReleaseComObject(o);}
 static HashSet<string> changed=new HashSet<string>();
 static bool locked;
 static int total,muted,failed;
 static void Scan(bool restore,bool test){
  total=muted=failed=0;
  Enumerator e=null; Devices ds=null;
  try{
   e=(Enumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
   e.List(1,1,out ds);uint n;ds.Count(out n);total=(int)n;
   for(uint i=0;i<n;i++){
    Device d=null;object v=null;
    try{
     ds.Item(i,out d);string id;d.Id(out id);
     Guid g=typeof(Volume).GUID,ctx=Guid.Empty; d.Activate(ref g,23,IntPtr.Zero,out v);
     Volume vol=(Volume)v;bool m;vol.GetMute(out m);
     
     if(locked && !m){vol.SetMute(true,ref ctx);changed.Add(id);}
     if(restore && changed.Contains(id)){vol.SetMute(false,ref ctx);changed.Remove(id);}
     vol.GetMute(out m);if(m)muted++;else if(locked)failed++;
    }catch(Exception ex){failed++;if(test)File.AppendAllText("check.txt",ex.ToString());}
    finally{Free(v);Free(d);}
   }
  }finally{Free(ds);Free(e);}
 }
 NotifyIcon tray=new NotifyIcon();
 ContextMenuStrip menu=new ContextMenuStrip();
 ToolStripItem toggle;
 System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 bool busy,hot;
 Rectangle target;
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x08000080;return cp;}}
 // A flyout can capture the release or put Explorer above our overlay.
 // Route only left presses on the current microphone button. Never do audio
 // or UI Automation work inside the hook, and pass unrelated input through.
 delegate IntPtr MouseProc(int code,IntPtr msg,IntPtr data);
 [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id,MouseProc callback,IntPtr module,uint thread);
 [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
 [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr msg,IntPtr data);
 [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window,int msg,IntPtr wp,IntPtr lp);
 [DllImport("user32.dll")] static extern int GetMessageTime();
 const int WM_PRESS=0x8001, WM_LBUTTONDOWN=0x201, WM_LBUTTONDBLCLK=0x203;
 MouseProc callback;
 IntPtr hook,taskbar;
 int refreshed,lastPress;
 bool pressed;
 void WatchButton(bool enable){
  if(enable && hook==IntPtr.Zero){
   callback=ObserveMouse;
   hook=SetWindowsHookEx(14,callback,GetModuleHandle(null),0);
  }else if(!enable && hook!=IntPtr.Zero && UnhookWindowsHookEx(hook)){
   hook=IntPtr.Zero;
  }
 }
 IntPtr ObserveMouse(int code,IntPtr msg,IntPtr data){
  if(code>=0 && msg==(IntPtr)WM_LBUTTONDOWN && !target.IsEmpty &&
     unchecked((uint)(Environment.TickCount-refreshed))<1800){
   Point pt=new Point(Marshal.ReadInt32(data),Marshal.ReadInt32(data,4));
   if(target.Contains(pt) && !menu.Visible && IsHandleCreated){
    IntPtr top=GetAncestor(WindowFromPoint(pt),2);
    bool shell=top!=IntPtr.Zero && top==taskbar;
    if((shell || top==Handle) && PostMessage(Handle,WM_PRESS,(IntPtr)Marshal.ReadInt32(data,16),IntPtr.Zero) && shell)
     return (IntPtr)1;
   }
  }
  return CallNextHookEx(hook,code,msg,data);
 }
 void Press(int time){
  // The hook and the form can both receive the same physical press.
  if(pressed && unchecked((uint)(time-lastPress))<60)return;
  pressed=true;lastPress=time;Switch();
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312){Switch();return;}
  if(m.Msg==WM_PRESS){Press(m.WParam.ToInt32());return;}
  if(m.Msg==WM_LBUTTONDOWN || m.Msg==WM_LBUTTONDBLCLK){Press(GetMessageTime());return;}
  base.WndProc(ref m);
 }
 WindowsMicrophoneMute(){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;Cursor=Cursors.Hand;BackColor=Color.FromArgb(16,24,39);
  toggle=menu.Items.Add("Sustur",null,delegate{Switch();});
  menu.Items.Add("Mikrofon izinleri",null,delegate{System.Diagnostics.Process.Start("ms-settings:privacy-microphone");});
  menu.Items.Add("Çıkış",null,delegate{if(locked)Switch();WatchButton(false);tray.Dispose();UnregisterHotKey(Handle,1);Application.ExitThread();});
  ContextMenuStrip=menu;tray.ContextMenuStrip=menu;tray.Icon=SystemIcons.Information;
  tray.MouseClick+=delegate(object s,MouseEventArgs a){if(a.Button==MouseButtons.Left)Switch();};

  hot=RegisterHotKey(Handle,1,0x4003,0x4D);
  int ticks=0;
  timer.Interval=150;
  timer.Tick+=delegate{
   if(request.WaitOne(0))OpenPanel();
   RestoreClickTarget();
   if(++ticks>=6){
    ticks=0;
    // Audio enforcement must not wait on Explorer's UI Automation provider.
    if(locked){try{Scan(false,false);}catch{failed++;}}
    RefreshState();
   }
  };
  timer.Start();RefreshState();
 }
 static EventWaitHandle request;
 Form panel;
 Button action;
 Label status;
 void OpenPanel(){
  if(panel==null||panel.IsDisposed){
   panel=new Form{Text="Windows-Microphone-Mute",StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,ClientSize=new Size(350,158),Font=new Font("Segoe UI",10),BackColor=Color.White};
   status=new Label{Bounds=new Rectangle(5,8,340,38),TextAlign=ContentAlignment.MiddleCenter};
   action=new Button{Bounds=new Rectangle(25,50,300,46),FlatStyle=FlatStyle.Flat,ForeColor=Color.White};
   action.Click+=delegate{Switch();};
   panel.Controls.Add(status);panel.Controls.Add(action);
   panel.Controls.Add(new Label{Bounds=new Rectangle(3,101,344,53),TextAlign=ContentAlignment.MiddleCenter,Text=(hot?"Kısayol  Ctrl + Alt + M\n":"")+"Pencereyi kapatsan da program çalışır."});
  }
  UpdatePanel();panel.WindowState=FormWindowState.Normal;panel.Show();panel.TopMost=true;panel.Activate();panel.TopMost=false;
 }
 void UpdatePanel(){
  if(panel==null||panel.IsDisposed)return;
  if(!locked){try{Scan(false,false);}catch{failed++;}}
  status.Text=failed>0?"Bazı girişler denetlenemedi":total==0?"Etkin mikrofon bulunamadı":muted==total?"Tüm girişler sessizde":(total-muted)+" / "+total+" ses girişi açık";
  action.Text=locked?"Susturmayı kaldır":"Tüm mikrofonları sustur";
  action.BackColor=locked?Color.Teal:Color.FromArgb(185,44,63);
 }
 void Switch(){
  locked=!locked;
  try{Scan(!locked,false);}catch{failed++;}
  if(!locked && failed==0)changed.Clear();
  Display();
  if(failed>0)MessageBox.Show("Bazı girişler denetlenemedi. Windows ses ayarlarını kontrol edin.","Windows-Microphone-Mute");
 }
 void RefreshState(){
  if(busy)return;busy=true;
  ThreadPool.QueueUserWorkItem(delegate(object ignored){
   Rectangle rect=Rectangle.Empty;try{rect=Target();}catch{}
   if(IsDisposed)return;
   try{BeginInvoke((Action)delegate{
    busy=false;target=rect;refreshed=Environment.TickCount;
    taskbar=FindWindow("Shell_TrayWnd",null);
    WatchButton(!rect.IsEmpty);
    Display();
   });}catch(InvalidOperationException){}
  });
 }
 void Display(){
  UpdatePanel();toggle.Text=(locked?"Susturmayı kaldır":"Tüm girişleri sustur")+(hot?"   Ctrl+Alt+M":"");
  bool warn=locked && (failed>0||total==0||muted!=total);
  tray.Text=warn?"Mikrofon durumunu kontrol edin":locked?"Mikrofonlar susturuldu":"Mikrofonları sustur";
  var p=new Point(target.Left+target.Width/2,target.Top+target.Height/2);
  IntPtr w=GetAncestor(WindowFromPoint(p),2);
  bool ok=!target.IsEmpty && (w==Handle||w==FindWindow("Shell_TrayWnd",null));
  tray.Icon=warn?SystemIcons.Warning:SystemIcons.Information;tray.Visible=warn||target.IsEmpty;
  if(!ok){Hide();return;}
  Bounds=target;Opacity=locked?1:0.012;if(!Visible)Show();RestoreClickTarget();Invalidate();
 }
 protected override void OnPaint(PaintEventArgs a){
  base.OnPaint(a);if(!locked)return;
  var g=a.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  g.TranslateTransform(Width/2f,Height/2f);float scale=Width/42f;g.ScaleTransform(scale,scale);
  using(var pen=new Pen(Color.FromArgb(255,105,110),1.55f)){
   pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;
   g.DrawArc(pen,-3,-9,6,6,180,180);g.DrawLine(pen,-3,-6,-3,0);g.DrawLine(pen,3,-6,3,0);
   g.DrawArc(pen,-3,-3,6,6,0,180);g.DrawArc(pen,-6,-6,12,12,0,180);g.DrawLine(pen,0,6,0,9);
   g.DrawLine(pen,-8,8,8,-8);
  }
  if(failed>0||total==0)g.DrawString("!",Font,Brushes.Yellow,7,-12);
 }
 [STAThread]static void Main(string[] args){
  SetProcessDPIAware();
  if(args.Length==1 && args[0]=="check"){
   try{Scan(false,true);File.AppendAllText("check.txt",Target()+" inputs="+total+" muted="+muted+" errors="+failed);}
   catch(Exception ex){File.AppendAllText("check.txt",ex.ToString());}return;
  }
  bool first;using(var mutex=new Mutex(true,"Local\\MikrofonDugmesi_v1",out first)){
   request=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\MikrofonPanel_v1");
   bool silent=args.Length>0 && args[0]=="--startup";
   if(!first){if(!silent)request.Set();return;}
   Application.EnableVisualStyles();var app=new WindowsMicrophoneMute();if(!silent)app.OpenPanel();Application.Run();GC.KeepAlive(app);
  }
 }
}



