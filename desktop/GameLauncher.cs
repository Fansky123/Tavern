using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Tavern;

enum GameState { Ready, Starting, Running }
readonly record struct GameProcess(bool Exists,nint Window);

// A running process may not have created its window yet. Do not launch another copy.
sealed class GameLauncher(LaunchHost host)
{
    long nextProbe,gameUntil,platformUntil;
    public GameState State { get; private set; }

    public GameState Refresh(bool now=false)
    {
        if(now||host.Now>=nextProbe)Observe();
        return State;
    }
    GameProcess Observe()
    {
        var game=host.Find(GameInstall.Game);
        if(game.Window!=0)gameUntil=0;
        State=game.Window!=0?GameState.Running:
            game.Exists||gameUntil>host.Now?GameState.Starting:GameState.Ready;
        nextProbe=host.Now+(State==GameState.Starting?650:4000);
        return game;
    }
    public string? OpenGame()
    {
        var game=Observe();
        if(game.Window!=0)return host.Focus(game.Window)?null:"游戏已在运行。请按 Alt + Tab 切回游戏。";
        if(State==GameState.Starting)return null;
        var error=Start(true);
        if(error==null)
        {
            gameUntil=host.Now+15000;
            State=GameState.Starting;
            nextProbe=host.Now+650;
        }
        return error;
    }
    public string? OpenPlatform()
    {
        var platform=host.Find(GameInstall.Platform);
        if(platform.Window!=0&&host.Focus(platform.Window))return null;
        if(host.Now<platformUntil)return null;
        var error=Start(false);
        if(error==null)platformUntil=host.Now+3000;
        return error;
    }
    string? Start(bool game)
    {
        try
        {
            var info=GameInstall.Command(host,game);
            if(info==null)return GameInstall.Missing(game);
            host.Start(info);
            return null;
        }
        catch(Win32Exception e) when(e.NativeErrorCode==1223){return "启动已取消。";}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException or ArgumentException or System.Security.SecurityException)
        {
            return GameInstall.Failed(game);
        }
    }
}

class LaunchHost
{
    public virtual long Now=>Environment.TickCount64;
    public virtual string? Read(string key,string name)
        =>OperatingSystem.IsWindows()?Registry.GetValue(key,name,null) as string:null;
    public virtual bool Exists(string path)=>File.Exists(path);
    public virtual void Start(ProcessStartInfo info){using var process=Process.Start(info);}
    public virtual GameProcess Find(string name)
    {
        bool found=false;
        try
        {
            using var self=Process.GetCurrentProcess();
            int session=self.SessionId;
            var matches=Process.GetProcessesByName(name);
            try
            {
                foreach(var p in matches)
                {
                    try
                    {
                        if(p.SessionId!=session)continue;
                        found=true;
                        var h=p.MainWindowHandle;
                        if(h!=0)return new(true,h);
                    }
                    catch(Exception e) when(e is InvalidOperationException or Win32Exception){}
                }
            }
            finally{foreach(var p in matches)p.Dispose();}
        }
        catch(Exception e) when(e is InvalidOperationException or Win32Exception){}
        return new(found,0);
    }
    public virtual bool Focus(nint window)
    {
        if(IsIconic(window))ShowWindowAsync(window,9); // SW_RESTORE
        return SetForegroundWindow(window)||GetForegroundWindow()==window;
    }
    [DllImport("user32.dll")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(nint hwnd,int command);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
}

// Only use registered installs. In particular, never execute a program next
// to an imported Power.log or pass through a registry command line.
static class GameInstall
{
    public const string Game="Hearthstone",Platform="Battle.net";
    public static string Missing(bool game)=>"未找到战网客户端。请先安装或修复战网，再重试。";
    public static string Failed(bool game)=>game?"无法启动炉石传说。请打开战网，检查登录状态和游戏安装。":"无法打开战网，请检查客户端安装。";

    public static ProcessStartInfo? Command(LaunchHost host,bool game)
    {
        foreach(var root in new[]{@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node",@"HKEY_LOCAL_MACHINE\SOFTWARE",@"HKEY_CURRENT_USER\SOFTWARE"})
        {
            string key=root+@"\Microsoft\Windows\CurrentVersion\Uninstall\Battle.net";
            var folder=host.Read(key,"InstallLocation")?.Trim().Trim('"');
            if(folder==null||folder.Length<3||!char.IsAsciiLetter(folder[0])||folder[1]!=':'||!Path.IsPathFullyQualified(folder))continue;
            var path=Path.Combine(folder,game?"Battle.net.exe":"Battle.net Launcher.exe");
            if(!game&&!host.Exists(path))path=Path.Combine(folder,"Battle.net.exe");
            if(!host.Exists(path))continue;
            var info=new ProcessStartInfo(path){WorkingDirectory=folder,UseShellExecute=true};
            // The Hearthstone desktop shortcut can stop at the game's store page.
            // Ask Battle.net to start the game in its current region and session.
            if(game)info.Arguments="--exec=\"launch WTCG\"";
            return info;
        }
        return null;
    }
}
