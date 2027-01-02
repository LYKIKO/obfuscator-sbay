using System.Runtime.InteropServices;
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

class Desktop : Form {
    static readonly string Home = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string DefaultRoot = Path.Combine(Home, "outputs");
    string root = DefaultRoot, source = "", filename = "code.js";
    readonly Pages tabs = new Pages();
    readonly ListView files = new ListView();
    readonly TextBox input = Editor(), output = Editor();
    readonly ComboBox level = Choice("recommended","low","medium","high","extreme");
    readonly ComboBox target = Choice("browser","node"), language = Choice("js","css");
    readonly Label info = new Label(), destination = new Label();
    readonly ProgressBar progress = new ProgressBar();
    readonly Button run = ActionButton("Obfuscate all");
    readonly Button checkUpdate = ActionButton("Check for updates");
    readonly WorkerRuntime runtime=WorkerRuntime.Create();
    readonly Panel settings = new Panel();
    readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    bool busy;

    static TextBox Editor() {
        return new TextBox { Multiline=true, AcceptsReturn=true, AcceptsTab=true, WordWrap=false,
            Font=new Font("Consolas",10), ScrollBars=ScrollBars.Both, MaxLength=0, BackColor=Color.White };
    }
    static ComboBox Choice(params string[] items) {
        var box = new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList };
        box.FormattingEnabled=true;
        box.Format+=delegate(object sender,ListControlConvertEventArgs e){
            var value=(string)e.ListItem;
            e.Value=value=="css"?"CSS":value=="js"?"JS":value=="node"?"Node.js":char.ToUpperInvariant(value[0])+value.Substring(1);
        };
        box.Items.AddRange(items); box.SelectedIndex=0; return box;
    }
    static Button ActionButton(string text) {
        var b = new SoftButton { Text=text, FlatStyle=FlatStyle.Flat, BackColor=Color.White, Cursor=Cursors.Hand };
        b.FlatAppearance.BorderColor=Color.FromArgb(203,211,224); return b;
    }
    static void Place(Control parent, Control child, int x,int y,int w,int h, AnchorStyles extra=0) {
        child.SetBounds(x,y,w,h);
        child.Anchor=AnchorStyles.Top|AnchorStyles.Left|extra;
        parent.Controls.Add(child);
    }
    static Button AddButton(Control parent,string text,int x,int y,int w,EventHandler click) {
        var b=ActionButton(text); Place(parent,b,x,y,w,34); b.Click+=click; return b;
    }
    const AnchorStyles R=AnchorStyles.Right, B=AnchorStyles.Bottom;
    static readonly Color Ink=Color.FromArgb(23,40,58), Muted=Color.FromArgb(83,102,120),
        Accent=Color.FromArgb(0,103,101), Line=Color.FromArgb(214,224,229), Paper=Color.FromArgb(244,247,249);
    class SoftButton : Button {
        public bool Active,Primary,Quiet;
        bool over;
        public SoftButton(){FlatStyle=FlatStyle.Flat; Cursor=Cursors.Hand; DoubleBuffered=true; ResizeRedraw=true;}
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics; g.Clear(Parent.BackColor);
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var fill=Primary?(over?Color.FromArgb(0,83,82):Accent):over?Color.FromArgb(231,243,241):Quiet?Parent.BackColor:Color.White;
            using(var path=new System.Drawing.Drawing2D.GraphicsPath()){
                int w=Width-13,h=Height-13;
                path.AddArc(0,0,12,12,180,90);path.AddArc(w,0,12,12,270,90);
                path.AddArc(w,h,12,12,0,90);path.AddArc(0,h,12,12,90,90);path.CloseFigure();
                using(var brush=new SolidBrush(fill))g.FillPath(brush,path);
                if(!Quiet&&!Primary)using(var edge=new Pen(Line))g.DrawPath(edge,path);
            }
            if(Active)using(var brush=new SolidBrush(Accent))g.FillRectangle(brush,0,Height-3,Width,3);
            TextRenderer.DrawText(g,Text,Font,ClientRectangle,Primary?Color.White:!Enabled?Color.Gray:Active?Accent:Quiet?Muted:Ink,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-4,-4));
        }
    }
    class Pages : Panel {
        int index;
        public int SelectedIndex {get{return index;}set{index=value;Controls[0].Visible=index==0;Controls[1].Visible=index==1;}}
    }
    readonly Panel empty=new Panel();
    readonly SoftButton folderTab=new SoftButton(),singleTab=new SoftButton();
    readonly CheckBox enableJS=new CheckBox {Text="JavaScript",Checked=true};
    readonly CheckBox enableCSS=new CheckBox {Text="CSS",Checked=true};
    ListViewItem[] scanned=new ListViewItem[0];
    readonly Label heading=new Label(),hint=new Label();
    readonly Font strong=new Font("Segoe UI Semibold",10);
    Label Caption(Control parent,string text,int x,int y,int w,int h,bool bold=false){
        var label=new Label {Text=text,ForeColor=bold?Ink:Muted,Font=bold?strong:Font,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
        Place(parent,label,x,y,w,h);return label;
    }
    void Switch(int index){
        if(busy)return;
        tabs.SelectedIndex=index;
        folderTab.Active=index==0;singleTab.Active=index==1;
        folderTab.Invalidate();singleTab.Invalidate();UpdateMode();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==(Keys.Control|Keys.Tab)||key==(Keys.Control|Keys.Shift|Keys.Tab)){Switch(1-tabs.SelectedIndex);return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
    public Desktop() {
        Text="JS & CSS Obfuscator";
        Font=new Font("Segoe UI",10); BackColor=Paper; ForeColor=Ink;
        ClientSize=new Size(1000,666); MinimumSize=new Size(924,630);
        StartPosition=FormStartPosition.CenterScreen;
        var header=new Panel {BackColor=Color.White};
        Place(this,header,0,0,1000,68,R);
        var mark=Caption(header,"{}",28,15,40,38,true);
        mark.AutoEllipsis=false;mark.BackColor=Accent;mark.ForeColor=Color.White;mark.TextAlign=ContentAlignment.MiddleCenter;
        mark.Font=new Font("Consolas",15,FontStyle.Bold);
        Caption(header,"JS & CSS Obfuscator",80,10,254,48,true).Font=new Font("Segoe UI Semibold",15);
        folderTab.Text="Folder";singleTab.Text="Single file";
        folderTab.Quiet=singleTab.Quiet=true;folderTab.Font=singleTab.Font=strong;
        Place(header,folderTab,357,2,106,66);Place(header,singleTab,475,2,118,66);
        folderTab.Click+=delegate{Switch(0);};singleTab.Click+=delegate{Switch(1);};
        var local=Caption(header,"Processed locally",628,16,154,36);
        local.TextAlign=ContentAlignment.MiddleRight;local.Anchor=AnchorStyles.Top|R;
        header.Resize+=delegate{local.Visible=header.Width>=980;};
        Place(header,checkUpdate,802,16,170,36);
        checkUpdate.Anchor=AnchorStyles.Top|R;
        checkUpdate.Click+=async delegate{await CheckUpdate(true);};
        Shown+=async delegate{await CheckUpdate(false);};
        Place(this,tabs,28,90,944,406,R|B);
        var folder=new Panel{BackColor=Color.White,Size=tabs.Size};
        var single=new Panel{BackColor=Color.White,Size=tabs.Size};
        Place(tabs,folder,0,0,944,406,R|B);Place(tabs,single,0,0,944,406,R|B);
        heading.Text="Source files";heading.Font=new Font("Segoe UI Semibold",13);
        heading.TextAlign=ContentAlignment.MiddleLeft;heading.AutoEllipsis=true;heading.UseMnemonic=false;
        Place(folder,heading,20,13,455,36,R);
        var select=AddButton(folder,"Browse folder",786,14,138,PickFolder);select.Anchor=AnchorStyles.Top|R;
        var all=(SoftButton)AddButton(folder,"Select all",568,14,92,delegate{CheckAll(true);});
        var clear=(SoftButton)AddButton(folder,"Clear selection",660,14,118,delegate{CheckAll(false);});
        all.Quiet=clear.Quiet=true;all.Anchor=clear.Anchor=AnchorStyles.Top|R;
        files.View=View.Details;files.FullRowSelect=true;files.CheckBoxes=true;
        files.ShowItemToolTips=true;files.BorderStyle=BorderStyle.None;files.HideSelection=false;
        files.SmallImageList=new ImageList { ImageSize=new Size(1,30) };
        files.Columns.Add("Source file",550);files.Columns.Add("Size",110);files.Columns.Add("Status",220);
        Place(folder,files,20,62,904,272,R|B);
        files.Resize+=delegate{files.Columns[0].Width=Math.Max(240,files.ClientSize.Width-355);};
        files.ItemChecked+=delegate{if(!busy)CountFiles();};
        Place(folder,empty,20,62,904,272,R|B);empty.BringToFront();
        empty.BackColor=Paper;empty.Cursor=Cursors.Hand;empty.Click+=PickFolder;empty.Resize+=delegate{empty.Invalidate();};
        empty.Paint+=delegate(object sender,PaintEventArgs e){
            var g=e.Graphics;int x=empty.Width/2,y=empty.Height/2;
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using(var pen=new Pen(Accent,2)){
                g.DrawPolygon(pen,new[]{new Point(x-30,y-60),new Point(x-8,y-60),new Point(x,y-52),new Point(x+30,y-52),new Point(x+30,y-16),new Point(x-30,y-16)});
                g.DrawLines(pen,new[]{new Point(x-6,y-42),new Point(x-14,y-34),new Point(x-6,y-26)});
                g.DrawLines(pen,new[]{new Point(x+6,y-42),new Point(x+14,y-34),new Point(x+6,y-26)});
                g.DrawLine(pen,x+3,y-44,x-3,y-24);
            }
            TextRenderer.DrawText(g,scanned.Length>0?"No matching files":"Choose a folder to get started",heading.Font,new Rectangle(0,y,empty.Width,34),Ink,TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g,scanned.Length>0?"Change the file types below or choose another folder.":"Scans subfolders for enabled file types",Font,new Rectangle(0,y+34,empty.Width,30),Muted,TextFormatFlags.HorizontalCenter);
        };
        Caption(folder,"Output",20,349,70,36,true).Anchor=AnchorStyles.Left|B;
        destination.AutoEllipsis=true;destination.UseMnemonic=false;destination.ForeColor=Muted;destination.TextAlign=ContentAlignment.MiddleLeft;
        Place(folder,destination,92,349,522,36);destination.Anchor=AnchorStyles.Left|B|R;ShowRoot();
        var choose=AddButton(folder,"Change",630,350,91,delegate {
            var chosen=BrowseFolder("Choose output folder",root);
            if(chosen!=null){root=chosen;ShowRoot();}
        });
        var reset=(SoftButton)AddButton(folder,"Reset",724,350,70,delegate{root=DefaultRoot;ShowRoot();});
        reset.Quiet=true;
        var open=AddButton(folder,"Open folder",798,350,126,delegate{
            try{Directory.CreateDirectory(root);Process.Start("explorer.exe","\""+root+"\"");}
            catch(Exception ex){info.Text=ex.Message;}
        });
        choose.Anchor=reset.Anchor=open.Anchor=B|R;
        Caption(single,"Source",20,14,78,34,true);
        Place(single,language,100,18,82,30);
        AddButton(single,"Open file",194,14,110,PickFile);
        var resultLabel=Caption(single,"Result",480,14,84,34,true);
        AddButton(single,"Copy",710,14,90,delegate{if(output.TextLength>0)Clipboard.SetText(output.Text);}).Anchor=AnchorStyles.Top|R;
        AddButton(single,"Save as...",810,14,114,SaveFile).Anchor=AnchorStyles.Top|R;
        var split=new SplitContainer{Size=new Size(904,322),SplitterDistance=444,SplitterWidth=16};
        Place(single,split,20,64,904,322,R|B);
        split.SplitterMoved+=delegate{resultLabel.Left=Math.Max(315,Math.Min(split.Left+split.SplitterDistance+split.SplitterWidth,single.Width-330));};
        output.ReadOnly=true;
        foreach(var pane in new[]{split.Panel1,split.Panel2}){pane.BackColor=Paper;pane.Padding=new Padding(12);}
        input.BorderStyle=output.BorderStyle=BorderStyle.None;input.BackColor=output.BackColor=Paper;
        input.ForeColor=output.ForeColor=Ink;
        input.Dock=output.Dock=DockStyle.Fill;split.Panel1.Controls.Add(input);split.Panel2.Controls.Add(output);
        input.TextChanged+=delegate{output.Clear();};
        language.SelectedIndexChanged+=delegate{output.Clear();UpdateMode();};
        Place(this,settings,28,510,944,62);settings.Anchor=B|AnchorStyles.Left|R;
        Caption(settings,"JavaScript level",0,12,122,32,true);Place(settings,level,124,15,176,30);
        Caption(settings,"Target",330,12,64,32,true);Place(settings,target,398,15,128,30);
        Place(settings,enableJS,562,12,118,32);
        Place(settings,enableCSS,684,12,76,32);
        enableJS.CheckedChanged+=delegate{FilterFiles();};
        enableCSS.CheckedChanged+=delegate{FilterFiles();};
        hint.Text="CSS is minified with original selectors.";hint.ForeColor=Muted;hint.TextAlign=ContentAlignment.MiddleRight;
        Place(settings,hint,540,12,404,32,R);
        var footer=new Panel{BackColor=Color.White};Place(this,footer,0,584,1000,82);footer.Anchor=B|AnchorStyles.Left|R;
        Place(footer,progress,0,0,1000,4,R);progress.Visible=false;
        Place(footer,info,28,13,718,56,R);info.AutoEllipsis=true;info.UseMnemonic=false;info.ForeColor=Muted;info.TextAlign=ContentAlignment.MiddleLeft;
        Place(footer,run,774,18,198,46);run.Anchor=AnchorStyles.Top|R;
        ((SoftButton)run).Primary=true;run.Font=new Font("Segoe UI Semibold",11);
        run.Click+=async delegate{await RunJobs();};
        FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy){e.Cancel=true;info.Text="Please wait for processing to finish.";}};
        Switch(0);
    }
    void UpdateMode(){
        bool batch=tabs.SelectedIndex==0;
        enableJS.Visible=enableCSS.Visible=batch;
        hint.Visible=!batch && (string)language.SelectedItem=="css";
        level.Enabled=target.Enabled=batch?enableJS.Checked:(string)language.SelectedItem!="css";
        run.Enabled=!batch || enableJS.Checked || enableCSS.Checked;
        run.Text=batch?"Obfuscate all":"Obfuscate";
        progress.Value=0;
        if(batch) CountFiles(); else info.Text="Open a file or paste code on the left.";
    }
    void ShowRoot(){ destination.Text=root; }
    bool Included(ListViewItem item){
        return item.Text.EndsWith(".css",StringComparison.OrdinalIgnoreCase)?enableCSS.Checked:enableJS.Checked;
    }
    void FilterFiles(){
        bool wasBusy=busy;
        busy=true;
        files.BeginUpdate();
        try{
            files.Items.Clear();
            files.Items.AddRange(scanned.Where(Included).ToArray());
        }finally{
            files.EndUpdate();
            busy=wasBusy;
        }
        UpdateMode();
        empty.Invalidate();
    }
    void CountFiles(){
        empty.Visible=files.Items.Count==0;
        files.Visible=files.Items.Count>0;
        heading.Text=files.Items.Count==0?"Source files":Path.GetFileName(source)+"   /   "+files.Items.Count+" files";
        info.Text=!enableJS.Checked&&!enableCSS.Checked?"Enable JavaScript or CSS to continue.":
            files.Items.Count==0 && scanned.Length>0?"No files match the enabled types.":
            files.Items.Count==0?"Files up to 5 MB each":
            files.CheckedItems.Count+" of "+files.Items.Count+" selected. Matching output files will be replaced.";
    }
    void CheckAll(bool value){
        busy=true; foreach(ListViewItem item in files.Items) item.Checked=value;
        busy=false; CountFiles();
    }
    static bool Within(string path,string dir) {
        return (path.TrimEnd('\\')+"\\").StartsWith(dir.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);
    }
    IEnumerable<ListViewItem> Scan(DirectoryInfo dir,string prefix){
        foreach(var entry in dir.EnumerateFileSystemInfos()){
            if((entry.Attributes & FileAttributes.ReparsePoint)!=0) continue;
            var rel=prefix+"/"+entry.Name;
            if(entry is DirectoryInfo){
                if(new[]{"node_modules",".git"}.Contains(entry.Name,StringComparer.OrdinalIgnoreCase) ||
                    Within(entry.FullName,DefaultRoot) || Within(entry.FullName,root) && !Within(source,root)) continue;
                foreach(var child in Scan((DirectoryInfo)entry,rel)) yield return child;
            } else {
                var file=(FileInfo)entry;
                if(!new[]{".js",".cjs",".css"}.Contains(file.Extension.ToLowerInvariant()) ||
                    Path.GetFileNameWithoutExtension(file.Name).EndsWith(".obf",StringComparison.OrdinalIgnoreCase) ||
                    file.Length>5242880) continue;
                yield return new ListViewItem(new[]{rel,file.Length<1024?file.Length+" B":(file.Length/1024.0).ToString("0.#")+" KB","Ready"}) { Tag=file.FullName,Checked=true };
            }
        }
    }
    // Windows Shell file dialog in folder selection mode.
    [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
    class FileOpenDialog {}

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem {
        void BindToHandler();
        void GetParent();
        void GetDisplayName(uint kind, [MarshalAs(UnmanagedType.LPWStr)] out string name);
    }

    [ComImport, Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileDialog {
        [PreserveSig] int Show(IntPtr owner);
        // Unused slots maintain the native IFileDialog method order.
        void SetFileTypes();
        void SetFileTypeIndex();
        void GetFileTypeIndex();
        void Advise();
        void Unadvise();
        void SetOptions(uint flags);
        void GetOptions(out uint flags);
        void SetDefaultFolder(IShellItem folder);
        void SetFolder(IShellItem folder);
        void GetFolder(out IShellItem folder);
        void GetCurrentSelection();
        void SetFileName();
        void GetFileName();
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
        void SetFileNameLabel();
        void GetResult(out IShellItem result);
    }
    [DllImport("shell32.dll", CharSet=CharSet.Unicode, ExactSpelling=true, PreserveSig=false)]
    static extern void SHCreateItemFromParsingName(string path, IntPtr context, ref Guid iid, out IShellItem item);

    string BrowseFolder(string title,string initial){
        const uint PickFolders=0x20, ForceFileSystem=0x40, PathMustExist=0x800, FileSystemPath=0x80058000;
        const int Cancelled=unchecked((int)0x800704C7);
        IFileDialog dialog=null;
        IShellItem start=null,selection=null;
        try{
            dialog=(IFileDialog)new FileOpenDialog();
            uint flags;
            dialog.GetOptions(out flags);
            dialog.SetOptions(flags|PickFolders|ForceFileSystem|PathMustExist);
            dialog.SetTitle(title);
            dialog.SetOkButtonLabel("Select folder");
            if(!String.IsNullOrEmpty(initial)){
                var id=typeof(IShellItem).GUID;
                SHCreateItemFromParsingName(Directory.Exists(initial)?initial:Home,IntPtr.Zero,ref id,out start);
                dialog.SetFolder(start);
            }
            int result=dialog.Show(Handle);
            if(result==Cancelled)return null;
            Marshal.ThrowExceptionForHR(result);
            dialog.GetResult(out selection);
            string path;
            selection.GetDisplayName(FileSystemPath,out path);
            return path;
        }catch(Exception ex){info.Text="Could not browse folders. "+ex.Message;return null;}
        finally{
            if(selection!=null)Marshal.ReleaseComObject(selection);
            if(start!=null)Marshal.ReleaseComObject(start);
            if(dialog!=null)Marshal.ReleaseComObject(dialog);
        }
    }
    async void PickFolder(object sender,EventArgs e){
        var chosen=BrowseFolder("Choose source folder",source);
        if(chosen==null)return;
        var dir=new DirectoryInfo(chosen);
        if(dir.Parent==null || Within(dir.FullName,DefaultRoot)){info.Text="Select a named source folder outside outputs.";return;}
        source=dir.FullName; SetBusy(true); scanned=new ListViewItem[0]; files.Items.Clear(); info.Text="Scanning "+source;
        try {
            var rows=await Task.Run(()=>Scan(dir,dir.Name).ToArray());
            scanned=rows;
            FilterFiles(); if(rows.Length==0) info.Text="No eligible files found. Files over 5 MB and .obf files are skipped.";
        } catch(Exception ex){info.Text=ex.Message;}
        finally {SetBusy(false);}
    }
    void PickFile(object sender,EventArgs e){
        using(var d=new OpenFileDialog {Filter="JavaScript and CSS|*.js;*.cjs;*.css"}){
            if(d.ShowDialog(this)!=DialogResult.OK) return;
            try {
                if(new FileInfo(d.FileName).Length>5242880) throw new Exception("File exceeds 5 MB.");
                input.Text=File.ReadAllText(d.FileName);
                filename=Path.GetFileName(d.FileName);
                language.SelectedIndex=filename.EndsWith(".css",StringComparison.OrdinalIgnoreCase)?1:0;
                info.Text=filename;
            }catch(Exception ex){info.Text=ex.Message;}
        }
    }
    void SaveFile(object sender,EventArgs e){
        if(output.TextLength==0) return;
        using(var d=new SaveFileDialog {FileName=Path.GetFileNameWithoutExtension(filename)+".obf."+(string)language.SelectedItem}){
            if(d.ShowDialog(this)!=DialogResult.OK) return;
            try {File.WriteAllText(d.FileName,output.Text);info.Text="Saved "+d.FileName;}
            catch(Exception ex){info.Text=ex.Message;}
        }
    }
    void SetBusy(bool value){busy=value; progress.Visible=value; checkUpdate.Enabled=settings.Enabled=tabs.Enabled=!value; run.Enabled=!value && (tabs.SelectedIndex!=0||enableJS.Checked||enableCSS.Checked);}
    async Task CheckUpdate(bool manual){
        if(busy)return;
        SetBusy(true);
        progress.Style=ProgressBarStyle.Marquee;
        try{
            info.Text=await runtime.Check(manual,filesChanged=>MessageBox.Show(this,
                "Install updated worker files from github.com/LYKIKO/obfuscator-sbay (main)?\n\n"+
                filesChanged+"\n\nThe worker runs locally and can read your source files.",
                "Update worker",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2
            )==DialogResult.Yes,message=>info.Text=message);
        }catch(Exception ex){
            info.Text=(runtime.DirectoryPath==null?"Setup failed. ":"Update failed. Current worker kept. ")+ex.GetBaseException().Message;
        }finally{
            progress.Style=ProgressBarStyle.Blocks;
            SetBusy(false);
        }
    }
    static async Task<string> WorkerError(Process proc,Task<string> errors){
        // A broken pipe may be reported before Node finishes writing its diagnostic.
        if(await Task.WhenAny(errors,Task.Delay(2000))!=errors)
            return "Lost connection to the Node.js worker. Click Check for updates to repair it.";
        var lines=(await errors).Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
        var reason=lines.FirstOrDefault(s=>s.Contains("Error: ") || s.Contains("FATAL ERROR: ")) ?? lines.FirstOrDefault();
        if(reason!=null && reason.Contains("Cannot find module"))
            return reason+". Click Check for updates to repair dependencies.";
        var exit=proc.HasExited?" (exit code "+proc.ExitCode+")":"";
        return "Node.js worker stopped"+exit+". "+(reason ?? "Click Check for updates to test the worker.");
    }
    async Task RunJobs(){
        bool batch=tabs.SelectedIndex==0;
        var rows=files.CheckedItems.Cast<ListViewItem>().Where(Included).ToArray();
        if(batch && rows.Length==0){info.Text="Select files to process.";return;}
        if(!batch && String.IsNullOrWhiteSpace(input.Text)){info.Text="Enter source code first.";return;}
        if(batch && Within(source,Path.Combine(root,Path.GetFileName(source)))){
            info.Text="Choose another output location to avoid overwriting your source.";return;
        }
        SetBusy(true);
        progress.Value=0; progress.Maximum=batch?rows.Length:1;
        info.Text="Starting obfuscator...";
        try {
            if(runtime.DirectoryPath==null || !File.Exists(Path.Combine(runtime.DirectoryPath,"worker.cjs")))
                throw new FileNotFoundException("Worker unavailable. Click Check for updates to install or repair it.");
            var start=new ProcessStartInfo(WorkerRuntime.FindNode(),"worker.cjs --ready") {
                WorkingDirectory=runtime.DirectoryPath, UseShellExecute=false, CreateNoWindow=true,
                RedirectStandardInput=true, RedirectStandardOutput=true, RedirectStandardError=true,
                StandardOutputEncoding=Encoding.UTF8, StandardErrorEncoding=Encoding.UTF8
            };
            using(var proc=Process.Start(start)){
                var errors=proc.StandardError.ReadToEndAsync();
                ListViewItem row=null;
                try {
                    using(var writer=new StreamWriter(proc.StandardInput.BaseStream,new UTF8Encoding(false))){
                        var startup=proc.StandardOutput.ReadLineAsync();
                        if(await Task.WhenAny(startup,Task.Delay(30000))!=startup)
                            throw new TimeoutException("Worker startup timed out. Check that worker.cjs is up to date.");
                        var ready=await startup;
                        if(ready==null) throw new EndOfStreamException();
                        if(ready!="ready") throw new InvalidDataException("Unexpected response from worker.cjs. Check the project files.");
                        writer.AutoFlush=true;
                        int failed=0;
                        for(int i=0;i<progress.Maximum;i++){
                            row=batch?rows[i]:null;
                            object job;
                            if(batch){
                                row.EnsureVisible(); row.SubItems[2].Text="Processing...";
                                info.Text=(i+1)+" / "+rows.Length+"    "+row.Text;
                                job=new {source=(string)row.Tag,relativePath=row.Text,root,level=(string)level.SelectedItem,target=(string)target.SelectedItem};
                            }else{
                                output.Clear();
                                job=new {code=input.Text,language=(string)language.SelectedItem,level=(string)level.SelectedItem,target=(string)target.SelectedItem};
                            }
                            await writer.WriteLineAsync(json.Serialize(job));
                            string line=await proc.StandardOutput.ReadLineAsync();
                            if(line==null) throw new EndOfStreamException();
                            var response=json.Deserialize<Dictionary<string,string>>(line);
                            bool error=response.ContainsKey("error");
                            string text=response[error?"error":"result"];
                            if(error) failed++;
                            if(batch){
                                row.SubItems[2].Text=row.ToolTipText=text;
                                row.ForeColor=error?Color.Firebrick:Color.SeaGreen;
                            }else if(error) info.Text=text;
                            else { output.Text=text; info.Text="Done. Copy the result or save it to a file."; }
                            progress.Value=i+1;
                        }
                        if(batch) info.Text=(rows.Length-failed)+" saved, "+failed+" failed.   "+Path.Combine(root,Path.GetFileName(source));
                    }
                    return;
                }catch(IOException){
                    // Both an early EOF and a failed write can mean the worker exited.
                }
                info.Text=await WorkerError(proc,errors);
                if(row!=null){
                    row.SubItems[2].Text="Worker stopped";
                    row.ToolTipText=info.Text;
                    row.ForeColor=Color.Firebrick;
                }
            }
        }catch(System.ComponentModel.Win32Exception ex){
            info.Text=ex.NativeErrorCode==2?"Node.js not found. Install Node.js LTS and reopen Obfuscator.":ex.Message;
        }catch(Exception ex){info.Text=ex.Message;}
        finally {SetBusy(false);}
    }
    [STAThread] static void Main(){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Desktop());
    }
}


