using System.Diagnostics;
using System.Text.Json;

partial class Mate:Form {
    static Color Ink=Color.FromArgb(26,43,67),Teal=Color.FromArgb(0,112,104),Red=Color.FromArgb(181,53,47),Muted=Color.FromArgb(84,103,128);
    Catalog cat;
    DataGridView grid=new(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BorderStyle=BorderStyle.None,BackgroundColor=Color.White,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,GridColor=Color.FromArgb(233,239,245),EnableHeadersVisualStyles=false,ColumnHeadersHeight=38};
    Label counts=LabelOf("",11),summary=LabelOf("",10),status=LabelOf("",9),banner=LabelOf("",10);
    TextBox search=new(){PlaceholderText=T("搜索名称或内部名","Name or internal ID"),Width=215},detail=new(){Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=Color.White,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical};
    ComboBox filter=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=130},history=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=260};
    Button toggle=Btn(T("切换状态","Toggle")),undo=Btn(T("撤销上次修改","Undo"));
    string lastId,lastRaw,prevRaw;
    bool refreshing;
    Plugin Pick=>grid.CurrentRow?.Tag as Plugin;
    static Label LabelOf(string t,int size)=>new(){Text=t,Font=new("Microsoft YaHei UI",size),Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
    static Button Btn(string t)=>new(){Text=t,FlatStyle=FlatStyle.Flat,FlatAppearance={BorderSize=0},BackColor=Teal,ForeColor=Color.White,Size=new(122,34),Cursor=Cursors.Hand};
    static FlowLayoutPanel Bar(params Control[] items){
        var b=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty};
        foreach(var i in items){i.Margin=new Padding(0,i is Button?2:6,10,0);b.Controls.Add(i);}
        return b;
    }
    public Mate(){
        Text=T("DalamudMate   ·   卫月助手","DalamudMate   ·   Plugin diagnostics");Font=new("Microsoft YaHei UI",10);
        BackColor=Color.FromArgb(241,245,249);ForeColor=Ink;StartPosition=FormStartPosition.CenterScreen;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new(1190,755);MinimumSize=new(1030,650);
        var main=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=6,Padding=new(18,10,18,8)};
        foreach(int h in new[]{56,46,60,47,0,34})main.RowStyles.Add(new(h==0?SizeType.Percent:SizeType.Absolute,h==0?100:h));
        Controls.Add(main);
        var header=new Panel{Dock=DockStyle.Fill,BackColor=Ink,Padding=new(14,0,12,0)};
        var title=LabelOf(T("DalamudMate    /    卫月助手","DalamudMate    /    Plugin diagnostics"),15);title.ForeColor=Color.White;
        counts.ForeColor=Color.FromArgb(144,233,211);counts.Dock=DockStyle.Right;counts.Width=460;counts.TextAlign=ContentAlignment.MiddleRight;
        header.Controls.Add(title);header.Controls.Add(counts);main.Controls.Add(header);
        var open=Btn(T("查看原始日志","Open log"));open.BackColor=Muted;
        banner.Width=520;banner.Dock=DockStyle.None;banner.Height=29;
        var import=Btn(T("分析其他日志","Import log"));
        import.Click+=(_,_)=>{
            using var dialog=new OpenFileDialog{Filter=T("崩溃日志|*.log;*.txt","Crash logs|*.log;*.txt"),InitialDirectory=Catalog.Home};
            if(cat==null||dialog.ShowDialog(this)!=DialogResult.OK)return;
            cat.Crashes=[..cat.Crashes,dialog.FileName];
            history.Items.Insert(cat.Crashes.Length-1,T("导入  ","Imported  ")+Path.GetFileName(dialog.FileName));
            history.SelectedIndex=cat.Crashes.Length-1;
            Analyze();
        };
        main.Controls.Add(Bar(history,open,import,banner));
        summary.BackColor=Color.White;summary.Padding=new(10,0,10,0);main.Controls.Add(summary);
        var refresh=Btn(T("刷新  F5","Refresh  F5"));undo.BackColor=Muted;
        filter.Items.AddRange([T("全部插件","All plugins"),T("崩溃关联","Crash link"),T("有报错","With errors"),T("已启用","Enabled"),T("已禁用","Disabled"),T("开发插件","Dev plugins"),T("需检查","Check"),T("版本变化","Changed"),T("版本相同","Same"),T("版本未知","Unknown")]);filter.SelectedIndex=0;
        var language=Btn(T("English","简体中文"));language.Width=100;
        var folder=Btn(T("选择目录","Folder"));folder.Width=106;
        folder.Click+=(_,_)=>Guard(ChooseFolder);
        language.Click+=(_,_)=>Guard(()=>{SaveOptions(Catalog.Home,!English);switchLanguage=true;Close();});
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        main.Controls.Add(Bar(search,filter,refresh,undo,folder,language));
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
        body.ColumnStyles.Add(new(SizeType.Percent,100));body.ColumnStyles.Add(new(SizeType.Absolute,320));main.Controls.Add(body);
        grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(209,235,240);grid.DefaultCellStyle.SelectionForeColor=Ink;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(220,229,239);grid.ColumnHeadersDefaultCellStyle.ForeColor=Ink;
        grid.RowTemplate.Height=36;
        foreach(var (key,w) in new[]{(T("插件","Plugin"),27),(T("崩溃版本","At crash"),16),(T("当前版本","Installed"),16),(T("差异","Change"),13),(T("来源","Source"),10),(T("默认状态","Default"),15),(T("诊断","Diagnosis"),16)}){
            grid.Columns.Add(key,key);grid.Columns[^1].MinimumWidth=w>=15?90:70;grid.Columns[^1].FillWeight=w;grid.Columns[^1].SortMode=DataGridViewColumnSortMode.Automatic;
        }
        body.Controls.Add(grid);
        var side=new Panel{Dock=DockStyle.Fill,BackColor=Color.White,Padding=new(14)};
        detail.ForeColor=Ink;toggle.Dock=DockStyle.Bottom;toggle.Height=42;
        expand.Dock=DockStyle.Bottom;expand.Height=40;expand.BackColor=Muted;
        expand.Click+=(_,_)=>Guard(Expand);
        grid.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0)Guard(Expand);};
        side.Controls.Add(detail);side.Controls.Add(expand);side.Controls.Add(toggle);body.Controls.Add(side);
        status.ForeColor=Muted;main.Controls.Add(status);
        refresh.Click+=(_,_)=>Scan();search.TextChanged+=(_,_)=>ShowRows();filter.SelectedIndexChanged+=(_,_)=>ShowRows();
        grid.SelectionChanged+=(_,_)=>Describe();
        history.SelectedIndexChanged+=(_,_)=>{if(!refreshing)Analyze();};
        open.Click+=(_,_)=>Guard(()=>Process.Start(new ProcessStartInfo("notepad.exe"){ArgumentList={Report()}}));
        toggle.Click+=(_,_)=>Edit(false);undo.Click+=(_,_)=>Edit(true);
        KeyPreview=true;KeyDown+=(_,e)=>{if(e.KeyCode==Keys.F5)Scan();};
        Shown+=(_,_)=>Scan();
    }
    string Report()=>history.SelectedIndex>=0&&history.SelectedIndex<cat.Crashes.Length?cat.Crashes[history.SelectedIndex]:Path.Combine(cat.Root,"dalamud.log");
    void Guard(Action a){try{a();}catch(Exception e){MessageBox.Show(this,e.Message,"DalamudMate",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
    public void Scan(){
        refreshing=true;toggle.Enabled=undo.Enabled=false;grid.Rows.Clear();cat=null;
        try{
            cat=new Catalog(Catalog.Home);
            counts.Text=English?$"{cat.All.Count} total    {cat.All.Count(p=>p.On)} on    {cat.All.Count(p=>!p.On)} off    {cat.All.Count(p=>p.Errors>0)} with errors":$"共 {cat.All.Count} 个     启用 {cat.All.Count(p=>p.On)}     禁用 {cat.All.Count(p=>!p.On)}     有报错 {cat.All.Count(p=>p.Errors>0)}";
            history.Items.Clear();
            foreach(var path in cat.Crashes)history.Items.Add(T("崩溃  ","Crash  ")+File.GetLastWriteTime(path).ToString("yyyy-MM-dd  HH:mm:ss"));
            history.Items.Add(T("运行日志  ·  最近致命错误","Session log  ·  Last fatal error"));history.SelectedIndex=0;
            banner.Text=T("运行日志起始  ","Session start  ")+cat.Session+"    "+string.Join("  ",cat.Notes);
            status.Text=(Catalog.Busy(cat.Root)?T("游戏或日志正在使用中  ·  退出游戏后刷新再修改","Game or log in use  ·  Close game and refresh first"):T("修改后下次启动生效  ·  自动备份配置","Applies on next launch  ·  Automatic backup"))+"     "+cat.Root;
            undo.Enabled=lastRaw==cat.Raw;
            refreshing=false;Analyze();
        }catch(Exception e){refreshing=false;summary.Text=T("读取失败  ","Read failed  ")+e.Message;status.Text=Catalog.Home;}
    }
    void Analyze(){
        if(cat==null)return;
        try{cat.Diagnose(Report());summary.Text=cat.Summary+T("\r\n版本变化 ","\r\nChanged ")+cat.All.Count(p=>p.Changed)+T("    相同 ","    Same ")+cat.All.Count(p=>p.Difference=="相同")+T("    未知 ","    Unknown ")+cat.All.Count(p=>p.Difference=="未知");}
        catch(Exception e){summary.Text=T("无法读取报告  ","Cannot read report  ")+e.Message;}
        summary.ForeColor=cat.All.Any(p=>p.Frame!="")?Red:Ink;ShowRows();
    }
    void ShowRows(){
        if(cat==null||refreshing)return;
        refreshing=true;grid.Rows.Clear();
        foreach(var p in cat.All.OrderByDescending(p=>p.Frame!="").ThenByDescending(p=>p.Issue!="").ThenByDescending(p=>p.Errors).ThenBy(p=>p.Name)){
            if(!(p.Name+" "+p.Key).Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase))continue;
            if(!(filter.SelectedIndex switch{1=>p.Frame!="",2=>p.Errors>0,3=>p.On,4=>!p.On,5=>p.Dev,6=>p.Issue!="",7=>p.Changed,8=>p.Difference=="相同",9=>p.Difference=="未知",_=>true}))continue;
            var row=grid.Rows[grid.Rows.Add(p.Name,Display(p.Before),p.Version,Display(p.Difference),p.Dev?T("开发","Dev"):T("普通","Normal"),p.Status,p.Flag)];row.Tag=p;
            row.Cells[5].Style.ForeColor=p.On?Teal:Muted;
            row.Cells[3].Style.ForeColor=p.Changed?(p.Difference.Contains("降级")?Red:Teal):Muted;
            if(p.Changed){
                row.Cells[3].Style.BackColor=p.Difference.Contains("降级")?Color.MistyRose:Color.FromArgb(208,244,229);
                row.Cells[3].Style.SelectionForeColor=row.Cells[3].Style.ForeColor;
            }
            row.Cells[6].Style.ForeColor=p.Frame!=""?Red:Color.FromArgb(157,88,0);
            if(p.Frame!="")row.DefaultCellStyle.BackColor=Color.FromArgb(255,239,236);
        }
        refreshing=false;Describe();
    }
    void Describe(){
        if(refreshing)return;
        var p=Pick;
        expand.Enabled=p!=null&&(p.Frame!=""||p.Events.Count>0);
        expand.Text=expand.Enabled?T("展开详细报错  (","Error details  (")+(p.Events.Count+(p.Frame!=""?1:0))+")":T("暂无详细报错","No error details");
        toggle.Enabled=p!=null&&p.Issue=="";
        if(p==null){detail.Text=T("没有匹配的插件","No matches");toggle.Text=T("选择插件","Select a plugin");return;}
        toggle.Text=p.On?T("禁用此插件","Disable plugin"):T("启用此插件","Enable plugin");toggle.BackColor=p.On?Ink:Teal;
        var lines=new List<string>{p.Name,p.Key+"    /    API "+p.Api,p.Status+"   "+p.Loaded};
        lines.Add(T("\r\n崩溃版本  →  当前版本    ","\r\nAt crash  →  Installed    ")+Display(p.Difference)+"\r\n"+Display(p.Before)+"  →  "+p.Version+"\r\n"+p.Source);
        if(p.Issue!="")lines.Add(p.Issue);
        if(p.Frame!=""){
            lines.Add(T("\r\n崩溃关联  ·  所选历史记录\r\n","\r\nCrash link  ·  Selected report\r\n")+p.Frame+T("\r\n调用栈关联仅供排查，可能涉及共享库。","\r\nStack matches may involve shared libraries."));
            if(cat.Summary.Contains("Font file not found"))lines.Add(T("\r\n缺少字体资源。建议先停用关联插件，检查插件更新与 Dalamud 资源版本。","\r\nMissing font. Disable the linked plugin and check plugin updates and Dalamud asset versions."));
            else lines.Add(p.On?T("\r\n建议逐个禁用候选插件，重启游戏验证。","\r\nDisable candidates one at a time and restart to verify."):T("\r\n已禁用，可重启游戏验证是否仍然闪退。","\r\nDisabled. Restart to check whether the crash recurs."));
        }
        if(p.Errors>0)lines.Add(T("\r\n运行日志报错  × ","\r\nSession errors  × ")+p.Errors+"\r\n"+p.Error+T("\r\n普通报错不一定导致闪退。","\r\nLogged errors do not always cause a crash."));
        if(p.Frame==""&&p.Errors==0)lines.Add(T("\r\n所选记录未匹配到该插件的异常。","\r\nNo matching errors in this report."));
        if(cat.All.Count(q=>q.Key==p.Key)>1)lines.Add(T("\r\n存在同名插件，日志无法区分来源。","\r\nDuplicate names. The log cannot distinguish them."));
        lines.Add("\r\n"+cat.Context);
        lines.Add(T("\r\n插件文件\r\n","\r\nPlugin file\r\n")+p.Dll+T("\r\n\r\n插件 ID\r\n","\r\n\r\nPlugin ID\r\n")+p.Id);
        detail.Lines=lines.ToArray();
    }
    void Edit(bool reverse)=>Guard(()=>{
        var p=reverse?cat.All.Single(q=>q.Id==lastId):Pick;
        if(p==null||p.Issue!="")return;
        if(Catalog.Busy(cat.Root))throw new Exception(T("请先退出游戏，刷新后再修改。","Close the game and refresh before editing."));
        if(reverse&&lastRaw!=cat.Raw)throw new Exception(T("配置已改变，无法撤销","Configuration changed. Cannot undo."));
        var next=reverse?prevRaw:Catalog.Change(cat.Raw,p.Id,!p.On);
        string action=p.On?T("禁用","Disable"):T("启用","Enable");
        if(MessageBox.Show(this,(reverse?T("撤销上次操作，","Undo last change. "):"")+action+" "+p.Name+(p.Dev?T("（开发版）"," (dev)"):"")+T("？\n仅更改默认配置，自动保留备份。","?\nOnly the default profile will change. A backup will be saved.")+(!p.On&&p.Frame!=""?T("\n此插件与所选崩溃有关，重新启用可能再次闪退。","\nThis plugin appears in the selected crash. Enabling it could trigger another crash."):""),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        string backup=Catalog.Save(cat.Config,cat.Raw,next);
        lastId=p.Id;prevRaw=cat.Raw;lastRaw=reverse?null:next;
        Scan();status.Text=T("已","")+action+" "+p.Name+T("    备份  ","    Backup  ")+Path.GetFileName(backup);
        foreach(DataGridViewRow r in grid.Rows)if((r.Tag as Plugin)?.Id==lastId)grid.CurrentCell=r.Cells[0];
    });
    [STAThread] static void Main(string[] args){
        ApplicationConfiguration.Initialize();
        if(args.Length==1&&(args[0]=="--test"||args[0]=="--test-en")){
            try{English=args[0]=="--test-en";Test();}catch(Exception e){File.WriteAllText("test-result.txt",e.ToString());Environment.ExitCode=1;}
            return;
        }
        RunUI();
    }
    static void Test(){
        if(Snapshot.Diff("1.9","1.10")!="↑ 升级"||Snapshot.Diff("2.0","1.8")!="↓ 降级"||Snapshot.Diff("1.0","1.0")!="相同"||Snapshot.Diff("","1.0")!="未知")throw new Exception("version check");
        var c=new Catalog(Catalog.Home);
        var results=new List<string>{$"{c.All.Count} plugins, {c.All.Count(p=>p.Dev)} dev, {c.All.Count(p=>p.Errors>0)} errors"};
        foreach(var p in c.All.Where(p=>p.Issue!=""))results.Add(p.Name+" "+p.Issue);
        foreach(var f in c.Crashes.Take(4)){
            c.Diagnose(f);results.Add(c.Summary+" | known "+c.All.Count(p=>p.Before!="未知")+" | changed "+c.All.Count(p=>p.Changed));
            foreach(var hit in c.All.Where(p=>p.Frame!=""))results.Add(hit.Key+" "+hit.Before+" → "+hit.Version+" "+hit.Difference);
            if(c.Summary.Contains("NotoSansKR")&&c.All.Any(p=>p.Key=="Umbra")&&!c.All.Any(p=>p.Key=="Umbra"&&p.Frame!=""))throw new Exception("Incorrect attribution");
        }
        foreach(var p in c.All.Where(p=>p.Issue=="")){
            var next=Catalog.Change(c.Raw,p.Id,!p.On);
            if(Catalog.Change(next,p.Id,p.On)!=c.Raw)throw new Exception("Roundtrip failed");
        }
        var dir=Directory.CreateTempSubdirectory("MateTest");
        try{
            var file=Path.Combine(dir.FullName,"config.json");
            File.WriteAllText(file,c.Raw);
            var p=c.All.First(q=>q.Issue=="");
            var next=Catalog.Change(c.Raw,p.Id,!p.On);
            if(!Catalog.Busy(dir.FullName)){
                string backup=Catalog.Save(file,c.Raw,next);
                if(File.ReadAllText(backup)!=c.Raw)throw new Exception("Backup failed");
                try{Catalog.Save(file,c.Raw,next);throw new Exception("Stale config accepted");}catch(Exception e)when(e.Message.Contains("已改变")||e.Message.Contains("Configuration changed")){}
                results.Add("Backup, edit, stale check passed");
            }
        }finally{dir.Delete(true);}
        using var ui=new Mate();ui.CreateControl();ui.Opacity=0;ui.Show();Application.DoEvents();using(var bmp=new Bitmap(ui.Width,ui.Height)){ui.DrawToBitmap(bmp,ui.ClientRectangle);bmp.Save("preview.png");}
        if(ui.grid.Rows.Count!=c.All.Count)throw new Exception(ui.summary.Text);
        foreach(var p in ui.cat.All.Where(p=>p.Frame!=""||p.Errors>0)){
            using var dialog=ui.Details(p);
            var list=dialog.Controls.OfType<ComboBox>().Single();
            var box=dialog.Controls.OfType<RichTextBox>().Single();
            if(list.Items.Count!=p.Errors+(p.Frame!=""?1:0)||box.Text.Length<10)throw new Exception("Report list");
            list.SelectedIndex=list.Items.Count-1;
            results.Add(p.Key+" reports "+list.Items.Count+" stack "+box.Text.Contains("at "));
        }
        ui.filter.SelectedIndex=1;results.Add("Grid hits "+ui.grid.Rows.Count);
        ui.filter.SelectedIndex=0;ui.search.Text=c.All.First().Key;
        if(ui.grid.Rows.Count==0)throw new Exception("Filter failed");
        results.Add("OK");
        File.WriteAllLines("test-result.txt",results);
    }
}

