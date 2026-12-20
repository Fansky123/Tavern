using System.Diagnostics;
using Tavern;

static class LaunchChecks
{
    sealed class Host:LaunchHost
    {
        public long Time;
        public override long Now=>Time;
        public bool Installed=true,Fail,CanFocus=true;
        public GameProcess Game,Platform;
        public nint Focused;
        public List<ProcessStartInfo> Starts=[];
        public override GameProcess Find(string name)
            =>name==GameInstall.Game?Game:name==GameInstall.Platform?Platform:throw new Exception(name);
        public override bool Focus(nint window){Focused=window;return CanFocus;}
        public override void Start(ProcessStartInfo info)
        {
            if(Fail)throw new System.ComponentModel.Win32Exception(2);
            Starts.Add(info);
        }
        public override bool Exists(string path)=>Installed;
        public string Folder=@"C:\Program Files (x86)\Battle.net";
        public override string? Read(string key,string name)
            =>key==@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Battle.net"&&name=="InstallLocation"?Folder:null;
    }
    public static void Run(Action<bool,string> check)
    {
        var h=new Host();
        var l=new GameLauncher(h);
        check(l.Refresh()==GameState.Ready&&h.Starts.Count==0,"checking the game never starts it");
        check(l.OpenGame()==null&&l.State==GameState.Starting&&l.OpenGame()==null&&h.Starts.Count==1,"suppress repeated launch during startup");
        var game=h.Starts.Single();
        check(l.OpenPlatform()==null&&l.OpenPlatform()==null&&h.Starts.Count==2,"launcher stays available while waiting for login");
        var platform=h.Starts.Last();
        check(game.FileName==Path.Combine(h.Folder,"Battle.net.exe")&&game.WorkingDirectory==h.Folder&&
            game.Arguments=="--exec=\"launch WTCG\""&&game.ArgumentList.Count==0,"ask Battle.net to launch Hearthstone");
        check(platform.FileName==Path.Combine(h.Folder,"Battle.net Launcher.exe")&&platform.Arguments==""&&platform.ArgumentList.Count==0,"open Battle.net only");
        foreach(var dir in new[]{@"\\server\share","Battle.net","C:Games"})
            check(GameInstall.Command(new Host{Folder=dir},true)==null,"reject invalid install directory");
        h.Time=16000;
        check(l.Refresh()==GameState.Ready,"retry after platform timeout");
        h.Game=new(true,0);
        check(l.OpenGame()==null&&l.State==GameState.Starting&&h.Starts.Count==2,"process without a window is already starting");
        h.Game=new(true,32);
        check(l.OpenGame()==null&&l.State==GameState.Running&&h.Focused==32&&h.Starts.Count==2,"focus the game without relaunching");
        h.Platform=new(true,57);
        check(l.OpenPlatform()==null&&h.Focused==57&&h.Starts.Count==2,"focus the existing platform");
        h.CanFocus=false;
        check(l.OpenGame()!=null&&h.Starts.Count==2,"blocked focus never spawns a duplicate game");
        h.Game=h.Platform=default;
        h.Installed=false;
        check(l.OpenGame()!=null&&l.OpenPlatform()!=null&&h.Starts.Count==2,"missing platform offers guidance");
        h.Installed=true;h.Fail=true;
        check(l.OpenGame()!=null&&l.State==GameState.Ready,"failed launch allows immediate retry");
        h.Fail=false;
        check(l.OpenGame()==null&&h.Starts.Count==3,"retry succeeds after platform repair");
    }
}
