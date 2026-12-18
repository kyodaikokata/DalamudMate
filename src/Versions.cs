using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using J=System.Text.Json.JsonElement;

record Item(string WorkingPluginId,string InternalName,string AssemblyVersion);
record Snapshot(string Time,string Game,string Core,Item[] Plugins){
    public static Snapshot From(J j,string time)=>new(time,j.S("GameVersion"),j.S("DalamudVersion"),
        j.List("LoadedPlugins").Select(p=>new Item(p.S("WorkingPluginId"),p.S("InternalName"),p.S("AssemblyVersion"))).ToArray());
    public static string Diff(string old,string now){
        if(string.IsNullOrWhiteSpace(old)||string.IsNullOrWhiteSpace(now)||now=="—"||old=="—")return "未知";
        if(old==now)return "相同";
        if(!Version.TryParse(old,out var a)||!Version.TryParse(now,out var b))return "不同";
        return b>a?"↑ 升级":"↓ 降级";
    }
}
partial class Catalog {
    string Store=>Path.Combine(AppContext.BaseDirectory,"Versions",Root.Equals(DefaultRoot,StringComparison.OrdinalIgnoreCase)?"":Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Root.ToUpperInvariant())))[..16]);
    Dictionary<string,Snapshot> records=new();
    public string Context="";
    string recentCore="",recentGame="";
    static DateTime DateOf(string file){
        var m=Regex.Match(Path.GetFileName(file),@"^dalamud_appcrash_(\d{8}_\d{6}_\d{3})_");
        return DateTime.TryParseExact(m.Groups[1].Value,"yyyyMMdd_HHmmss_fff",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)?date:default;
    }
    void WriteRecord(string file,object data){
        Directory.CreateDirectory(Store);
        string tmp=Path.Combine(Store,Guid.NewGuid()+".tmp");
        try{
            File.WriteAllText(tmp,JsonSerializer.Serialize(data,new JsonSerializerOptions{WriteIndented=true}));
            File.Move(tmp,file,true);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    void Archive(){
        try{
            var j=J.Parse(Read(Path.Combine(Root,"dalamud.troubleshooting.json")));
            recentCore=j.S("DalamudVersion");recentGame=j.S("GameVersion");
        }catch(Exception){}
        var pending=new Dictionary<string,DateTime>();
        foreach(var file in Crashes){
            var cache=Path.Combine(Store,Path.GetFileNameWithoutExtension(file)+".json");
            try{
                if(File.Exists(cache)&&JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(cache)) is {Plugins.Length:>0} found){
                    records[file]=found;continue;
                }
            }catch(Exception){Notes.Add(T("版本记录读取失败","Could not read snapshot"));}
            var dt=DateOf(file);
            if(dt!=default)pending[file]=dt;
        }
        if(pending.Count>0){
            var candidates=new Dictionary<string,(DateTime stamp,string data)>();
            foreach(string name in new[]{"dalamud.old.log","dalamud.log"}){
                var path=Path.Combine(Root,name);
                if(!File.Exists(path))continue;
                using var reader=new StringReader(Read(path));
                while(reader.ReadLine() is string line){
                    int idx=line.IndexOf("TROUBLESHOOTING:",StringComparison.Ordinal);
                    if(idx<23||!DateTime.TryParseExact(line[..23],"yyyy-MM-dd HH:mm:ss.fff",CultureInfo.InvariantCulture,DateTimeStyles.None,out var stamp))continue;
                    foreach(var (file,when) in pending){
                        if((when-stamp).TotalSeconds is <0 or >10)continue;
                        if(!candidates.TryGetValue(file,out var previous)||stamp>previous.stamp)candidates[file]=(stamp,line[(idx+"TROUBLESHOOTING:".Length)..]);
                    }
                }
            }
            foreach(var (file,pair) in candidates){
                try{
                    var j=J.Parse(Convert.FromBase64String(pair.data));
                    var snap=Snapshot.From(j,pair.stamp.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    if(snap.Plugins.Length==0)continue;
                    records[file]=snap;
                    WriteRecord(Path.Combine(Store,Path.GetFileNameWithoutExtension(file)+".json"),snap);
                }catch(Exception){Notes.Add(T("历史版本保存失败","Could not save version history"));}
            }
        }
        WriteRecord(Path.Combine(Store,"current.json"),new Snapshot(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),recentGame,recentCore,
            All.Select(p=>new Item(p.Id,p.Key,p.Version)).ToArray()));
    }
    void Compare(string file,string log){
        Context=T("没有匹配的版本快照","No matching snapshot");
        records.TryGetValue(file,out var snap);
        if(snap!=null)Context=T("快照  ","Snapshot  ")+snap.Time+T("\r\n崩溃时 → 最近启动\r\nDalamud  ","\r\nAt crash → Last launch\r\nDalamud  ")+snap.Core+" → "+recentCore+T("\r\n游戏  ","\r\nGame  ")+snap.Game+" → "+recentGame;
        var paths=Regex.Matches(log,@"(?i)installedPlugins[\\/](?<key>[^\\/\r\n]+)[\\/](?<v>\d+(?:\.\d+){1,3})[\\/]");
        foreach(var p in All){
            var hits=snap?.Plugins.Where(v=>!string.IsNullOrEmpty(p.Id)&&v.WorkingPluginId==p.Id).ToArray()??[];
            if(hits.Length==0&&All.Count(q=>q.Key==p.Key)==1)hits=snap?.Plugins.Where(v=>v.InternalName==p.Key).ToArray()??[];
            if(hits.Length==1&&!string.IsNullOrEmpty(hits[0].AssemblyVersion)){
                p.Before=hits[0].AssemblyVersion;p.Source=T("崩溃前加载清单","Pre-crash plugin list");continue;
            }
            if(!p.Dev){
                var versions=paths.Where(m=>m.Groups["key"].Value==p.Key).Select(m=>m.Groups["v"].Value).Distinct().ToList();
                if(versions.Count==1){p.Before=versions[0];p.Source=T("崩溃日志模块路径","Module path in crash report");}
            }
        }
    }
}

