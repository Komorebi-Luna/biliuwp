using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;

[assembly: AssemblyTitle("BiliUWP Native · 非官方社区版离线安装")]
[assembly: AssemblyCompany("Komorebi-Luna")]
[assembly: AssemblyVersion("__VERSION__")]

internal static class Setup
{
    const string Version = "__VERSION__";
    const string Digest = "__SHA256__";
    const string Title = "BiliUWP Native  " + Version + "   |   非官方社区版";

    static bool Confirm(string folder)
    {
        using (Form form = new Form()) {
            form.Text = Title;
            form.Font = new Font("Microsoft YaHei UI", 10);
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MinimizeBox = false;
            form.MaximizeBox = false;
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.ClientSize = new Size(610, 447);
            var intro = new Label { Left=22, Top=18, Width=570, Height=212,
                Text="安装 BiliUWP Native  " + Version + "    ·    Windows x64 / x86\r\n\r\n" +
                "本项目由社区独立维护，与哔哩哔哩官方无隶属或合作关系，未获其认可。\r\n" +
                "历史版本含旧授权入口，可能向第三方发送登录凭据。请勿授权 BiliPlus，建议免登录使用。请遵守平台规则及内容授权。\r\n\r\n" +
                "首次安装会请求管理员确认，将自签名证书加入本机“受信任人”。此信任对整台电脑生效，卸载应用后仍会保留。请核对证书指纹：\r\n" +
                "15033EC71C0DFE43EEA266A92E43442DD6AD7DA7" };
            var view = new TextBox { Left=22, Top=233, Width=566, Height=142, ReadOnly=true, Multiline=true, ScrollBars=ScrollBars.Vertical, MaxLength=0 };
            var notes = new System.Text.StringBuilder();
            foreach (var name in new[]{"NOTICE.md", "LICENSE"}) notes.AppendLine(File.ReadAllText(Path.Combine(folder,name)));
            foreach (var file in Directory.GetFiles(Path.Combine(folder,"licenses"))) {
                notes.AppendLine("\r\n----- " + Path.GetFileName(file) + " -----");
                notes.AppendLine(File.ReadAllText(file));
            }
            view.Text = notes.ToString().Replace("\r\n","\n").Replace("\n","\r\n");
            view.Select(0,0);
            var install = new Button { Text="同意适用许可并安装", Left=296, Top=392, Width=184, Height=36, DialogResult=DialogResult.OK };
            var cancel = new Button { Text="取消", Left=491, Top=392, Width=97, Height=36, DialogResult=DialogResult.Cancel };
            form.Controls.AddRange(new Control[]{intro,view,cancel,install});
            form.CancelButton = cancel;
            form.ActiveControl = cancel;
            return form.ShowDialog()==DialogResult.OK;
        }
    }

    [STAThread]
    static int Main(string[] args)
    {
        bool check = args.Length==1 && args[0]=="--verify-only";
        bool extract = args.Length==2 && args[0]=="--extract";
        if (!check && !extract && args.Length!=0) return 2;
        string temp = Path.Combine(Path.GetTempPath(),"BiliUWP-"+Guid.NewGuid().ToString("N"));
        try {
            string target = extract ? Path.GetFullPath(args[1]) : temp;
            if (Directory.Exists(target) || File.Exists(target)) throw new IOException("目标路径已存在。");
            using (Stream payload=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload"))
            using (SHA256 hash=SHA256.Create()) {
                if (BitConverter.ToString(hash.ComputeHash(payload)).Replace("-","")!=Digest)
                    throw new IOException("安装文件损坏，请从 GitHub Release 重新获取。");
                payload.Position=0;
                using (var zip=new ZipArchive(payload,ZipArchiveMode.Read)) zip.ExtractToDirectory(target);
            }
            if (extract) return 0;
            Application.EnableVisualStyles();
            if (!check && !Confirm(temp)) return 2;
            string system = Environment.SystemDirectory;
            string ps = Path.Combine(system,@"WindowsPowerShell\v1.0\powershell.exe");
            string script = Path.Combine(temp,"Install.ps1");
            var start = new ProcessStartInfo(ps,"-NoLogo -NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File \"" + script + "\" -Version " + Version + (check ? " -VerifyOnly" : ""));
            start.UseShellExecute=false;
            start.CreateNoWindow=true;
            start.WorkingDirectory=system;
            using (var p=Process.Start(start)) {
                p.WaitForExit();
                if (p.ExitCode!=0) {
                    var err=Path.Combine(temp,"error.txt");
                    throw new Exception(File.Exists(err) ? File.ReadAllText(err) : "Windows 未完成部署。请确认系统版本和设备策略支持 MSIX 与 Windows PowerShell。");
                }
            }
            if (!check) MessageBox.Show("已安装 " + Version + "。请从开始菜单打开“哔哩哔哩 UWP 修复版”。",Title);
            return 0;
        } catch (Exception ex) {
            if (args.Length==0) MessageBox.Show(ex.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        } finally {
            if (!extract && Directory.Exists(temp)) try { Directory.Delete(temp,true); } catch (IOException) {} catch (UnauthorizedAccessException) {}
        }
    }
}
