namespace SpreadsheetApp;
public partial class App:Application {
 public static bool AllowClose {get;set;}
 public App(){InitializeComponent();}
 protected override Window CreateWindow(IActivationState? state){var window=new Window(new AppShell()){Width=1250,Height=850};window.Created+=(_,_)=>{
#if WINDOWS
 var native=(Microsoft.UI.Xaml.Window)window.Handler!.PlatformView!;bool asking=false;native.AppWindow.Closing+=async(_,args)=>{if(AllowClose)return;args.Cancel=true;if(asking)return;asking=true;try{AllowClose=await window.Page!.DisplayAlertAsync("Вихід","Чи дійсно ви хочете завершити роботу з програмою?","Так","Ні");if(AllowClose)native.Close();}finally{asking=false;}};
#endif
 };return window;}
}