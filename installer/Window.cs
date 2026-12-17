using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;

namespace Aralun {
internal sealed class Window:Form {
    internal Button action;
    Label status,detail,where;
    Panel progress;
    public bool Busy,Ready;
    int value;
    string title;
    Color bg=Color.FromArgb(14,35,38),fg=Color.FromArgb(249,247,236),mint=Color.FromArgb(163,227,198),gold=Color.FromArgb(255,207,128);
    public Window(){
        title=Install.Title;
        Text=title+(Install.Removing?"   /   卸载":"   /   安装");
        Icon=Icon.ExtractAssociatedIcon(Install.Me);
        BackColor=bg;ForeColor=fg;StartPosition=FormStartPosition.CenterScreen;
        AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;MinimizeBox=true;ClientSize=new Size(664,486);
        var art=new PictureBox {Bounds=new Rectangle(0,0,664,218),SizeMode=PictureBoxSizeMode.StretchImage};
        using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("land")){
            using(var full=Image.FromStream(input)){
                Bitmap crop=new Bitmap(1328,436);
                using(var g=Graphics.FromImage(crop)){
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.DrawImage(full,new Rectangle(0,0,1328,436),new Rectangle(0,full.Height/9,full.Width,full.Width*436/1328),GraphicsUnit.Pixel);
                }
                art.Image=crop;
            }
        }
        Controls.Add(art);
        Txt(30,234,580,23,"A R A L U N     /     F I E L D   A T L A S      1.0.0",12,gold,true);
        Txt(28,260,608,46,title,29,fg,true);
        status=Txt(30,314,464,28,"漫游器、19 张原片、Blender 与完整场景",16,fg,false);
        detail=Txt(449,314,183,28,"Windows  x64",14,mint,false);
        detail.TextAlign=ContentAlignment.MiddleRight;detail.BringToFront();
        progress=new Panel{Bounds=new Rectangle(32,358,600,5),BackColor=Color.FromArgb(53,83,82)};
        progress.Paint+=(o,e)=>{using(var brush=new SolidBrush(mint))e.Graphics.FillRectangle(brush,0,0,value*progress.Width/1000,progress.Height);};
        Controls.Add(progress);
        where=Txt(30,389,397,60,"从 GitHub 下载 2.85 GB，建议预留 8 GB。\n为当前用户安装，自动创建桌面快捷方式。",14,Color.FromArgb(186,206,201),false);
        action=new Button{Bounds=new Rectangle(448,391,184,55),Text="一键安装",Font=FontX(18,true),BackColor=mint,ForeColor=bg,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
        action.FlatAppearance.BorderSize=0;
        action.Click+=(o,e)=>{if(Ready){if(!Install.Removing)try{Install.Launch();}catch(Exception ex){MessageBox.Show(ex.Message,title);return;}Close();}else if(!Busy)Run();};
        Controls.Add(action);
        AcceptButton=action;
        FormClosing+=(o,e)=>{
            if(Busy){
                e.Cancel=true;
                if(!Install.Removing&&!Install.Cancel&&MessageBox.Show("暂停安装？重新打开时可以复用已下载数据。",title,MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)Install.Cancel=true;
            }
        };
        if(Install.Removing)Shown+=(o,e)=>Run();
        else if(Install.Installed){
            status.Text="已安装。再次点击可恢复快捷方式并启动。";
            action.Text="启动漫游";where.Text="打开已安装的版本，恢复桌面和开始菜单入口。";
        }
        using(var g=CreateGraphics()){
            float scale=Math.Min(g.DpiX/96f,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-70)/486f,(Screen.PrimaryScreen.WorkingArea.Width-28)/664f));
            if(scale>1.01f){
                Scale(new SizeF(scale,scale));
                foreach(Control item in Controls){
                    if(item is Label||item is Button){
                        var font=item.Font;
                        item.Font=FontX((int)Math.Round(font.Size*scale),font.Bold);
                    }
                }
            }
        }
    }
    static Font FontX(int pixels,bool bold){return new Font("Microsoft YaHei UI",pixels,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
    Label Txt(int x,int y,int w,int h,string s,int sz,Color color,bool b){
        var label=new Label{Text=s,Location=new Point(x,y),Size=new Size(w,h),Font=FontX(sz,b),ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
        Controls.Add(label);return label;
    }
    void ShowProgress(string s,string info,int percent){
        if(IsDisposed)return;
        if(InvokeRequired){BeginInvoke(new Action<string,string,int>(ShowProgress),s,info,percent);return;}
        status.Text=s;detail.Text=info;if(percent>=0)value=Math.Min(1000,Math.Max(0,percent));progress.Invalidate();
    }
    async void Run(){
        bool wasInstalled=Install.Installed;
        Busy=true;Install.Cancel=false;action.Enabled=false;action.Text=Install.Removing?"正在卸载":"正在安装";
        Install.Report=ShowProgress;
        where.Text=Install.Removing?"将保留相册与修改过的工程文件。":"安装到当前用户的应用目录。\n关闭后重新打开，可以继续下载。";
        try{
            await Task.Run((Action)(()=>{if(Install.Removing)Install.Remove();else Install.Setup();}));
            Ready=true;ShowProgress(Install.Removing?"程序已卸载":"安装完成，已创建桌面快捷方式。","100%",1000);
            where.Text=Install.Removing?"可以关闭本窗口。":"G 步行或飞行    M 地图    F10 拍摄 4K 快照\nF1 查看完整指南";
            action.Text=Install.Removing?"完成":"进入山野";
            if(wasInstalled&&!Install.Removing){Install.Launch();Busy=false;Close();}
        }catch(Exception ex){
            if(Install.Cancel){Busy=false;Close();return;}
            ShowProgress("暂时无法完成，已保留进度。","",0);action.Text="重试";
            MessageBox.Show(ex.GetBaseException().Message,title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }finally{Busy=false;if(!IsDisposed)action.Enabled=true;}
    }
}
}
