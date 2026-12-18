using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using J = System.Text.Json.JsonElement;

static class Json {
    public static string S(this J j,string key,string fallback="") =>
        j.ValueKind==JsonValueKind.Object && j.TryGetProperty(key,out var v) && v.ValueKind!=JsonValueKind.Null ? v.ToString():fallback;
    public static J[] List(this J j,string key) {
        if(!j.TryGetProperty(key,out var a))return [];
        if(a.ValueKind==JsonValueKind.Object)a=a.GetProperty("$values");
        return a.EnumerateArray().ToArray();
    }
}
class Plugin {
    public string Name,Key,Id,Dll,Version,Api,Issue="",Frame="",Error="",Loaded="";
    public bool Dev,On;
    public int Errors;
    public List<string> Events=new();
    public string Before="未知",Source=T("缺少当时的版本记录","No historical version");
    public string Difference=>Before=="未知"?"未知":Snapshot.Diff(Before,Version);
    public bool Changed=>Difference is not ("相同" or "未知");
    public string Status=>Issue!=""?T("需检查","Check"):On?T("已启用","Enabled"):T("已禁用","Disabled");
    public string Flag=>Frame!=""?T("崩溃关联","Crash link"):Issue!=""?T("配置异常","Config"):Errors>0?T("报错 × ","Errors × ")+Errors:"—";
}
partial class Catalog {
    public static string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"XIVLauncherCN");
    public string Root,Config,Raw;
    public J Data;
    public List<Plugin> All=new();
    public List<string> Notes=new();
    public string[] Crashes;
    public string Trace="";
    public string Summary="",Session="";
    public Catalog(string root){
        Root=root; Config=Path.Combine(root,"dalamudConfig.json");
        Raw=File.ReadAllText(Config);
        Data=J.Parse(Raw,new JsonDocumentOptions{MaxDepth=256});
        if(Data.S("PluginSafeMode")=="True")Notes.Add(T("已开启插件安全模式","Safe mode is on"));
        if(Data.List("SavedProfiles").Length>0)Notes.Add(T("仅修改默认配置，其他配置可能覆盖","Default profile only. Other profiles can override it."));
        foreach(var dir in Directory.GetDirectories(Path.Combine(root,"installedPlugins"))){
            var key=Path.GetFileName(dir);
            var versions=Directory.GetDirectories(dir).OrderByDescending(d=>Version.TryParse(Path.GetFileName(d),out var v)?v:new Version()).ToArray();
            if(versions.Length>0)Add(Path.Combine(versions[0],key+".dll"),false,true);
            else Notes.Add(key+T(" 没有版本目录"," has no version folder"));
        }
        foreach(var loc in Data.List("DevPluginLoadLocations")){
            var path=loc.S("Path");
            if(Directory.Exists(path)){
                foreach(var dll in Directory.GetFiles(path,"*.dll",SearchOption.AllDirectories))
                    if(File.Exists(Path.ChangeExtension(dll,"json")))Add(dll,true,loc.S("IsEnabled")=="True");
            }else Add(path,true,loc.S("IsEnabled")=="True");
        }
        foreach(var p in All.Where(p=>p.Id!="" && All.Count(q=>q.Id==p.Id)>1))p.Issue=T("插件 ID 重复，已锁定","Plugin ID duplicate, locked");
        Crashes=Directory.GetFiles(root,"dalamud_appcrash_*.log").OrderByDescending(File.GetLastWriteTime).ToArray();
        try{Archive();}catch(Exception e){Notes.Add(T("版本归档失败 ","Archive failed ")+e.Message);}
        try{ReadSession();}catch(Exception e){Notes.Add(T("日志读取失败 ","Log read failed ")+e.Message);}
    }
    static J[] Profiles(J data)=>data.GetProperty("DefaultProfile").List("Plugins");
    void Add(string dll,bool dev,bool active){
        var p=new Plugin{Dll=dll,Dev=dev,Key=Path.GetFileNameWithoutExtension(dll)};
        p.Name=p.Key;
        All.Add(p);
        try{
            var file=Path.ChangeExtension(dll,"json");
            var m=File.Exists(file)?J.Parse(File.ReadAllText(file)):default;
            p.Key=m.S("InternalName",p.Key);p.Name=m.S("Name",p.Key);
            p.Version=m.S("AssemblyVersion","—");p.Api=m.S("DalamudApiLevel","—");
            p.Id=dev?Data.GetProperty("DevPluginSettings").GetProperty(dll).S("WorkingPluginId"):m.S("WorkingPluginId");
            if(!Guid.TryParse(p.Id,out var id)||id==Guid.Empty)throw new Exception(T("缺少插件 ID","Missing plugin ID"));
            var entries=Profiles(Data).Where(v=>v.S("WorkingPluginId")==p.Id).ToArray();
            if(entries.Length!=1)throw new Exception(T("默认配置中找不到唯一对应项","No unique entry in the default profile"));
            p.Key=entries[0].S("InternalName",p.Key);
            p.On=entries[0].GetProperty("IsEnabled").GetBoolean();
            if(!File.Exists(dll))p.Issue=T("DLL 文件缺失","DLL missing");
            else if(!active)p.Issue=T("开发路径已停用","Dev path disabled");
            else if(m.S("ScheduledForDeletion")=="True"||m.S("Disabled")=="True")p.Issue=T("清单已禁用或待删除","Disabled by manifest or pending removal");
        }catch(Exception e){p.Issue=e.Message;}
    }
    public static bool Busy(string root){
        if(new[]{"ffxiv","ffxiv_dx11"}.Any(n=>Process.GetProcessesByName(n).Length>0))return true;
        var log=Path.Combine(root,"dalamud.log");
        if(File.Exists(log))try{using var s=File.Open(log,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);}
        catch(IOException){return true;}
        return false;
    }
    public static string Change(string raw,string id,bool on){
        var data=J.Parse(raw,new JsonDocumentOptions{MaxDepth=256});
        var entry=Profiles(data).Single(e=>e.S("WorkingPluginId")==id);
        if(entry.GetProperty("IsEnabled").GetBoolean()==on)throw new Exception(T("状态未变化","State unchanged"));
        var old=entry.GetRawText();
        int pos=raw.IndexOf(old,StringComparison.Ordinal);
        if(pos<0||pos!=raw.LastIndexOf(old,StringComparison.Ordinal))throw new Exception(T("配置项不唯一","Ambiguous entry"));
        var rx=new Regex(@"(""IsEnabled""\s*:\s*)(true|false)");
        if(rx.Matches(old).Count!=1)throw new Exception(T("配置格式异常","Unexpected format"));
        var next=raw.Remove(pos,old.Length).Insert(pos,rx.Replace(old,m=>m.Groups[1].Value+(on?"true":"false")));
        var check=Profiles(J.Parse(next,new JsonDocumentOptions{MaxDepth=256})).Single(e=>e.S("WorkingPluginId")==id);
        if(check.GetProperty("IsEnabled").GetBoolean()!=on)throw new Exception(T("校验失败","Verification failed"));
        return next;
    }
    public static string Save(string file,string expected,string next){
        string root=Path.GetDirectoryName(file);
        string temp=file+"."+Guid.NewGuid()+".tmp";
        string backup=file+".Mate-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".bak";
        try{
            var bytes=File.ReadAllBytes(file);
            bool bom=bytes.AsSpan().StartsWith(Encoding.UTF8.GetPreamble());
            if(Encoding.UTF8.GetString(bytes,bom?3:0,bytes.Length-(bom?3:0))!=expected)throw new Exception(T("配置已改变，请刷新","Configuration changed. Refresh first."));
            File.WriteAllText(temp,next,new UTF8Encoding(bom));
            if(File.ReadAllText(temp)!=next||Busy(root)||!File.ReadAllBytes(file).SequenceEqual(bytes))
                throw new Exception(T("游戏运行中或配置发生变化，请退出游戏并刷新","Game running or configuration changed. Close the game and refresh."));
            File.Replace(temp,file,backup);
            if(File.ReadAllText(file)!=next)throw new Exception(T("写入后配置变化，请刷新检查","Configuration changed after saving. Refresh to check."));
            return backup;
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    static string Read(string path){
        using var f=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        if(f.Length>12000000)f.Seek(-12000000,SeekOrigin.End);
        using var reader=new StreamReader(f);
        return reader.ReadToEnd();
    }
    void ReadSession(){
        var log=Read(Path.Combine(Root,"dalamud.log"));
        int start=log.LastIndexOf("Initializing a session",StringComparison.Ordinal);
        if(start<0 && File.Exists(Path.Combine(Root,"dalamud.old.log"))){
            log=Read(Path.Combine(Root,"dalamud.old.log"))+log;
            start=log.LastIndexOf("Initializing a session",StringComparison.Ordinal);
        }
        if(start>=0)log=log[(log.LastIndexOf('\n',start)+1)..];
        Session=log.Length>=19?log[..19]:"未知";
        using var reader=new StringReader(log);
        var buffer=new StringBuilder();
        var matches=new List<Plugin>();
        void Finish(){
            if(matches.Count==0)return;
            var text=buffer.ToString().TrimEnd();
            foreach(var plugin in matches)plugin.Events.Add(text);
            matches.Clear();buffer.Clear();
        }
        while(reader.ReadLine() is string line){
            if(matches.Count>0){
                if(line.Length<20||line[4]!='-'||line[7]!='-'||line[10]!=' '||line[13]!=':'||line[16]!=':'){
                    buffer.AppendLine(line);continue;
                }
                Finish();
            }
            if(line.Length>4096&&!line.Contains("[ERR]")&&!line.Contains("[FTL]"))continue;
            if(line.Contains("[LocalPlugin]")&&line.Contains("加载插件 ")&&line.Contains(" 完成"))
                foreach(var p in All.Where(p=>line.Contains("加载插件 "+p.Key+" 完成")))p.Loaded=T("有加载记录","Load logged");
            if(!line.Contains("[ERR]")&&!line.Contains("[FTL]"))continue;
            var match=Regex.Match(line,@"\[(?:ERR|FTL)\]\s*\[([^\]]+)\]");
            if(!match.Success)continue;
            foreach(var p in All.Where(p=>string.Equals(p.Key,match.Groups[1].Value,StringComparison.OrdinalIgnoreCase)||p.Name==match.Groups[1].Value)){
                p.Errors++;p.Error=line;matches.Add(p);
            }
            if(matches.Count>0)buffer.AppendLine(line);
        }
        Finish();
    }
    public void Diagnose(string path){
        foreach(var p in All){p.Frame="";p.Before="未知";p.Source=T("缺少当时的版本记录","No historical version");}Context=T("没有匹配的版本快照","No matching snapshot");Trace="";
        Summary=T("没有崩溃记录","No crash report");
        if(path==null)return;
        string log=Read(path);
        if(Path.GetFileName(path)=="dalamud.log"){
            int i=log.LastIndexOf("[FTL]",StringComparison.Ordinal);
            if(i<0){Summary=T("未找到致命错误","No fatal error found");return;}
            log=log[(log.LastIndexOf('\n',i)+1)..];
            log=Regex.Split(log,@"\r?\n(?=\d{4}-\d\d-\d\d )")[0];
        }
        Compare(path,log);
        var lines=log.Split('\n').TakeWhile(l=>l.Trim()!="}"&&!l.StartsWith("异常信息 #")).Select(l=>l.Trim()).ToArray();
        string reason=lines.FirstOrDefault(l=>l.Contains("Exception:")||l.Contains("Exception :"))??lines.FirstOrDefault()??T("未知异常","Unknown error");
        string missing=lines.FirstOrDefault(l=>l.StartsWith("File name:"));
        var at=Array.FindIndex(lines,l=>l=="{"||l.Contains("Exception:")||l.Contains("[FTL]"));
        Trace=string.Join("\r\n",lines.Skip(Math.Max(0,at)).Where(l=>l!="{"));
        var frames=lines.Where(l=>l.StartsWith("at ")).Take(14).ToArray();
        foreach(var p in All){
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase){p.Key,Path.GetFileNameWithoutExtension(p.Dll)};
            try{
                foreach(var f in Directory.GetFiles(Path.GetDirectoryName(p.Dll),"*.dll"))
                    names.Add(Path.GetFileNameWithoutExtension(f));
            }catch(IOException){}catch(UnauthorizedAccessException){}
            foreach(var frame in frames){
                var name=names.Where(n=>n.Length>1&&frame.StartsWith("at "+n+".",StringComparison.OrdinalIgnoreCase)).OrderByDescending(n=>n.Length).FirstOrDefault();
                if(name==null||name is "System" or "Dalamud" or "Microsoft")continue;
                p.Frame=name+T("  匹配调用栈\r\n","  Stack match\r\n")+frame;break;
            }
        }
        var hits=All.Where(p=>p.Frame!="").ToArray();
        Summary=(hits.Length==0?T("未定位到插件","No plugin identified"):hits.Length==1?T("关联插件  ","Linked plugin  ")+hits[0].Name:T("多个候选，可能是共享依赖","Multiple candidates, possibly a shared library"))+"  ·  "+reason+
            (missing==null?"":"  "+Path.GetFileName(missing.TrimEnd('\'')));
    }
}

