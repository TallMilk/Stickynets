using System.Threading;
using System.Diagnostics;
using System.Text;
namespace Stickynets;
internal sealed class App : Application
{
    private Controller? controller;
    private Mutex? mutex;
    private EventWaitHandle? wake;
    private RegisteredWaitHandle? wakeRegistration;
    [STAThread]public static void Main(string[] args)
    {
        var application=new App{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        application.DispatcherUnhandledException+=(_,e)=>{
            try{Directory.CreateDirectory(DataDirectory(args));File.AppendAllText(Path.Combine(DataDirectory(args),"errors.log"),DateTime.UtcNow+" "+e.Exception+Environment.NewLine);}catch(IOException){}
            MessageBox.Show("Stickynets encountered a problem. Your last saved notes are safe.\n\n"+e.Exception.Message,"Stickynets",MessageBoxButton.OK,MessageBoxImage.Error);e.Handled=true;
        };
        application.Startup+=(_,_)=>application.Start(args);application.Exit+=(_,_)=>application.Cleanup();application.Run();
    }
    private static string DataDirectory(string[] args)
    {
        int index=Array.IndexOf(args,"--data-dir");if(index>=0&&index+1<args.Length)return Path.GetFullPath(args[index+1]);
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Stickynets");
    }
    private void Start(string[] args)
    {
        string dir=DataDirectory(args);string key=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(dir.ToLowerInvariant())))[..16];
        mutex=new Mutex(true,@"Local\Stickynets-"+key,out bool first);
        if(!first){try{EventWaitHandle.OpenExisting(@"Local\Stickynets-Wake-"+key).Set();}catch(WaitHandleCannotBeOpenedException){}Shutdown();return;}
        wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Stickynets-Wake-"+key);
        Theme.Install();var store=new Store(dir);
        try {
            var loaded=store.Load();controller=new Controller(store,loaded.State,args.Contains("--inspect"));
            wakeRegistration=ThreadPool.RegisterWaitForSingleObject(wake,(_,_)=>Dispatcher.BeginInvoke(new Action(()=>controller.ShowAll())),null,-1,false);
            controller.Start(args.Contains("--background"));
            if(loaded.Recovered)Dialogs.Info("Notes recovered","Stickynets recovered the previous good save. The unreadable file has been preserved in your data folder.\n\n"+dir);
        }catch(Exception ex) when(ex is InvalidDataException or IOException or UnauthorizedAccessException){MessageBox.Show(ex.Message,"Could not open notes",MessageBoxButton.OK,MessageBoxImage.Error);Shutdown();}
    }
    private void Cleanup(){wakeRegistration?.Unregister(null);controller?.Dispose();wake?.Dispose();mutex?.Dispose();}
}
