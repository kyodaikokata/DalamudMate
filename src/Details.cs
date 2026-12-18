using System.Text.RegularExpressions;
partial class Mate {
    Button expand=Btn(T("展开详细报错","Error details"));
    Form Details(Plugin p){
        var dialog=new Form{Text="DalamudMate   /   "+p.Name+T("   ·   详细报错","   ·   Error details"),Font=Font,ForeColor=Ink,
            BackColor=BackColor,StartPosition=FormStartPosition.CenterParent,MinimumSize=new Size(660,440),
            ClientSize=new Size(960,650),Padding=new Padding(16),ShowInTaskbar=false,MaximizeBox=true};
        var list=new ComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList,MaxDropDownItems=15};
        var text=new RichTextBox{ReadOnly=true,BackColor=Color.White,ForeColor=Ink,BorderStyle=BorderStyle.None,
            Dock=DockStyle.Fill,WordWrap=true,DetectUrls=false,Font=new Font("Microsoft YaHei UI",10),HideSelection=false};
        var head=LabelOf(p.Name+"    /    "+p.Key+"    ·    "+p.Status+T("    ·    运行报错 ","    ·    Errors ")+p.Errors+T(" 条"," "),12);
        head.Dock=DockStyle.Top;head.Height=45;
        var copy=Btn(T("复制当前报错","Copy error"));var close=Btn(T("关闭","Close"));var wrap=Btn(T("切换自动换行","Word wrap"));
        var find=new TextBox{Width=175,PlaceholderText=T("搜索错误或堆栈","Find in stack")};
        var next=Btn(T("查找下一个","Find next"));next.Width=105;
        var foot=Bar(copy,find,next,wrap,close);foot.Dock=DockStyle.Bottom;foot.Height=48;foot.Padding=new Padding(0,6,0,0);foot.AutoScroll=true;
        dialog.Controls.Add(text);dialog.Controls.Add(list);dialog.Controls.Add(head);dialog.Controls.Add(foot);
        var reports=new List<string>();
        string header=p.Name+"  ("+p.Key+T(")   当前安装版本  ",")   Installed version  ")+p.Version+"\r\n";
        if(p.Frame!=""){
            list.Items.Add(T("崩溃关联   /   ","Crash link   /   ")+history.Text+"    ·    "+Display(p.Before)+" → "+p.Version+"    "+p.Difference);
            var check="";
            var match=Regex.Match(cat.Trace,@"File name: '([^'\r\n]+)'");
            if(match.Success){
                string file=match.Groups[1].Value;
                if(file.StartsWith(Path.Combine(cat.Root,"dalamudAssets")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                    check=T("\r\n原报错路径检查   ","\r\nReported path   ")+(File.Exists(file)?T("文件目前存在，尚需启动验证。","File now exists. Restart to verify."):T("文件仍然缺失。","The file is still missing."))+"\r\n";
            }
            reports.Add(header+T("崩溃版本  ","At crash  ")+Display(p.Before)+"    "+Display(p.Difference)+"    "+p.Source+"\r\n"+cat.Context+
                T("\r\n记录文件  ","\r\nReport  ")+Path.GetFileName(Report())+"\r\n"+check+T("\r\n匹配依据\r\n","\r\nMatched frame\r\n")+p.Frame+T("\r\n\r\n异常与调用栈\r\n","\r\n\r\nException and stack trace\r\n")+cat.Trace);
        }
        for(int i=p.Events.Count-1;i>=0;i--){
            var raw=p.Events[i];
            var line=raw.Split('\n',2)[0].Trim();
            list.Items.Add(T("运行报错  #","Errors  #")+(i+1)+"    "+line[..Math.Min(150,line.Length)]);
            reports.Add(header+T("运行日志  ·  ","Session log  ·  ")+cat.Session+T(" 起\r\n\r\n"," onward\r\n\r\n")+raw);
        }
        list.SelectedIndexChanged+=(_,_)=>{
            text.Text=reports[list.SelectedIndex];text.Select(0,0);text.ScrollToCaret();copy.Text=T("复制当前报错","Copy error");
        };
        if(reports.Count>0)list.SelectedIndex=0;
        next.Click+=(_,_)=>{
            if(find.Text.Length==0)return;
            int pos=text.Text.IndexOf(find.Text,text.SelectionStart+text.SelectionLength,StringComparison.OrdinalIgnoreCase);
            if(pos<0)pos=text.Text.IndexOf(find.Text,StringComparison.OrdinalIgnoreCase);
            if(pos<0){System.Media.SystemSounds.Beep.Play();return;}
            text.Select(pos,find.Text.Length);text.ScrollToCaret();
        };
        find.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;next.PerformClick();}};
        copy.Click+=(_,_)=>Guard(()=>{Clipboard.SetText(text.Text);copy.Text=T("已复制","Copied");});
        wrap.Click+=(_,_)=>text.WordWrap=!text.WordWrap;
        close.Click+=(_,_)=>dialog.Close();dialog.CancelButton=close;
        return dialog;
    }
    void Expand(){
        if(Pick is not Plugin p||!expand.Enabled)return;
        using var dialog=Details(p);dialog.ShowDialog(this);
    }
}
