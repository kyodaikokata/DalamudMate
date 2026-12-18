using System.Diagnostics;
using System.Text.Json;

partial class Mate:Form {
    static Color Ink=Color.FromArgb(26,43,67),Teal=Color.FromArgb(0,112,104),Red=Color.FromArgb(181,53,47),Muted=Color.FromArgb(84,103,128);
    Catalog cat;
    DataGridView grid=new(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BorderStyle=BorderStyle.None,BackgroundColor=Color.White,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,GridColor=Color.FromArgb(233,239,245),EnableHeadersVisualStyles=false,ColumnHeadersHeight=38};
    Label counts=LabelOf("",11),summary=LabelOf("",10),status=LabelOf("",9),banner=LabelOf("",10);
    TextBox search=new(){PlaceholderText="搜索名称或内部名",Width=215},detail=new(){Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=Color.White,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical};
    ComboBox filter=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=130},history=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=260};
    Button toggle=Btn("切换状态"),undo=Btn("撤销上次修改");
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
        Text="DalamudMate   ·   国服插件诊断";Font=new("Microsoft YaHei UI",10);
        BackColor=Color.FromArgb(241,245,249);ForeColor=Ink;StartPosition=FormStartPosition.CenterScreen;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new(1190,755);MinimumSize=new(1030,650);
        var main=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=6,Padding=new(18,10,18,8)};
        foreach(int h in new[]{56,46,60,47,0,34})main.RowStyles.Add(new(h==0?SizeType.Percent:SizeType.Absolute,h==0?100:h));
        Controls.Add(main);
        var header=new Panel{Dock=DockStyle.Fill,BackColor=Ink,Padding=new(14,0,12,0)};
        var title=LabelOf("DalamudMate    /    国服插件诊断",15);title.ForeColor=Color.White;
        counts.ForeColor=Color.FromArgb(144,233,211);counts.Dock=DockStyle.Right;counts.Width=460;counts.TextAlign=ContentAlignment.MiddleRight;
        header.Controls.Add(title);header.Controls.Add(counts);main.Controls.Add(header);
        var open=Btn("查看原始日志");open.BackColor=Muted;
        banner.Width=520;banner.Dock=DockStyle.None;banner.Height=29;
        var import=Btn("分析其他日志");
        import.Click+=(_,_)=>{
            using var dialog=new OpenFileDialog{Filter="崩溃日志|*.log;*.txt",InitialDirectory=Catalog.Home};
            if(cat==null||dialog.ShowDialog(this)!=DialogResult.OK)return;
            cat.Crashes=[..cat.Crashes,dialog.FileName];
            history.Items.Insert(cat.Crashes.Length-1,"导入  "+Path.GetFileName(dialog.FileName));
            history.SelectedIndex=cat.Crashes.Length-1;
            Analyze();
        };
        main.Controls.Add(Bar(history,open,import,banner));
        summary.BackColor=Color.White;summary.Padding=new(10,0,10,0);main.Controls.Add(summary);
        var refresh=Btn("刷新  F5");undo.BackColor=Muted;
        filter.Items.AddRange(["全部插件","崩溃关联","有报错","已启用","已禁用","开发插件","需检查","版本变化","版本相同","版本未知"]);filter.SelectedIndex=0;
        main.Controls.Add(Bar(search,filter,refresh,undo));
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
        body.ColumnStyles.Add(new(SizeType.Percent,100));body.ColumnStyles.Add(new(SizeType.Absolute,320));main.Controls.Add(body);
        grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(209,235,240);grid.DefaultCellStyle.SelectionForeColor=Ink;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(220,229,239);grid.ColumnHeadersDefaultCellStyle.ForeColor=Ink;
        grid.RowTemplate.Height=36;
        foreach(var (key,w) in new[]{("插件",27),("崩溃版本",16),("当前版本",16),("差异",13),("来源",10),("默认状态",15),("诊断",16)}){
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
            counts.Text=$"共 {cat.All.Count} 个     启用 {cat.All.Count(p=>p.On)}     禁用 {cat.All.Count(p=>!p.On)}     有报错 {cat.All.Count(p=>p.Errors>0)}";
            history.Items.Clear();
            foreach(var path in cat.Crashes)history.Items.Add("崩溃  "+File.GetLastWriteTime(path).ToString("yyyy-MM-dd  HH:mm:ss"));
            history.Items.Add("运行日志  ·  最近致命错误");history.SelectedIndex=0;
            banner.Text="运行日志起始  "+cat.Session+"    "+string.Join("  ",cat.Notes);
            status.Text=(Catalog.Busy(cat.Root)?"游戏或日志正在使用中  ·  退出游戏后刷新再修改":"修改后下次启动生效  ·  自动备份配置")+"     "+cat.Root;
            undo.Enabled=lastRaw==cat.Raw;
            refreshing=false;Analyze();
        }catch(Exception e){refreshing=false;summary.Text="读取失败  "+e.Message;status.Text=Catalog.Home;}
    }
    void Analyze(){
        if(cat==null)return;
        try{cat.Diagnose(Report());summary.Text=cat.Summary+"\r\n版本变化 "+cat.All.Count(p=>p.Changed)+"    相同 "+cat.All.Count(p=>p.Difference=="相同")+"    未知 "+cat.All.Count(p=>p.Difference=="未知");}
        catch(Exception e){summary.Text="无法读取报告  "+e.Message;}
        summary.ForeColor=cat.All.Any(p=>p.Frame!="")?Red:Ink;ShowRows();
    }
    void ShowRows(){
        if(cat==null||refreshing)return;
        refreshing=true;grid.Rows.Clear();
        foreach(var p in cat.All.OrderByDescending(p=>p.Frame!="").ThenByDescending(p=>p.Issue!="").ThenByDescending(p=>p.Errors).ThenBy(p=>p.Name)){
            if(!(p.Name+" "+p.Key).Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase))continue;
            if(!(filter.SelectedIndex switch{1=>p.Frame!="",2=>p.Errors>0,3=>p.On,4=>!p.On,5=>p.Dev,6=>p.Issue!="",7=>p.Changed,8=>p.Difference=="相同",9=>p.Difference=="未知",_=>true}))continue;
            var row=grid.Rows[grid.Rows.Add(p.Name,p.Before,p.Version,p.Difference,p.Dev?"开发":"普通",p.Status,p.Flag)];row.Tag=p;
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
        expand.Text=expand.Enabled?"展开详细报错  ("+(p.Events.Count+(p.Frame!=""?1:0))+")":"暂无详细报错";
        toggle.Enabled=p!=null&&p.Issue=="";
        if(p==null){detail.Text="没有匹配的插件";toggle.Text="选择插件";return;}
        toggle.Text=p.On?"禁用此插件":"启用此插件";toggle.BackColor=p.On?Ink:Teal;
        var lines=new List<string>{p.Name,p.Key+"    /    API "+p.Api,p.Status+"   "+p.Loaded};
        lines.Add("\r\n崩溃版本  →  当前版本    "+p.Difference+"\r\n"+p.Before+"  →  "+p.Version+"\r\n"+p.Source);
        if(p.Issue!="")lines.Add(p.Issue);
        if(p.Frame!=""){
            lines.Add("\r\n崩溃关联  ·  所选历史记录\r\n"+p.Frame+"\r\n调用栈关联仅供排查，可能涉及共享库。");
            if(cat.Summary.Contains("Font file not found"))lines.Add("\r\n缺少字体资源。建议先停用关联插件，检查插件更新与 Dalamud 资源版本。");
            else lines.Add(p.On?"\r\n建议逐个禁用候选插件，重启游戏验证。":"\r\n已禁用，可重启游戏验证是否仍然闪退。");
        }
        if(p.Errors>0)lines.Add("\r\n运行日志报错  × "+p.Errors+"\r\n"+p.Error+"\r\n普通报错不一定导致闪退。");
        if(p.Frame==""&&p.Errors==0)lines.Add("\r\n所选记录未匹配到该插件的异常。");
        if(cat.All.Count(q=>q.Key==p.Key)>1)lines.Add("\r\n存在同名插件，日志无法区分来源。");
        lines.Add("\r\n"+cat.Context);
        lines.Add("\r\n插件文件\r\n"+p.Dll+"\r\n\r\n插件 ID\r\n"+p.Id);
        detail.Lines=lines.ToArray();
    }
    void Edit(bool reverse)=>Guard(()=>{
        var p=reverse?cat.All.Single(q=>q.Id==lastId):Pick;
        if(p==null||p.Issue!="")return;
        if(Catalog.Busy(cat.Root))throw new Exception("请先退出游戏，刷新后再修改。");
        if(reverse&&lastRaw!=cat.Raw)throw new Exception("配置已改变，无法撤销");
        var next=reverse?prevRaw:Catalog.Change(cat.Raw,p.Id,!p.On);
        string action=p.On?"禁用":"启用";
        if(MessageBox.Show(this,(reverse?"撤销上次操作，":"")+action+" "+p.Name+(p.Dev?"（开发版）":"")+"？\n仅更改默认配置，自动保留备份。"+(!p.On&&p.Frame!=""?"\n此插件与所选崩溃有关，重新启用可能再次闪退。":""),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        string backup=Catalog.Save(cat.Config,cat.Raw,next);
        lastId=p.Id;prevRaw=cat.Raw;lastRaw=reverse?null:next;
        Scan();status.Text="已"+action+" "+p.Name+"    备份  "+Path.GetFileName(backup);
        foreach(DataGridViewRow r in grid.Rows)if((r.Tag as Plugin)?.Id==lastId)grid.CurrentCell=r.Cells[0];
    });
    [STAThread] static void Main(string[] args){
        ApplicationConfiguration.Initialize();
        if(args.Length==1&&args[0]=="--test"){
            try{Test();}catch(Exception e){File.WriteAllText("test-result.txt",e.ToString());Environment.ExitCode=1;}
            return;
        }
        Application.Run(new Mate());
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
                try{Catalog.Save(file,c.Raw,next);throw new Exception("Stale config accepted");}catch(Exception e)when(e.Message.Contains("已改变")){}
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

