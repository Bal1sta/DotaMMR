using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DotaMMR;
// App-owned messages share the same theme as the main window and entry editor.
public static class DarkMessageBox {
 public static MessageBoxResult Show(string message,string title="Dota MMR",MessageBoxButton buttons=MessageBoxButton.OK) {
  var owner=Application.Current.Windows.OfType<Window>().FirstOrDefault(w=>w.IsActive);
  var dialog=new Window {Title=title,Width=480,SizeToContent=SizeToContent.Height,MaxHeight=650,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,WindowStartupLocation=owner==null?WindowStartupLocation.CenterScreen:WindowStartupLocation.CenterOwner};
  dialog.SetResourceReference(FrameworkElement.StyleProperty,typeof(Window));
  if(owner!=null)dialog.Owner=owner;
  var panel=new StackPanel{Margin=new Thickness(26)};dialog.Content=panel;
  panel.Children.Add(new TextBlock{Text=title,FontSize=21,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,14)});
  panel.Children.Add(new ScrollViewer{MaxHeight=430,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=new TextBlock{Text=message,TextWrapping=TextWrapping.Wrap,FontSize=14,LineHeight=22,Foreground=new SolidColorBrush(Color.FromRgb(185,202,216))}});
  var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,24,0,0)};panel.Children.Add(actions);
  MessageBoxResult result=buttons==MessageBoxButton.YesNo?MessageBoxResult.No:MessageBoxResult.OK;
  if(buttons==MessageBoxButton.YesNo){var no=new Button{Content="Отмена",IsCancel=true,Background=new SolidColorBrush(Color.FromRgb(36,50,64))};no.Click+=(_,_)=>dialog.Close();actions.Children.Add(no);}
  var yes=new Button{Content=buttons==MessageBoxButton.YesNo?"Подтвердить":"Понятно",IsDefault=true};yes.Click+=(_,_)=>{result=buttons==MessageBoxButton.YesNo?MessageBoxResult.Yes:MessageBoxResult.OK;dialog.Close();};actions.Children.Add(yes);
  dialog.ShowDialog();return result;
 }
}
