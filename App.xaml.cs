using System.Windows;
using System.Runtime.InteropServices;
using System.Windows.Interop;
namespace DotaMMR;
public partial class App : Application {
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 protected override void OnStartup(StartupEventArgs e) {
  base.OnStartup(e);
  EventManager.RegisterClassHandler(typeof(Window),FrameworkElement.LoadedEvent,new RoutedEventHandler((sender,_)=>{
   if(sender is not Window window)return;
   window.Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Assets/mmr-v2.ico"));
   var handle=new WindowInteropHelper(window).Handle;
   int dark=1;DwmSetWindowAttribute(handle,20,ref dark,4);
   int caption=0x00201810;DwmSetWindowAttribute(handle,35,ref caption,4);
   int text=0x00F5F0EA;DwmSetWindowAttribute(handle,36,ref text,4);
  }));
 }
}
