using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Xml.Serialization;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Flow")]
[assembly: System.Reflection.AssemblyDescription("Hotkey launcher for Windows 10 and Windows 11")]
[assembly: System.Reflection.AssemblyProduct("Flow")]
[assembly: System.Reflection.AssemblyVersion("1.4.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.4.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.4.0")]

namespace FlowKeys {
    [Serializable]
    public class Binding {
        public string Name { get; set; }
        public string Target { get; set; }
        public string Arguments { get; set; }
        public uint Modifiers { get; set; }
        public int Key { get; set; }
        public bool Disabled { get; set; }
        public string Shortcut { get { return Hotkeys.Format(Modifiers, Key); } }
        public override string ToString(){return Name??"";}
    }

    static class L {
        static readonly string FilePath=Path.Combine(Program.Data,"language.txt");
        internal static bool English {get;private set;}
        internal static string T(string ru,string en){return English?en:ru;}
        internal static void Initialize(){
            English=!String.Equals(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,"ru",StringComparison.OrdinalIgnoreCase);
            try{
                if(File.Exists(FilePath)){
                    string value=File.ReadAllText(FilePath).Trim();
                    if(value=="en"||value=="ru")English=value=="en";
                }
            }catch{}
        }
        internal static void Toggle(){
            bool next=!English;
            Directory.CreateDirectory(Program.Data);
            string temp=FilePath+".tmp";
            File.WriteAllText(temp,next?"en":"ru");
            if(File.Exists(FilePath))File.Replace(temp,FilePath,null);else File.Move(temp,FilePath);
            English=next;
        }
    }

