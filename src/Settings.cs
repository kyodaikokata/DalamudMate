global using static Language;
using System.Text.Json;

static class Language {
    public static bool English;
    public static string T(string zh,string en)=>English?en:zh;
    public static string Display(string text)=>text switch {
        "相同"=>T(text,"Same"),"未知"=>T(text,"Unknown"),"不同"=>T(text,"Changed"),
        "↑ 升级"=>T(text,"↑ Newer"),"↓ 降级"=>T(text,"↓ Older"),_=>text};
    static string SettingsFile=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DalamudMate","settings.json");
    public static string DefaultRoot=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"XIVLauncherCN");
    public static bool Valid(string path)=>Directory.Exists(Path.Combine(path,"installedPlugins"))&&File.Exists(Path.Combine(path,"dalamudConfig.json"));
    public static void LoadOptions(){
        English=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="zh";
        if(!File.Exists(SettingsFile))return;
        try{
            var saved=JsonElement.Parse(File.ReadAllText(SettingsFile));
            English=saved.GetProperty("English").GetBoolean();
            var root=saved.GetProperty("Root").GetString();
            if(!string.IsNullOrEmpty(root))Catalog.Home=root;
        }catch(Exception e){MessageBox.Show(e.Message,"DalamudMate");}
    }
    public static void SaveOptions(string root,bool english){
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile));
        File.WriteAllText(SettingsFile,JsonSerializer.Serialize(new{Root=root,English=english}));
        Catalog.Home=root;English=english;
    }
}
partial class Mate {
    bool switchLanguage;
    void ChooseFolder(){
        using var pick=new FolderBrowserDialog{Description=T("选择包含 dalamudConfig.json 和 installedPlugins 的卫月目录","Select the folder containing dalamudConfig.json and installedPlugins"),UseDescriptionForTitle=true,ShowNewFolderButton=false,InitialDirectory=Directory.Exists(Catalog.Home)?Catalog.Home:DefaultRoot};
        if(pick.ShowDialog(this)!=DialogResult.OK)return;
        if(!Valid(pick.SelectedPath))throw new Exception(pick.Description);
        SaveOptions(pick.SelectedPath,English);lastRaw=null;Scan();
    }
    static void RunUI(){
        LoadOptions();
        string id=null,last=null,prev=null;
        while(true){
            using var form=new Mate{lastId=id,lastRaw=last,prevRaw=prev};
            Application.Run(form);
            if(!form.switchLanguage)break;
            id=form.lastId;last=form.lastRaw;prev=form.prevRaw;
        }
    }
}