    static class Program {
        internal static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"FlowKeys");
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string title);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd,int message,IntPtr wp,IntPtr lp);
        internal const int ShowMessage=0x8000+81;
        [STAThread] static void Main(string[] args) {
            L.Initialize();
            bool first;
            using(var mutex=new System.Threading.Mutex(true,"Local\\FlowKeys-v1",out first)) {
                if(!first) {
                    var hwnd=FindWindow(null,"Flow");
                    if(hwnd!=IntPtr.Zero)PostMessage(hwnd,ShowMessage,IntPtr.Zero,IntPtr.Zero);
                    else MessageBox.Show(L.T("Flow уже работает. Откройте его через значок в трее.","Flow is already running. Open it from the system tray."),"Flow");
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException+=(s,e)=>Report(e.Exception);
                try { Application.Run(new Dashboard(args.Contains("--background"))); }
                catch(Exception e){Report(e);}
            }
        }
        static void Report(Exception e) {
            try {Directory.CreateDirectory(Data);File.AppendAllText(Path.Combine(Data,"errors.log"),DateTime.Now+"\r\n"+e+"\r\n");}catch{}
            MessageBox.Show(L.T("Ошибка Flow: ","Flow error: ")+e.Message+L.T("\nЖурнал: %APPDATA%\\FlowKeys\\errors.log","\nLog: %APPDATA%\\FlowKeys\\errors.log"),"Flow",MessageBoxButtons.OK,MessageBoxIcon.Error);
        }
    }

    static class Hotkeys {
        internal const uint Alt=1,Ctrl=2,Shift=4,Win=8;
        internal static readonly string[] Names=MakeNames();
        static string[] MakeNames(){
            var a=new List<string>();
            for(char c='A';c<='Z';c++)a.Add(c.ToString());
            for(char c='0';c<='9';c++)a.Add(c.ToString());
            for(int i=1;i<=24;i++)a.Add("F"+i);
            a.AddRange(new[]{"Space","Tab","Enter","Escape","Insert","Delete","Home","End","PageUp","PageDown","Left","Right","Up","Down","NumPad0","NumPad1","NumPad2","NumPad3","NumPad4","NumPad5","NumPad6","NumPad7","NumPad8","NumPad9"});
            return a.ToArray();
        }
        internal static int Parse(string name){
            if(String.IsNullOrEmpty(name))return 0;
            if(name.Length==1)return name[0];
            Keys k;return Enum.TryParse<Keys>(name,true,out k)?(int)k:0;
        }
        internal static string Name(int key){return Names.FirstOrDefault(x=>Parse(x)==key)??((Keys)key).ToString();}
        internal static string Format(uint mods,int key){
            var parts=new List<string>();
            if((mods&Ctrl)!=0)parts.Add("Ctrl");
            if((mods&Alt)!=0)parts.Add("Alt");
            if((mods&Shift)!=0)parts.Add("Shift");
            if((mods&Win)!=0)parts.Add("Win");
            if(key!=0)parts.Add(Name(key));
            return String.Join(" + ",parts.ToArray());
        }
    }

    static class Style {
        internal static readonly Color Bg=Color.FromArgb(15,14,21), Panel=Color.FromArgb(26,24,36), Field=Color.FromArgb(35,28,47), Line=Color.FromArgb(62,54,82), Text=Color.FromArgb(249,244,255), Muted=Color.FromArgb(175,160,197), Accent=Color.FromArgb(195,151,255), Purple=Color.FromArgb(145,76,239), PurpleDeep=Color.FromArgb(101,48,204), Selected=Color.FromArgb(45,33,69), Green=Color.FromArgb(157,226,194), Red=Color.FromArgb(255,139,174);
        internal static readonly Font Body=new Font("Segoe UI",10), Small=new Font("Segoe UI",9), Bold=new Font("Segoe UI",11,FontStyle.Bold), Heading=new Font("Segoe UI",24,FontStyle.Bold);
        internal static Label Label(string t,int x,int y,int w,int h,Font f,Color color){
            return new Label{Text=t,Location=new Point(x,y),Size=new Size(w,h),Font=f,ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
        }
        internal static Button Button(string t,int x,int y,int w,int h,EventHandler click,bool primary=false){
            var b=new NeonButton(primary){Text=t,Location=new Point(x,y),Size=new Size(w,h),Font=primary?Bold:Body,Cursor=Cursors.Hand};
            if(click!=null)b.Click+=click;return b;
        }
        internal static TextBox Box(int x,int y,int w){
            return new TextBox{Location=new Point(x,y),Width=w,Font=Body,BackColor=Field,ForeColor=Text,BorderStyle=BorderStyle.FixedSingle};
        }
        internal static CheckBox Check(string t,int x,int y,int w){
            return new SwitchBox{Text=t,Location=new Point(x,y),Size=new Size(w,28),Font=Body,ForeColor=Text,BackColor=Bg};
        }
        internal static void Setup(Form f,string title,int w,int h){
            f.Text=title;f.BackColor=Bg;f.ForeColor=Text;f.Font=Body;f.StartPosition=FormStartPosition.CenterParent;f.AutoScaleMode=AutoScaleMode.Font;f.ClientSize=new Size(w,h);
            f.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application;
            f.HandleCreated+=delegate{DarkTitle(f.Handle);};
        }
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
        [StructLayout(LayoutKind.Sequential)] struct Margins {internal int Left,Right,Top,Bottom;}
        [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd,ref Margins margins);
        static void DarkTitle(IntPtr hwnd){
            try{
                // Windows 10 does not support the Windows 11 system backdrop attribute.
                int build=Environment.OSVersion.Version.Build;
                if(build>=17763){
                    int v=1;
                    if(DwmSetWindowAttribute(hwnd,20,ref v,4)!=0&&build<22000)DwmSetWindowAttribute(hwnd,19,ref v,4);
                }
                if(build>=22621){int noBackdrop=1;DwmSetWindowAttribute(hwnd,38,ref noBackdrop,4);}
                var margins=new Margins();DwmExtendFrameIntoClientArea(hwnd,ref margins);
            }catch{}
        }
        internal static ContextMenuStrip Menu(){
            return new ContextMenuStrip{BackColor=Panel,ForeColor=Text,Renderer=new VioletMenuRenderer(),ShowImageMargin=false,Font=Body};
        }
        internal static GraphicsPath Rounded(Rectangle r,int radius) {
            radius=Math.Max(1,Math.Min(radius,Math.Min(r.Width,r.Height)/2));int d=radius*2;var p=new GraphicsPath();
            p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
        }
        internal static void RoundFill(Graphics g,Rectangle rect,int radius,Color color){using(var p=Rounded(rect,radius))using(var b=new SolidBrush(color))g.FillPath(b,p);}
        internal static void DrawText(Graphics g,string value,Font font,Color color,Rectangle rect,TextFormatFlags alignment=TextFormatFlags.Left){
            TextRenderer.DrawText(g,value??"",font,rect,color,alignment|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
        }
    }

    class OpaqueForm : Form {
        protected static void RoundList(ListBox list){
            if(list.Width<25||list.Height<25)return;
            using(var path=Style.Rounded(new Rectangle(0,0,list.Width,list.Height),12)){
                var old=list.Region;list.Region=new Region(path);if(old!=null)old.Dispose();
            }
        }
        internal OpaqueForm(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);}
        protected override void OnPaintBackground(PaintEventArgs e){using(var brush=new SolidBrush(Style.Bg))e.Graphics.FillRectangle(brush,ClientRectangle);}
    }
    sealed class NeonButton : Button {
        readonly bool primary;
        bool hover,down;
        internal NeonButton(bool main){
            primary=main;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;
            BackColor=Style.Bg;ForeColor=Style.Text;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnSizeChanged(EventArgs e){
            base.OnSizeChanged(e);
            if(Width>4&&Height>4){
                using(var p=Style.Rounded(new Rectangle(0,0,Width,Height),9)){
                    var old=Region;Region=new Region(p);if(old!=null)old.Dispose();
                }
            }
        }
        protected override void OnPaintBackground(PaintEventArgs e){}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var baseBrush=new SolidBrush(primary&&Enabled?Style.PurpleDeep:Style.Field))g.FillRectangle(baseBrush,ClientRectangle);
            if(Width<4||Height<4)return;
            var r=new Rectangle(1,1,Width-3,Height-3);
            using(var path=Style.Rounded(r,9)){
                if(primary&&Enabled){
                    Color a=down?Style.PurpleDeep:(hover?Color.FromArgb(158,83,247):Style.Purple);
                    Color b=down?Style.PurpleDeep:(hover?Color.FromArgb(123,54,213):Style.PurpleDeep);
                    using(var brush=new LinearGradientBrush(r,a,b,0f))g.FillPath(brush,path);
                    using(var pen=new Pen(hover||Focused?Style.Accent:Color.FromArgb(164,102,241)))g.DrawPath(pen,path);
                }else{
                    Color fill=!Enabled?Style.Panel:(down?Style.Selected:(hover?Style.Selected:Style.Field));
                    using(var brush=new SolidBrush(fill))g.FillPath(brush,path);
                    using(var pen=new Pen(Enabled&&(Focused||hover)?Style.Accent:Style.Line))g.DrawPath(pen,path);
                }
            }
            Style.DrawText(g,Text,Font,Enabled?Style.Text:Style.Muted,r,TextFormatFlags.HorizontalCenter);
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;down=false;Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){down=true;Invalidate();}}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);down=false;Invalidate();}
        protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
    }
    sealed class VioletMenuColors : ProfessionalColorTable {
        public override Color ToolStripDropDownBackground{get{return Style.Panel;}}
        public override Color MenuBorder{get{return Style.Line;}}
        public override Color MenuItemBorder{get{return Style.Accent;}}
        public override Color MenuItemSelected{get{return Style.Selected;}}
        public override Color MenuItemSelectedGradientBegin{get{return Style.Selected;}}
        public override Color MenuItemSelectedGradientEnd{get{return Style.Selected;}}
        public override Color ImageMarginGradientBegin{get{return Style.Panel;}}
        public override Color ImageMarginGradientMiddle{get{return Style.Panel;}}
        public override Color ImageMarginGradientEnd{get{return Style.Panel;}}
        public override Color SeparatorDark{get{return Style.Line;}}
        public override Color SeparatorLight{get{return Style.Panel;}}
    }
    sealed class VioletMenuRenderer : ToolStripProfessionalRenderer {
        internal VioletMenuRenderer():base(new VioletMenuColors()){RoundedEdges=false;}
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){e.TextColor=e.Item.Enabled?Style.Text:Style.Muted;base.OnRenderItemText(e);}
    }

    static class ShellIcons {
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct ShellFileInfo {
            internal IntPtr IconHandle;internal int IconIndex;internal uint Attributes;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] internal string DisplayName;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)] internal string TypeName;
        }
        [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string path,uint attributes,out ShellFileInfo info,uint size,uint flags);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr hIcon);
        [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern uint ExtractIconEx(string file,int index,out IntPtr large,out IntPtr small,uint count);
        static Icon Extract(string path,int index){
            IntPtr big=IntPtr.Zero,small=IntPtr.Zero;
            try{
                if(!File.Exists(path))return null;
                if(ExtractIconEx(path,index,out big,out small,1)==0)return null;
                var h=big!=IntPtr.Zero?big:small;
                if(h==IntPtr.Zero)return null;
                using(var borrowed=Icon.FromHandle(h))return (Icon)borrowed.Clone();
            }catch{return null;}
            finally{if(big!=IntPtr.Zero)DestroyIcon(big);if(small!=IntPtr.Zero&&small!=big)DestroyIcon(small);}
        }
        static Icon ShortcutIcon(string path){
            object shell=null,link=null;
            try{
                var t=Type.GetTypeFromProgID("WScript.Shell");if(t==null)return null;
                shell=Activator.CreateInstance(t);
                link=shell.GetType().InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,null,shell,new object[]{path});
                string location=link.GetType().InvokeMember("IconLocation",System.Reflection.BindingFlags.GetProperty,null,link,null) as string;
                if(!String.IsNullOrWhiteSpace(location)){
                    int comma=location.LastIndexOf(',');int index=0;
                    string iconFile=location;
                    if(comma>=0){iconFile=location.Substring(0,comma);Int32.TryParse(location.Substring(comma+1),out index);}
                    var icon=Extract(Environment.ExpandEnvironmentVariables(iconFile.Trim().Trim('"')),index);
                    if(icon!=null)return icon;
                }
                string target=link.GetType().InvokeMember("TargetPath",System.Reflection.BindingFlags.GetProperty,null,link,null) as string;
                if(!String.IsNullOrWhiteSpace(target)){
                    string real=Environment.ExpandEnvironmentVariables(target);
                    var icon=Extract(real,0);if(icon!=null)return icon;
                }
            }catch{}
            finally{try{if(link!=null&&Marshal.IsComObject(link))Marshal.ReleaseComObject(link);}catch{}try{if(shell!=null&&Marshal.IsComObject(shell))Marshal.ReleaseComObject(shell);}catch{}}
            return null;
        }
        internal static Icon Load(string path){
            if(String.IsNullOrWhiteSpace(path))return null;
            try{
                string p=Environment.ExpandEnvironmentVariables(path);
                if(!File.Exists(p)&&!Directory.Exists(p))return null;
                if(String.Equals(Path.GetExtension(p),".lnk",StringComparison.OrdinalIgnoreCase)){
                    var icon=ShortcutIcon(p);if(icon!=null)return icon;
                }
                ShellFileInfo info;
                var result=SHGetFileInfo(p,0,out info,(uint)Marshal.SizeOf(typeof(ShellFileInfo)),0x100);
                if(info.IconHandle!=IntPtr.Zero){
                    try{using(var borrowed=Icon.FromHandle(info.IconHandle)){return (Icon)borrowed.Clone();}}
                    finally{DestroyIcon(info.IconHandle);}
                }
                if(result==IntPtr.Zero&&File.Exists(p))return Icon.ExtractAssociatedIcon(p);
            }catch{}
            return null;
        }
    }

    class Dashboard : OpaqueForm {
        [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint key);
        [DllImport("user32.dll",SetLastError=true)] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
        const int WmHotkey=0x0312;
        readonly string file=Path.Combine(Program.Data,"bindings.xml");
        readonly List<Binding> bindings=new List<Binding>();
        readonly Dictionary<int,Binding> registered=new Dictionary<int,Binding>();
        readonly HashSet<Binding> conflicts=new HashSet<Binding>();
        readonly Dictionary<string,Icon> appIcons=new Dictionary<string,Icon>(StringComparer.OrdinalIgnoreCase);
        int nextId=100, dialogDepth, fittedCount=-1;
        bool paused, exiting, blockSave, syncing, background;
        ListBox list;
        TextBox search;
        Label info, empty, count, section;
        Button add, pause, language;
        InputFrame searchField;
        ToolTip rowTip;
        CheckBox startup;
        NotifyIcon tray;
        ToolStripMenuItem trayPause, rowToggle;
        ContextMenuStrip rowMenu;
        Binding menuBinding;
        internal Dashboard(bool bg){
            background=bg;Style.Setup(this,"Flow",600,310);StartPosition=FormStartPosition.CenterScreen;
            MinimumSize=SizeFromClientSize(new Size(540,276));
            Build();
            LoadBindings();
            SetupTray();
            IntPtr h=Handle;
            RegisterAll();
            RefreshList(null);
            syncing=true;startup.Checked=StartupOn();syncing=false;
            ReportState();
            FormClosing+=OnDashboardClosing;
            Resize+=delegate{if(WindowState==FormWindowState.Minimized){Hide();return;}Arrange();};
            Shown+=delegate{if(background)Hide();};
        }
        void Build(){
            Controls.Add(Style.Label("Flow",20,9,180,46,Style.Heading,Style.Accent));
            count=Style.Label("",22,53,270,24,Style.Small,Style.Accent);Controls.Add(count);
            add=Style.Button(L.T("+  Новый бинд","+  New binding"),0,16,155,40,delegate{OpenEditor(null);},true);Controls.Add(add);
            language=Style.Button(L.T("RU","EN"),0,16,56,40,delegate{ChangeLanguage();});Controls.Add(language);
            var searchBox=new InputFrame(20,86,400,L.T("Поиск по приложению или клавишам","Search apps or hotkeys"),true);
            searchField=searchBox;search=searchBox.Edit;
            search.TextChanged+=delegate{RefreshList(Selected());};Controls.Add(searchField);
            pause=Style.Button(L.T("Пауза","Pause"),0,88,112,38,delegate{TogglePause();});Controls.Add(pause);
            section=Style.Label(L.T("Мои бинды","My bindings"),20,132,250,22,Art.Cap,Style.Muted);Controls.Add(section);
            list=new ListBox{Location=new Point(20,158),DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=64,IntegralHeight=false,BorderStyle=BorderStyle.None,BackColor=Style.Panel,ForeColor=Style.Text,Font=Style.Body,SelectionMode=SelectionMode.One};
            list.DrawItem+=DrawRow;
            list.MouseClick+=delegate(object s,MouseEventArgs e){
                if(e.Button!=MouseButtons.Left)return;
                int index=list.IndexFromPoint(e.Location);if(index<0)return;
                list.SelectedIndex=index;var row=list.GetItemRectangle(index);
                if(MenuHit(row).Contains(e.Location)){ShowMenu(list,new Point(MenuHit(row).Left,row.Bottom));return;}
                if(RunHit(row).Contains(e.Location)){Launch(Selected());return;}
            };
            list.MouseDoubleClick+=delegate(object s,MouseEventArgs e){
                int index=list.IndexFromPoint(e.Location);if(index<0||e.Button!=MouseButtons.Left)return;
                var row=list.GetItemRectangle(index);
                if(!MenuHit(row).Contains(e.Location)&&!RunHit(row).Contains(e.Location))OpenEditor((Binding)list.Items[index]);
            };
            list.KeyDown+=delegate(object s,KeyEventArgs e){if(e.KeyCode==Keys.Enter&&Selected()!=null){OpenEditor(Selected());e.Handled=true;}else if(e.KeyCode==Keys.Delete&&Selected()!=null){Delete(Selected());e.Handled=true;}else if(e.KeyCode==Keys.F10&&Selected()!=null){var row=list.GetItemRectangle(list.SelectedIndex);ShowMenu(list,new Point(row.Right-80,row.Bottom));e.Handled=true;}};
            list.MouseDown+=delegate(object s,MouseEventArgs e){if(e.Button==MouseButtons.Right){int i=list.IndexFromPoint(e.Location);if(i>=0){list.SelectedIndex=i;ShowMenu(list,e.Location);}}};
            Controls.Add(list);
            rowTip=new ToolTip();rowTip.SetToolTip(list,L.T("Двойной щелчок — изменить · ▶ — открыть · … — действия","Double-click to edit · ▶ to launch · … for actions"));
            rowTip.SetToolTip(language,L.T("Переключить на английский","Switch to Russian"));
            language.AccessibleName=L.T("Переключить на английский","Switch to Russian");
            list.AccessibleDescription=L.T("Enter — изменить; Delete — удалить; F10 — меню действий","Enter to edit; Delete to remove; F10 for actions");
            empty=Style.Label(L.T("Нажмите «Новый бинд», чтобы добавить приложение.","Click “New binding” to add an application."),20,158,560,94,Style.Body,Style.Muted);
            empty.BackColor=Style.Panel;empty.TextAlign=ContentAlignment.MiddleCenter;Controls.Add(empty);
            startup=Style.Check(L.T("Автозапуск","Start with Windows"),0,0,165);startup.CheckedChanged+=ChangeStartup;Controls.Add(startup);
            info=Style.Label("",20,0,400,28,Style.Small,Style.Muted);Controls.Add(info);
            KeyPreview=true;
            KeyDown+=delegate(object s,KeyEventArgs e){if(e.Control&&e.KeyCode==Keys.N){OpenEditor(null);e.SuppressKeyPress=true;}else if(e.Control&&e.KeyCode==Keys.F){search.Focus();e.SuppressKeyPress=true;}};
            Arrange();
        }
        void ChangeLanguage(){
            try{L.Toggle();}
            catch(Exception e){MessageBox.Show(this,L.T("Не удалось сохранить язык: ","Could not save language: ")+e.Message,"Flow",MessageBoxButtons.OK,MessageBoxIcon.Error);return;}
            language.Text=L.T("RU","EN");
            language.AccessibleName=L.T("Переключить на английский","Switch to Russian");
            rowTip.SetToolTip(language,language.AccessibleName);
            add.Text=L.T("+  Новый бинд","+  New binding");
            searchField.SetHint(L.T("Поиск по приложению или клавишам","Search apps or hotkeys"));
            pause.Text=paused?L.T("Продолжить","Resume"):L.T("Пауза","Pause");
            section.Text=L.T("Мои бинды","My bindings");
            startup.Text=L.T("Автозапуск","Start with Windows");startup.Invalidate();
            rowTip.SetToolTip(list,L.T("Двойной щелчок — изменить · ▶ — открыть · … — действия","Double-click to edit · ▶ to launch · … for actions"));
            list.AccessibleDescription=L.T("Enter — изменить; Delete — удалить; F10 — меню действий","Enter to edit; Delete to remove; F10 for actions");
            var menu=tray.ContextMenuStrip;
            menu.Items[0].Text=L.T("Открыть Flow","Open Flow");
            menu.Items[1].Text=L.T("Новый бинд","New binding");
            trayPause.Text=paused?L.T("Возобновить бинды","Resume bindings"):L.T("Приостановить бинды","Pause bindings");
            menu.Items[4].Text=L.T("Выход","Exit");
            if(rowMenu!=null){
                rowMenu.Items[0].Text=L.T("Открыть приложение","Launch application");
                rowMenu.Items[1].Text=L.T("Редактировать","Edit");
                rowMenu.Items[4].Text=L.T("Удалить","Delete");
            }
            RefreshList(Selected());list.Invalidate();ReportState();
        }
        void FitHeight(){
            if(fittedCount==bindings.Count||list==null)return;
            fittedCount=bindings.Count;
            int rows=bindings.Count==0?94:Math.Min(6,bindings.Count)*list.ItemHeight;
            int limit=Math.Max(275,Screen.FromControl(this).WorkingArea.Height-80);
            ClientSize=new Size(Math.Max(ClientSize.Width,540),Math.Min(limit,158+rows+54));
            Arrange();
        }
        void Arrange(){
            if(list==null||info==null)return;
            int w=ClientSize.Width,h=ClientSize.Height;
            if(w<360||h<235)return;
            add.Left=w-20-add.Width;language.Left=add.Left-language.Width-8;pause.Left=w-20-pause.Width;
            searchField.Width=Math.Max(200,w-40-pause.Width-12);
            search.Width=searchField.Width-52;
            list.Size=new Size(w-40,Math.Max(64,h-158-54));
            empty.Bounds=new Rectangle(20,158,w-40,list.Height);
            startup.Left=w-20-startup.Width;startup.Top=h-38;
            info.SetBounds(20,h-38,w-40-startup.Width-12,28);
            RoundList(list);list.Invalidate();
        }
        static Rectangle MenuHit(Rectangle row){return new Rectangle(row.Right-39,row.Top+(row.Height-32)/2,32,32);}
        static Rectangle RunHit(Rectangle row){return new Rectangle(row.Right-76,row.Top+(row.Height-32)/2,32,32);}
        Binding Selected(){return list==null?null:list.SelectedItem as Binding;}
        void RefreshList(Binding keep){
            if(list==null)return;
            foreach(string path in appIcons.Keys.Where(p=>!bindings.Any(b=>String.Equals(b.Target,p,StringComparison.OrdinalIgnoreCase))).ToArray()){
                if(appIcons[path]!=null)appIcons[path].Dispose();appIcons.Remove(path);
            }
            string q=search.Text.Trim();
            list.BeginUpdate();list.Items.Clear();
            foreach(var b in bindings.Where(b=>q.Length==0 || b.Name.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0 || b.Shortcut.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0))list.Items.Add(b);
            if(keep!=null&&list.Items.Contains(keep))list.SelectedItem=keep;
            else if(list.Items.Count>0)list.SelectedIndex=0;
            list.EndUpdate();
            empty.Visible=list.Items.Count==0;empty.Text=bindings.Count==0?L.T("Нажмите «Новый бинд», чтобы добавить приложение.","Click “New binding” to add an application."):L.T("Ничего не найдено.","No results found.");if(empty.Visible)empty.BringToFront();
            count.Text=paused?L.T("Приостановлено","Paused"):L.T("Активно: ","Active: ")+registered.Count+L.T(" из "," of ")+bindings.Count;
            FitHeight();
        }
        Icon AppIcon(string path){
            if(String.IsNullOrEmpty(path))return SystemIcons.Application;
            Icon icon;
            if(appIcons.TryGetValue(path,out icon))return icon??SystemIcons.Application;
            icon=ShellIcons.Load(path);
            appIcons[path]=icon;return icon??SystemIcons.Application;
        }
        void DrawRow(object sender,DrawItemEventArgs e){
            if(e.Index<0||e.Index>=list.Items.Count)return;var b=(Binding)list.Items[e.Index];var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            var r=e.Bounds;
            bool selected=(e.State&DrawItemState.Selected)!=0;
            using(var brush=new SolidBrush(selected?Style.Selected:Style.Panel))g.FillRectangle(brush,r);
            using(var pen=new Pen(Style.Line))g.DrawLine(pen,r.Left+12,r.Bottom-1,r.Right-12,r.Bottom-1);
            if(selected)using(var brush=new SolidBrush(Style.Accent))g.FillRectangle(brush,r.Left,r.Top+8,3,r.Height-16);
            var iconRect=new Rectangle(r.Left+13,r.Top+(r.Height-32)/2,32,32);g.DrawIcon(AppIcon(b.Target),iconRect);
            var runRect=RunHit(r);var menuRect=MenuHit(r);
            Style.RoundFill(g,runRect,7,Style.Field);Style.RoundFill(g,menuRect,7,Style.Field);
            Style.DrawText(g,"▶",Style.Body,Style.Accent,runRect,TextFormatFlags.HorizontalCenter);
            Style.DrawText(g,"···",Style.Bold,Style.Text,menuRect,TextFormatFlags.HorizontalCenter);
            int capLeft=Art.Caps(g,b.Shortcut,new Rectangle(0,r.Top,runRect.Left-14,r.Height),false,b.Disabled);
            bool conflict=conflicts.Contains(b);string sub=b.Disabled?L.T("Отключён","Disabled"):(conflict?L.T("Сочетание занято","Hotkey in use"):(paused?L.T("На паузе","Paused"):L.T("Активен","Active")));
            var col=conflict?Style.Red:(b.Disabled||paused?Style.Muted:Style.Green);
            int nameW=Math.Max(20,capLeft-(r.Left+55)-8);
            Style.DrawText(g,b.Name,Style.Bold,b.Disabled?Style.Muted:Style.Text,new Rectangle(r.Left+55,r.Top+8,nameW,24));
            Style.DrawText(g,sub,Style.Small,col,new Rectangle(r.Left+55,r.Top+33,nameW,18));
        }
        void PostMenuAction(Action<Binding> action){
            var chosen=menuBinding;
            if(chosen==null||IsDisposed||!IsHandleCreated)return;
            BeginInvoke((MethodInvoker)delegate{
                if(!IsDisposed&&bindings.Contains(chosen))action(chosen);
            });
        }
        void ShowMenu(Control control,Point p){
            menuBinding=Selected();if(menuBinding==null)return;
            if(rowMenu==null){
                rowMenu=Style.Menu();
                rowMenu.Items.Add(L.T("Открыть приложение","Launch application"),null,(s,e)=>PostMenuAction(Launch));
                rowMenu.Items.Add(L.T("Редактировать","Edit"),null,(s,e)=>PostMenuAction(OpenEditor));
                rowToggle=(ToolStripMenuItem)rowMenu.Items.Add(L.T("Отключить бинд","Disable binding"),null,(s,e)=>PostMenuAction(ToggleBinding));
                rowMenu.Items.Add(new ToolStripSeparator());
                rowMenu.Items.Add(L.T("Удалить","Delete"),null,(s,e)=>PostMenuAction(Delete));
                Disposed+=delegate{if(rowMenu!=null){rowMenu.Dispose();rowMenu=null;}};
            }
            rowToggle.Text=menuBinding.Disabled?L.T("Включить бинд","Enable binding"):L.T("Отключить бинд","Disable binding");
            if(rowMenu.Visible)rowMenu.Close();rowMenu.Show(control,p);
        }
        void OpenEditor(Binding original){
            if(dialogDepth>0)return;
            using(var editor=new Editor(original)){
                dialogDepth++;
                Binding selection=original;
                bool saved=false;
                UnregisterAll();
                try{
                    editor.OnSave=delegate(Binding b){return Save(original,b);};
                    if(editor.ShowDialog(this)==DialogResult.OK){selection=editor.Result;saved=true;}
                }finally{
                    dialogDepth--;
                    UnregisterAll();RegisterAll();
                    if(saved)search.Clear();RefreshList(selection);
                    ReportState(saved&&conflicts.Count==0?L.T("Бинд сохранён","Binding saved"):null);
                }
            }
        }
        string Save(Binding original,Binding b){
            if(String.IsNullOrWhiteSpace(b.Name))return L.T("Укажите название.","Enter a name.");
            if(!Targets.Valid(b.Target))return L.T("Выберите существующий файл или корректную ссылку.","Choose a valid file or link.");
            if((b.Modifiers&15)==0||b.Key==0)return L.T("Выберите модификатор и клавишу.","Choose a modifier and a key.");
            if(bindings.Any(x=>x!=original&&x.Key==b.Key&&x.Modifiers==b.Modifiers))return L.T("Такое сочетание уже есть в Flow.","This hotkey already exists in Flow.");
            int index=original==null?-1:bindings.IndexOf(original);int id=-1;
            var same=original!=null&&original.Key==b.Key&&original.Modifiers==b.Modifiers&&registered.ContainsValue(original)&&!b.Disabled;
            if(same)id=registered.First(x=>Object.ReferenceEquals(x.Value,original)).Key;
            else if(!paused&&!b.Disabled){
                id=nextId++;
                if(!RegisterHotKey(Handle,id,b.Modifiers|0x4000,(uint)b.Key))return L.T("Сочетание занято Windows или другой программой.","Hotkey is in use by Windows or another app.");
            }
            if(index<0){index=bindings.Count;bindings.Add(b);}else bindings[index]=b;
            try{Persist();}catch(Exception e){
                if(original==null)bindings.RemoveAt(index);else bindings[index]=original;
                if(id>=0&&!same)UnregisterHotKey(Handle,id);return L.T("Не удалось сохранить: ","Could not save: ")+e.Message;
            }
            if(original!=null&&!same)Unregister(original);
            conflicts.Remove(original);
            if(id>=0)registered[id]=b;
            return null;
        }
        void ToggleBinding(Binding b){
            var copy=new Binding{Name=b.Name,Target=b.Target,Arguments=b.Arguments,Modifiers=b.Modifiers,Key=b.Key,Disabled=!b.Disabled};
            string error=Save(b,copy);
            if(error!=null){ReportState(error,true);return;}
            RefreshList(copy);ReportState(copy.Disabled?L.T("Бинд отключён","Binding disabled"):L.T("Бинд включён","Binding enabled"));
        }
        void Delete(Binding b){
            if(MessageBox.Show(this,L.T("Удалить бинд «","Delete binding “")+b.Name+L.T("»?","”?"),"Flow",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            int i=bindings.IndexOf(b);bindings.RemoveAt(i);
            try{Persist();}catch(Exception e){bindings.Insert(i,b);ReportState(e.Message,true);return;}
            Unregister(b);conflicts.Remove(b);RefreshList(null);ReportState(L.T("Бинд удалён","Binding deleted"));
        }
        void RegisterAll(){
            if(paused)return;
            foreach(var b in bindings){
                if(b.Disabled)continue;
                int id=nextId++;
                if(b.Key!=0&&(b.Modifiers&15)!=0&&RegisterHotKey(Handle,id,b.Modifiers|0x4000,(uint)b.Key))registered[id]=b;
                else conflicts.Add(b);
            }
        }
        void Unregister(Binding b){foreach(var pair in registered.Where(p=>Object.ReferenceEquals(p.Value,b)).ToArray()){UnregisterHotKey(Handle,pair.Key);registered.Remove(pair.Key);}}
        void UnregisterAll(){foreach(int id in registered.Keys.ToArray())UnregisterHotKey(Handle,id);registered.Clear();conflicts.Clear();nextId=100;}
        void TogglePause(){
            paused=!paused;if(paused)UnregisterAll();else RegisterAll();
            pause.Text=paused?L.T("Продолжить","Resume"):L.T("Пауза","Pause");trayPause.Text=paused?L.T("Возобновить бинды","Resume bindings"):L.T("Приостановить бинды","Pause bindings");
            RefreshList(Selected());ReportState(paused?L.T("Горячие клавиши приостановлены","Hotkeys paused"):L.T("Горячие клавиши активны","Hotkeys active"));
        }
        void ReportState(string text=null,bool error=false){
            if(blockSave){text=L.T("Файл настроек повреждён; сохранение заблокировано.","Settings file is damaged; saving is disabled.");error=true;}
            else if(text==null){text=paused?L.T("Горячие клавиши приостановлены","Hotkeys paused"):(conflicts.Count>0?L.T("Некоторые сочетания заняты. Измените их.","Some hotkeys are in use. Edit them."):L.T("Flow работает в фоне","Flow is running in the background"));error=conflicts.Count>0;}
            info.Text=text;info.ForeColor=error?Style.Red:Style.Muted;info.AccessibleDescription=text;
        }
        void Launch(Binding b){
            try{
                string path=Environment.ExpandEnvironmentVariables(b.Target);
                var p=new ProcessStartInfo{FileName=path,Arguments=b.Arguments??"",UseShellExecute=true};
                if(File.Exists(path))p.WorkingDirectory=Path.GetDirectoryName(Path.GetFullPath(path));
                Process.Start(p);ReportState(L.T("Открыто: ","Launched: ")+b.Name);
            }catch(Exception e){ReportState(L.T("Не удалось открыть: ","Could not launch: ")+b.Name,true);if(!Visible)tray.ShowBalloonTip(3000,"Flow",e.Message,ToolTipIcon.Warning);}
        }
        void LoadBindings(){
            if(!File.Exists(file))return;
            try{using(var fs=File.OpenRead(file)){var data=(List<Binding>)new XmlSerializer(typeof(List<Binding>)).Deserialize(fs);if(data!=null)bindings.AddRange(data.Where(b=>b!=null&&!String.IsNullOrWhiteSpace(b.Name)&&!String.IsNullOrWhiteSpace(b.Target)));}}
            catch(Exception e){blockSave=true;MessageBox.Show(L.T("Не удалось прочитать настройки. Исходный файл сохранён.\n","Could not read settings. Original file preserved.\n")+e.Message,"Flow");}
        }
        void Persist(){
            if(blockSave)throw new IOException(L.T("Сначала восстановите bindings.xml.","Restore bindings.xml first."));
            Directory.CreateDirectory(Program.Data);string temp=file+".tmp";
            using(var fs=File.Create(temp))new XmlSerializer(typeof(List<Binding>)).Serialize(fs,bindings);
            if(File.Exists(file))File.Replace(temp,file,file+".bak");else File.Move(temp,file);
        }
        void SetupTray(){
            tray=new NotifyIcon{Icon=Icon,Text="Flow",Visible=true};
            var menu=Style.Menu();
            menu.Items.Add(L.T("Открыть Flow","Open Flow"),null,(s,e)=>ShowWindow());
            menu.Items.Add(L.T("Новый бинд","New binding"),null,(s,e)=>BeginInvoke((MethodInvoker)delegate{ShowWindow();OpenEditor(null);}));
            trayPause=(ToolStripMenuItem)menu.Items.Add(L.T("Приостановить бинды","Pause bindings"),null,(s,e)=>TogglePause());
            menu.Items.Add(new ToolStripSeparator());menu.Items.Add(L.T("Выход","Exit"),null,(s,e)=>BeginInvoke((MethodInvoker)delegate{exiting=true;Close();}));
            tray.ContextMenuStrip=menu;tray.DoubleClick+=delegate{ShowWindow();};
        }
        void ShowWindow(){if(dialogDepth>0)return;Show();WindowState=FormWindowState.Normal;Activate();}
        void OnDashboardClosing(object sender,FormClosingEventArgs e){
            if(!exiting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();return;}
            UnregisterAll();if(tray!=null){tray.Visible=false;tray.Dispose();}
            foreach(var i in appIcons.Values)if(i!=null)i.Dispose();if(rowTip!=null)rowTip.Dispose();
        }
        protected override void WndProc(ref Message m){
            if(m.Msg==WmHotkey){Binding b;if(!paused&&dialogDepth==0&&registered.TryGetValue(m.WParam.ToInt32(),out b))Launch(b);return;}
            if(m.Msg==Program.ShowMessage){ShowWindow();return;}base.WndProc(ref m);
        }
        string StartupCommand(){return "\""+Application.ExecutablePath+"\" --background";}
        bool StartupOn(){try{using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))return k!=null&&String.Equals(k.GetValue("FlowKeys") as string,StartupCommand(),StringComparison.OrdinalIgnoreCase);}catch{return false;}}
        void ChangeStartup(object sender,EventArgs e){
            if(syncing)return;
            try{using(var k=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){if(startup.Checked)k.SetValue("FlowKeys",StartupCommand());else k.DeleteValue("FlowKeys",false);}ReportState(startup.Checked?L.T("Автозапуск включён","Startup enabled"):L.T("Автозапуск выключен","Startup disabled"));}
            catch(Exception x){syncing=true;startup.Checked=StartupOn();syncing=false;ReportState(x.Message,true);}
        }
    }

    static class Targets {
        internal static bool Valid(string s){
            if(String.IsNullOrWhiteSpace(s))return false;
            string t=Environment.ExpandEnvironmentVariables(s);
            if(File.Exists(t)||Directory.Exists(t))return true;
            Uri u;return Uri.TryCreate(t,UriKind.Absolute,out u)&&(u.Scheme=="http"||u.Scheme=="https"||u.Scheme=="ms-settings"||u.Scheme=="steam");
        }
    }

    static class Art {
        internal static readonly Font Title=new Font("Segoe UI",18f,FontStyle.Bold), Medium=new Font("Segoe UI Semibold",10.5f), Cap=new Font("Segoe UI Semibold",9.5f);
        internal static void Frame(Graphics g,Rectangle r,int radius,Color fill,Color edge){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=Style.Rounded(r,radius))using(var b=new SolidBrush(fill))using(var pen=new Pen(edge)){g.FillPath(b,path);g.DrawPath(pen,path);}
        }
        internal static void Keyboard(Graphics g,int x,int y,Color color){
            using(var p=new Pen(color,1.6f))using(var path=Style.Rounded(new Rectangle(x,y,26,18),4)){
                g.DrawPath(p,path);
                for(int j=0;j<2;j++)for(int i=0;i<5;i++)g.DrawLine(p,x+4+i*4.3f,y+5+j*4,x+5.6f+i*4.3f,y+5+j*4);
                g.DrawLine(p,x+7,y+13,x+19,y+13);
            }
        }
        internal static void Header(Form form,string text){
            var badge=new Panel{Bounds=new Rectangle(24,22,44,44),BackColor=Style.Bg};
            badge.Paint+=delegate(object s,PaintEventArgs e){
                Frame(e.Graphics,new Rectangle(1,1,41,41),12,Style.Selected,Style.Line);
                Keyboard(e.Graphics,9,13,Style.Accent);
            };
            form.Controls.Add(badge);form.Controls.Add(Style.Label(text,80,19,395,49,Title,Style.Text));
        }
        internal static int Caps(Graphics g,string chord,Rectangle r,bool centered,bool dim){
            var keys=chord.Split(new[]{" + "},StringSplitOptions.RemoveEmptyEntries);
            var sizes=keys.Select(k=>Math.Max(30,TextRenderer.MeasureText(k,Cap).Width+12)).ToArray();
            int total=sizes.Sum()+Math.Max(0,keys.Length-1)*7;
            int x=centered?r.Left+(r.Width-total)/2:r.Right-total;
            int first=x;
            for(int i=0;i<keys.Length;i++){
                var cap=new Rectangle(x,r.Top+(r.Height-30)/2,sizes[i],29);
                Style.RoundFill(g,new Rectangle(x,cap.Y+3,cap.Width,cap.Height),7,Color.FromArgb(8,7,13));
                Frame(g,cap,7,dim?Style.Panel:Color.FromArgb(48,38,69),dim?Style.Line:Color.FromArgb(99,76,137));
                Style.DrawText(g,keys[i],Cap,dim?Style.Muted:Style.Text,cap,TextFormatFlags.HorizontalCenter);
                x+=sizes[i]+7;
            }
            return first;
        }
    }
    sealed class InputFrame : Panel {
        internal readonly TextBox Edit;
        readonly bool search;
        string hint;
        internal InputFrame(int x,int y,int w,string placeholder,bool magnifier=false){
            search=magnifier;hint=placeholder;DoubleBuffered=true;BackColor=Style.Bg;
            Bounds=new Rectangle(x,y,w,40);
            Edit=Style.Box(search?38:13,10,w-(search?52:26));Edit.BorderStyle=BorderStyle.None;Edit.BackColor=Style.Panel;
            Edit.AccessibleName=hint;
            Edit.Enter+=delegate{Invalidate();};Edit.Leave+=delegate{Invalidate();};
            Edit.HandleCreated+=delegate{SendMessage(Edit.Handle,0x1501,new IntPtr(1),hint);};
            Controls.Add(Edit);Click+=delegate{Edit.Focus();};
            Resize+=delegate{Edit.Width=Math.Max(30,Width-Edit.Left-13);Invalidate();};
        }
        internal void SetHint(string text){
            hint=text;Edit.AccessibleName=text;
            if(Edit.IsHandleCreated)SendMessage(Edit.Handle,0x1501,new IntPtr(1),hint);
            Invalidate();
        }
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr wp,string lp);
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;Art.Frame(g,new Rectangle(1,1,Width-3,Height-3),11,Style.Panel,Edit.Focused?Style.Accent:Style.Line);
            if(search)using(var pen=new Pen(Style.Muted,1.7f)){g.DrawEllipse(pen,14,12,12,12);g.DrawLine(pen,24,22,29,27);}
        }
    }
    sealed class SwitchBox : CheckBox {
        internal SwitchBox(){DoubleBuffered=true;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Style.Bg);
            Art.Frame(g,new Rectangle(1,4,34,19),9,Checked?Style.Purple:Style.Field,Focused?Style.Accent:Style.Line);
            using(var b=new SolidBrush(Checked?Color.White:Style.Muted))g.FillEllipse(b,Checked?19:4,7,13,13);
            Style.DrawText(g,Text,Style.Small,Checked?Style.Text:Style.Muted,new Rectangle(42,0,Width-42,Height));
        }
        protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);Invalidate();}
    }
    sealed class ActionTile : Button {
        internal Image Preview;
        internal string Primary,Secondary,Chord;
        internal bool Recording,ShortcutMode;
        bool hover;
        internal ActionTile(int y,int height,bool keys){
            ShortcutMode=keys;Bounds=new Rectangle(24,y,464,height);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
            DoubleBuffered=true;BackColor=Style.Bg;Cursor=Cursors.Hand;
            SetStyle(ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Style.Bg);bool active=Recording||Focused||hover;
            Art.Frame(g,new Rectangle(1,1,Width-3,Height-3),14,Recording?Style.Selected:Style.Panel,active?Style.Accent:Style.Line);
            if(ShortcutMode){
                if(Recording||String.IsNullOrEmpty(Chord)){
                    Art.Keyboard(g,Width/2-13,17,Style.Accent);
                    Style.DrawText(g,Recording?L.T("Нажми сочетание клавиш…","Press your hotkey…"):L.T("Записать сочетание","Record hotkey"),Art.Medium,Style.Text,new Rectangle(0,40,Width,28),TextFormatFlags.HorizontalCenter);
                }else{
                    Art.Caps(g,Chord,new Rectangle(0,8,Width,43),true,false);
                    Style.DrawText(g,L.T("Нажми, чтобы изменить","Click to change"),Style.Small,Style.Muted,new Rectangle(0,52,Width,20),TextFormatFlags.HorizontalCenter);
                }
            }else{
                Art.Frame(g,new Rectangle(14,14,42,42),11,Style.Field,Style.Line);
                if(Preview!=null)g.DrawImage(Preview,19,19,32,32);
                else using(var p=new Pen(Style.Accent,1.6f))for(int i=0;i<4;i++)g.DrawRectangle(p,26+(i%2)*11,26+(i/2)*11,7,7);
                Style.DrawText(g,Primary,Art.Medium,Style.Text,new Rectangle(68,11,Width-108,26));
                Style.DrawText(g,Secondary,Style.Small,Style.Muted,new Rectangle(68,36,Width-108,22));
                using(var p=new Pen(Style.Accent,2))g.DrawLines(p,new[]{new Point(Width-26,30),new Point(Width-21,35),new Point(Width-26,40)});
            }
        }
    }
    sealed class KeyModifier : CheckBox {
        bool hover;
        internal KeyModifier(string caption,int x){
            Text=caption;Appearance=Appearance.Button;Bounds=new Rectangle(x,139,68,34);
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Style.Bg;ForeColor=Style.Text;
            Cursor=Cursors.Hand;DoubleBuffered=true;SetStyle(ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnPaintBackground(PaintEventArgs e){}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Style.Bg);
            Art.Frame(g,new Rectangle(1,1,Width-3,Height-3),8,Checked?Style.Selected:(hover?Style.Field:Style.Panel),(Checked||Focused||hover)?Style.Accent:Style.Line);
            Style.DrawText(g,Text,Art.Cap,Checked?Style.Accent:Style.Text,ClientRectangle,TextFormatFlags.HorizontalCenter);
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    }
    sealed class KeySelector : Button {
        string selected;
        bool hover;
        internal event EventHandler SelectedIndexChanged;
        internal string SelectedItem {
            get{return selected;}
            set{
                string next=Hotkeys.Names.Contains(value)?value:null;
                if(selected==next)return;
                selected=next;AccessibleName=L.T("Клавиша: ","Key: ")+(selected??L.T("не выбрана","not selected"));Invalidate();
                var changed=SelectedIndexChanged;if(changed!=null)changed(this,EventArgs.Empty);
            }
        }
        internal KeySelector(){
            Bounds=new Rectangle(300,139,164,34);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
            BackColor=Style.Bg;ForeColor=Style.Text;Cursor=Cursors.Hand;DoubleBuffered=true;
            AccessibleName=L.T("Выбрать клавишу","Choose a key");SetStyle(ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnPaintBackground(PaintEventArgs e){}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Style.Bg);
            Art.Frame(g,new Rectangle(1,1,Width-3,Height-3),8,hover?Style.Selected:Style.Panel,(hover||Focused)?Style.Accent:Style.Line);
            Style.DrawText(g,selected??L.T("Клавиша","Key"),Art.Cap,selected==null?Style.Muted:Style.Text,new Rectangle(11,0,Width-42,Height));
            using(var pen=new Pen(Style.Accent,1.7f)){g.DrawLines(pen,new[]{new Point(Width-25,14),new Point(Width-20,19),new Point(Width-15,14)});}
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void OnClick(EventArgs e){
            base.OnClick(e);
            using(var picker=new KeyPicker(selected))if(picker.ShowDialog(FindForm())==DialogResult.OK)SelectedItem=picker.Result;
        }
    }
    sealed class KeyPicker : OpaqueForm {
        internal string Result;
        readonly string current;
        internal KeyPicker(string selected){
            current=selected;Style.Setup(this,L.T("Выбор клавиши","Key picker"),512,470);
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;ShowInTaskbar=false;
            Controls.Add(Style.Label(L.T("Выбрать клавишу","Choose a key"),24,12,464,38,Art.Title,Style.Text));
            var all=Hotkeys.Names;
            var letters=all.Where(k=>k.Length==1&&k[0]>='A'&&k[0]<='Z').ToArray();
            var digits=all.Where(k=>k.Length==1&&k[0]>='0'&&k[0]<='9').ToArray();
            var function=all.Where(k=>k.Length>1&&k[0]=='F'&&Char.IsDigit(k[1])).ToArray();
            var numpad=all.Where(k=>k.StartsWith("NumPad",StringComparison.Ordinal)).ToArray();
            var special=all.Except(letters).Except(digits).Except(function).Except(numpad).ToArray();
            int y=55;
            y=Group(L.T("Буквы","Letters"),letters,y,13);
            y=Group(L.T("Цифры","Numbers"),digits,y,10);
            y=Group(L.T("Функциональные","Function keys"),function,y,12);
            y=Group(L.T("Навигация и другие","Navigation and other keys"),special,y,6);
            y=Group(L.T("Цифровой блок","Numeric keypad"),numpad,y,10);
            var cancel=Style.Button(L.T("Отмена","Cancel"),24,y+4,120,34,delegate{DialogResult=DialogResult.Cancel;Close();});
            Controls.Add(cancel);CancelButton=cancel;
            int fullHeight=y+52;int limit=Math.Max(300,Screen.FromControl(this).WorkingArea.Height-60);
            ClientSize=new Size(512+(fullHeight>limit?SystemInformation.VerticalScrollBarWidth:0),Math.Min(fullHeight,limit));
            if(fullHeight>limit){AutoScroll=true;AutoScrollMinSize=new Size(0,fullHeight);}
        }
        int Group(string label,string[] keys,int y,int columns){
            Controls.Add(Style.Label(label,24,y,464,22,Art.Cap,Style.Muted));y+=25;
            const int gap=4,height=29;
            int width=(464-(columns-1)*gap)/columns;
            for(int i=0;i<keys.Length;i++){
                string value=keys[i];
                string caption=value.StartsWith("NumPad",StringComparison.Ordinal)?"N"+value.Substring(6):value=="PageUp"?"PgUp":value=="PageDown"?"PgDn":value=="Escape"?"Esc":value;
                var b=Style.Button(caption,24+(i%columns)*(width+gap),y+(i/columns)*(height+gap),width,height,delegate{Result=value;DialogResult=DialogResult.OK;Close();},value==current);
                b.Font=Style.Small;b.AccessibleName=value;Controls.Add(b);
            }
            return y+((keys.Length+columns-1)/columns)*(height+gap)+7;
        }
    }

    class Editor : OpaqueForm {
        internal Func<Binding,string> OnSave;
        internal Binding Result;
        readonly Binding previous;
        readonly ActionTile app,record;
        readonly Panel details;
        readonly TextBox name,target,args;
        readonly Label err;
        readonly Button save,cancel,expand;
        readonly CheckBox[] mods=new CheckBox[4];
        readonly uint[] flags={Hotkeys.Ctrl,Hotkeys.Alt,Hotkeys.Shift,Hotkeys.Win};
        readonly KeySelector key;
        bool expanded;
        string automatic="";
        internal Editor(Binding original){
            previous=original;string title=original==null?L.T("Новый бинд","New binding"):L.T("Изменить бинд","Edit binding");
            Style.Setup(this,title,512,432);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;ShowInTaskbar=false;
            Art.Header(this,title);
            Controls.Add(Style.Label(L.T("Приложение","Application"),24,81,464,22,Art.Cap,Style.Muted));
            app=new ActionTile(109,70,false){AccessibleName=L.T("Выбрать приложение","Choose an application"),AllowDrop=true};
            app.Click+=delegate{Pick();};Controls.Add(app);
            app.DragEnter+=delegate(object s,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
            app.DragDrop+=delegate(object s,DragEventArgs e){var paths=e.Data.GetData(DataFormats.FileDrop) as string[];if(paths!=null&&paths.Length>0)SelectPath(paths[0]);};
            Controls.Add(Style.Label(L.T("Горячие клавиши","Hotkey"),24,195,464,22,Art.Cap,Style.Muted));
            record=new ActionTile(223,82,true){AccessibleName=L.T("Записать сочетание","Record hotkey")};
            record.Click+=delegate{Listen();};record.Leave+=delegate{Stop();};Controls.Add(record);
            expand=Style.Button(L.T("＋  Дополнительно","＋  Advanced"),24,317,178,34,delegate{Expand(!expanded);});Controls.Add(expand);
            details=new Panel{Bounds=new Rectangle(24,355,464,186),BackColor=Style.Bg};Controls.Add(details);
            details.Controls.Add(Style.Label(L.T("Путь к приложению или ссылка","Application path or URL"),0,0,464,21,Style.Small,Style.Muted));
            var pathField=new InputFrame(0,22,464,L.T("Путь или https://…","Path or https://…"));target=pathField.Edit;details.Controls.Add(pathField);
            details.Controls.Add(Style.Label(L.T("Название","Name"),0,65,215,21,Style.Small,Style.Muted));
            details.Controls.Add(Style.Label(L.T("Аргументы запуска","Launch arguments"),229,65,235,21,Style.Small,Style.Muted));
            var nf=new InputFrame(0,87,219,L.T("Автоматически","Automatic"));name=nf.Edit;details.Controls.Add(nf);
            var af=new InputFrame(229,87,235,L.T("Необязательно","Optional"));args=af.Edit;details.Controls.Add(af);
            var names=new[]{"Ctrl","Alt","Shift","Win"};
            for(int i=0;i<4;i++){
                var m=new KeyModifier(names[i],i*75);
                mods[i]=m;details.Controls.Add(m);
            }
            key=new KeySelector();details.Controls.Add(key);
            foreach(var m in mods)m.CheckedChanged+=delegate{UpdateChord();};key.SelectedIndexChanged+=delegate{UpdateChord();};
            err=Style.Label("",24,351,464,25,Style.Small,Style.Red);Controls.Add(err);
            cancel=Style.Button(L.T("Отмена","Cancel"),24,377,120,40,delegate{DialogResult=DialogResult.Cancel;Close();});Controls.Add(cancel);
            save=Style.Button(L.T("Сохранить","Save"),302,377,186,40,delegate{Submit();},true);Controls.Add(save);AcceptButton=save;CancelButton=cancel;
            if(original!=null){target.Text=original.Target;name.Text=original.Name;args.Text=original.Arguments;SetChord(original.Modifiers,original.Key);}
            target.Leave+=delegate{UpdateApp();};name.Leave+=delegate{UpdateApp();};
            UpdateChord();UpdateApp();Expand(false);
            Shown+=delegate{app.Focus();};
            Disposed+=delegate{if(app.Preview!=null)app.Preview.Dispose();};
        }
        void Expand(bool open){
            AutoScrollPosition=Point.Empty;expanded=open;details.Visible=open;expand.Text=open?L.T("−  Дополнительно","−  Advanced"):L.T("＋  Дополнительно","＋  Advanced");
            int extra=open?186:0;
            err.Top=351+extra;cancel.Top=save.Top=377+extra;
            int limit=Math.Max(300,Screen.FromControl(this).WorkingArea.Height-50);
            AutoScroll=false;AutoScrollMinSize=Size.Empty;
            ClientSize=new Size(512+(436+extra>limit?SystemInformation.VerticalScrollBarWidth:0),Math.Min(limit,436+extra));
            if(436+extra>limit){AutoScroll=true;AutoScrollMinSize=new Size(0,436+extra);}
            if(open){
                var area=Screen.FromControl(this).WorkingArea;
                if(Bottom>area.Bottom)Top=Math.Max(area.Top,area.Bottom-Height);
            }
        }
        uint Mods(){uint result=0;for(int i=0;i<4;i++)if(mods[i].Checked)result|=flags[i];return result;}
        int Chosen(){return Hotkeys.Parse(key.SelectedItem as string);}
        void SetChord(uint m,int k){for(int i=0;i<4;i++)mods[i].Checked=(m&flags[i])!=0;key.SelectedItem=Hotkeys.Name(k);UpdateChord();}
        void UpdateChord(){
            record.Chord=Hotkeys.Format(Mods(),Chosen());record.AccessibleName=L.T("Запись клавиш ","Record hotkey ")+record.Chord;
            record.Invalidate();err.Text="";
        }
        void Listen(){record.Focus();record.Recording=true;record.Invalidate();err.Text=L.T("Esc отменяет запись. Win можно выбрать вручную.","Esc cancels recording. Select Win manually.") ;err.ForeColor=Style.Muted;}
        void Stop(){if(!record.Recording)return;record.Recording=false;record.Invalidate();err.Text="";}
        void Error(string text){err.ForeColor=Style.Red;err.Text=text;err.AccessibleDescription=text;}
        protected override bool ProcessCmdKey(ref Message msg,Keys data){
            if(record!=null&&record.Recording){
                Keys k=data&Keys.KeyCode;
                if(k==Keys.Escape&&(data&Keys.Modifiers)==Keys.None){Stop();return true;}
                if(k==Keys.Tab&&(data&Keys.Modifiers)==Keys.None){Stop();return base.ProcessCmdKey(ref msg,data);}
                if(k==Keys.ControlKey||k==Keys.Menu||k==Keys.ShiftKey||k==Keys.LWin||k==Keys.RWin)return true;
                uint m=((data&Keys.Control)!=0?Hotkeys.Ctrl:0)|((data&Keys.Alt)!=0?Hotkeys.Alt:0)|((data&Keys.Shift)!=0?Hotkeys.Shift:0);
                if(mods[3].Checked&&expanded)m|=Hotkeys.Win;
                if(m==0){Error(L.T("Удерживай Ctrl, Alt или Shift вместе с клавишей.","Hold Ctrl, Alt or Shift while pressing a key."));return true;}
                if(!Hotkeys.Names.Contains(Hotkeys.Name((int)k))){Error(L.T("Выбери другую клавишу.","Choose another key."));return true;}
                SetChord(m,(int)k);Stop();save.Focus();return true;
            }
            return base.ProcessCmdKey(ref msg,data);
        }
        string PathValue(){return target.Text.Trim().Trim('"');}
        string AutoName(string path){
            Uri uri;if(Uri.TryCreate(path,UriKind.Absolute,out uri)&&!uri.IsFile)return String.IsNullOrEmpty(uri.Host)?path:uri.Host;
            try{return Path.GetFileNameWithoutExtension(path.TrimEnd(Path.DirectorySeparatorChar));}catch{return "";}
        }
        void UpdateApp(){
            string p=PathValue();
            if(String.IsNullOrWhiteSpace(name.Text)||name.Text==automatic)name.Text=AutoName(p);
            automatic=AutoName(p);
            app.Primary=p.Length==0?L.T("Выбрать приложение","Choose an application"):name.Text;
            app.Secondary=p.Length==0?L.T("Из меню «Пуск» или перетащи сюда ярлык","From Start menu, or drag a shortcut here"):p;
            app.AccessibleName=app.Primary;
            if(app.Preview!=null){app.Preview.Dispose();app.Preview=null;}
            if(p.Length>0)using(var icon=ShellIcons.Load(p)){if(icon!=null)app.Preview=icon.ToBitmap();}
            app.Invalidate();
        }
        void SelectPath(string path){target.Text=path;UpdateApp();if(previous==null||Chosen()==0)Listen();else save.Focus();}
        void Pick(){using(var p=new AppPicker())if(p.ShowDialog(this)==DialogResult.OK)SelectPath(p.SelectedPath);}
        void Submit(){
            Stop();UpdateApp();
            if(!Targets.Valid(PathValue())){Error(L.T("Выбери приложение или добавь ссылку в «Дополнительно».","Choose an app or enter a URL in Advanced."));return;}
            if(Chosen()==0||Mods()==0){Error(L.T("Запиши сочетание с Ctrl, Alt, Shift или Win.","Use Ctrl, Alt, Shift or Win in your hotkey."));return;}
            var b=new Binding{Name=name.Text.Trim(),Target=PathValue(),Arguments=args.Text.Trim(),Modifiers=Mods(),Key=Chosen(),Disabled=previous!=null&&previous.Disabled};
            string error=OnSave(b);if(error!=null){Error(error);return;}
            Result=b;DialogResult=DialogResult.OK;Close();
        }
    }

    static class AppCatalog {
        static readonly HashSet<string> SystemFolders=new HashSet<string>(new[]{
            "Windows System","Windows Administrative Tools","Administrative Tools","Windows Tools","Windows PowerShell","Maintenance","Windows Ease of Access","Accessibility",
            "Служебные — Windows","Служебные - Windows","Администрирование","Инструменты Windows","Средства Windows","Специальные возможности","Обслуживание"
        },StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> SystemNames=new HashSet<string>(new[]{
            "Administrative Tools","Windows Tools","Character Map","Command Prompt","Windows PowerShell","Windows PowerShell ISE","Windows PowerShell (x86)","Windows PowerShell ISE (x86)","Control Panel","Task Manager","Task Scheduler","Registry Editor","Computer Management","Disk Cleanup","Disk Management","Event Viewer","Services","System Configuration","System Information","Resource Monitor","Performance Monitor","Windows Memory Diagnostic","Windows Defender Firewall","Remote Desktop Connection","Recovery Drive","ODBC Data Sources (32-bit)","ODBC Data Sources (64-bit)","Print Management","Component Services","Local Security Policy","Windows Fax and Scan","Steps Recorder","On-Screen Keyboard","Narrator","Magnifier","Windows Speech Recognition","File Explorer","Run","Settings",
            "Администрирование","Средства Windows","Таблица символов","Командная строка","Панель управления","Диспетчер задач","Планировщик заданий","Редактор реестра","Управление компьютером","Очистка диска","Управление дисками","Просмотр событий","Службы","Конфигурация системы","Сведения о системе","Монитор ресурсов","Системный монитор","Средство проверки памяти Windows","Брандмауэр Защитника Windows","Подключение к удаленному рабочему столу","Диск восстановления","Управление печатью","Службы компонентов","Локальная политика безопасности","Факсы и сканирование Windows","Средство записи действий","Экранная клавиатура","Экранный диктор","Экранная лупа","Проводник","Выполнить","Параметры"
        },StringComparer.OrdinalIgnoreCase);
        internal static bool IsSystem(string path){
            string name=Path.GetFileNameWithoutExtension(path);
            if(SystemNames.Contains(name))return true;
            if(name.StartsWith("uninstall",StringComparison.OrdinalIgnoreCase)||name.StartsWith("удаление ",StringComparison.OrdinalIgnoreCase)||name.StartsWith("деинсталляция ",StringComparison.OrdinalIgnoreCase)||name.StartsWith("readme",StringComparison.OrdinalIgnoreCase))return true;
            var parent=Path.GetDirectoryName(path)??"";
            return parent.Split(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar).Any(p=>SystemFolders.Contains(p));
        }
        static void Walk(string root,List<string> result){
            string[] files,dirs;
            try{files=Directory.GetFiles(root,"*.lnk");}catch{files=new string[0];}
            result.AddRange(files);
            try{dirs=Directory.GetDirectories(root);}catch{dirs=new string[0];}
            foreach(var d in dirs){try{if((File.GetAttributes(d)&FileAttributes.ReparsePoint)==0)Walk(d,result);}catch{}}
        }
        internal static List<string> Read(){
            var result=new List<string>();
            foreach(string root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.Programs),Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)})if(Directory.Exists(root))Walk(root,result);
            return result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
    }

    class AppPicker : OpaqueForm {
        internal string SelectedPath;
        readonly List<string> apps;
        readonly Dictionary<string,Icon> icons=new Dictionary<string,Icon>(StringComparer.OrdinalIgnoreCase);
        List<string> visible=new List<string>();
        TextBox q;ListBox list;CheckBox showSystem;Label resultCount,empty;Button choose;
        internal AppPicker(){
            Style.Setup(this,L.T("Выбор приложения","Application picker"),500,568);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;ShowInTaskbar=false;
            Controls.Add(Style.Label(L.T("Приложения","Applications"),20,8,460,44,Art.Title,Style.Text));
            var searchBox=new InputFrame(20,59,460,L.T("Найти приложение","Find an application"),true);q=searchBox.Edit;Controls.Add(searchBox);
            showSystem=Style.Check(L.T("Показать системные","Show system apps"),20,111,250);showSystem.CheckedChanged+=delegate{Filter();};Controls.Add(showSystem);
            resultCount=Style.Label("",300,112,180,25,Style.Small,Style.Muted);resultCount.TextAlign=ContentAlignment.MiddleRight;Controls.Add(resultCount);
            list=new ListBox{Location=new Point(20,148),Size=new Size(460,352),BackColor=Style.Panel,ForeColor=Style.Text,BorderStyle=BorderStyle.None,IntegralHeight=false,Font=Style.Body,ItemHeight=44,DrawMode=DrawMode.OwnerDrawFixed};
            list.DrawItem+=DrawApp;
            list.SelectedIndexChanged+=delegate{if(choose!=null)choose.Enabled=list.SelectedIndex>=0;};
            Controls.Add(list);RoundList(list);list.DoubleClick+=delegate{Choose();};q.TextChanged+=delegate{Filter();};
            q.KeyDown+=delegate(object s,KeyEventArgs e){if(e.KeyCode==Keys.Down&&list.Items.Count>0){list.Focus();e.SuppressKeyPress=true;}};
            empty=Style.Label(L.T("Приложения не найдены","No applications found"),20,148,460,352,Style.Body,Style.Muted);empty.TextAlign=ContentAlignment.MiddleCenter;Controls.Add(empty);
            var cancel=Style.Button(L.T("Отмена","Cancel"),20,519,104,34,delegate{DialogResult=DialogResult.Cancel;Close();});Controls.Add(cancel);CancelButton=cancel;
            var fileButton=Style.Button(L.T("Из файла…","Browse files…"),134,519,130,34,delegate{ChooseFile();});Controls.Add(fileButton);
            choose=Style.Button(L.T("Выбрать","Select"),316,519,164,34,delegate{Choose();},true);Controls.Add(choose);AcceptButton=choose;
            apps=AppCatalog.Read();
            Filter();Shown+=delegate{q.Focus();};
            Disposed+=delegate{foreach(var icon in icons.Values)if(icon!=null)icon.Dispose();icons.Clear();};
        }
        Icon GetIcon(string path){
            Icon icon;
            if(!icons.TryGetValue(path,out icon)){icon=ShellIcons.Load(path);icons[path]=icon;}
            return icon??SystemIcons.Application;
        }
        void DrawApp(object sender,DrawItemEventArgs e){
            if(e.Index<0||e.Index>=visible.Count)return;
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            var r=e.Bounds;
            bool selected=(e.State&DrawItemState.Selected)!=0;
            using(var b=new SolidBrush(selected?Style.Selected:Style.Panel))g.FillRectangle(b,r);
            if(selected)using(var b=new SolidBrush(Style.Accent))g.FillRectangle(b,r.Left,r.Top+5,3,r.Height-10);
            string path=visible[e.Index];
            g.DrawIcon(GetIcon(path),new Rectangle(r.Left+10,r.Top+(r.Height-28)/2,28,28));
            Style.DrawText(g,Path.GetFileNameWithoutExtension(path),Style.Body,Style.Text,new Rectangle(r.Left+49,r.Top,r.Width-86,r.Height));
            if(selected)Style.DrawText(g,"✓",Style.Bold,Style.Accent,new Rectangle(r.Right-29,r.Top,23,r.Height),TextFormatFlags.HorizontalCenter);
        }
        void Filter(){
            if(apps==null||list==null)return;
            string keep=list.SelectedIndex>=0&&list.SelectedIndex<visible.Count?visible[list.SelectedIndex]:null;
            string query=q.Text.Trim();
            visible=apps.Where(x=>(showSystem.Checked||!AppCatalog.IsSystem(x))&&Path.GetFileNameWithoutExtension(x).IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0)
                .GroupBy(x=>Path.GetFileNameWithoutExtension(x),StringComparer.CurrentCultureIgnoreCase).Select(x=>x.First())
                .OrderBy(x=>Path.GetFileNameWithoutExtension(x),StringComparer.CurrentCultureIgnoreCase).ToList();
            list.BeginUpdate();list.Items.Clear();
            foreach(var p in visible)list.Items.Add(Path.GetFileNameWithoutExtension(p));
            int old=keep==null?-1:visible.IndexOf(keep);
            if(list.Items.Count>0)list.SelectedIndex=old>=0?old:0;
            list.EndUpdate();
            resultCount.Text=L.T("Найдено: ","Found: ")+visible.Count;
            empty.Visible=visible.Count==0;if(empty.Visible)empty.BringToFront();
            choose.Enabled=visible.Count>0;
        }
        void Choose(){if(list.SelectedIndex<0||list.SelectedIndex>=visible.Count)return;SelectedPath=visible[list.SelectedIndex];DialogResult=DialogResult.OK;Close();}
        void ChooseFile(){
            using(var d=new OpenFileDialog{Title=L.T("Выберите программу или ярлык","Choose an application or shortcut"),Filter=L.T("Программы и ярлыки|*.exe;*.lnk;*.bat;*.cmd|Все файлы|*.*","Applications and shortcuts|*.exe;*.lnk;*.bat;*.cmd|All files|*.*"),CheckFileExists=true}){
                if(d.ShowDialog(this)!=DialogResult.OK)return;
                SelectedPath=d.FileName;DialogResult=DialogResult.OK;Close();
            }
        }
    }
}
