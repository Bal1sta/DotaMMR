using MessageBox = DotaMMR.DarkMessageBox;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
namespace DotaMMR;
public sealed class EntryDialog : Window {
 readonly TextBox rating=new(),date=new(),note=new();
 readonly bool initial;
 readonly TextBlock validation=new(){Foreground=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(244,133,147)),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,14,0,0),Visibility=Visibility.Collapsed};
 public int Mmr {get;private set;}
 public DateTime At {get;private set;}
 public string Note=>note.Text.Trim();
 public EntryDialog(string title,int mmr,DateTime at,string text,bool isInitial) {
  SetResourceReference(StyleProperty,typeof(Window));initial=isInitial;Title=title;Width=450;SizeToContent=SizeToContent.Height;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;
  var panel=new StackPanel{Margin=new Thickness(24)};Content=panel;
  panel.Children.Add(new TextBlock{Text=title,FontSize=23,Margin=new Thickness(0,0,0,20)});
  Label(panel,"MMR");rating.Text=mmr.ToString();rating.FontSize=26;rating.FontWeight=FontWeights.SemiBold;panel.Children.Add(rating);
  if(!initial){Label(panel,"Дата и время (дд.мм.гггг чч:мм:сс)");date.Text=at.ToString("dd.MM.yyyy HH:mm:ss");panel.Children.Add(date);Label(panel,"Заметка — необязательно");note.Text=text;note.MaxLength=500;note.Height=75;note.AcceptsReturn=true;note.TextWrapping=TextWrapping.Wrap;panel.Children.Add(note);}
  else panel.Children.Add(new TextBlock{Text="Это отправная точка. Она не считается матчем.",Margin=new Thickness(0,14,0,0),TextWrapping=TextWrapping.Wrap});
  panel.Children.Add(validation);
  foreach(var field in new[]{rating,date,note})field.TextChanged+=(_,_)=>validation.Visibility=Visibility.Collapsed;
  panel.Children.Add(new TextBlock{Text="Enter — сохранить   ·   Esc — отменить",Foreground=System.Windows.Media.Brushes.LightSlateGray,FontSize=12,Margin=new Thickness(0,18,0,0)});
  var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,16,0,0)};
  var cancel=new Button{Content="Отмена",IsCancel=true,Background=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(36,50,64))};var save=new Button{Content="Сохранить",IsDefault=true};save.Click+=Save;buttons.Children.Add(cancel);buttons.Children.Add(save);panel.Children.Add(buttons);
  Loaded+=(_,_)=>{rating.Focus();rating.SelectAll();};
 }
 static void Label(Panel p,string text)=>p.Children.Add(new TextBlock{Text=text,Margin=new Thickness(0,12,0,7)});
 void Save(object sender,RoutedEventArgs e){
  if(!int.TryParse(rating.Text,out int value)||value<0||value>100000){validation.Text="Введи целый рейтинг от 0 до 100 000.";validation.Visibility=Visibility.Visible;rating.Focus();return;}
  DateTime at=DateTime.Now;
  if(!initial&&(!DateTime.TryParseExact(date.Text,"dd.MM.yyyy HH:mm:ss",CultureInfo.InvariantCulture,DateTimeStyles.None,out at)||at.Year<2000||at>DateTime.Now)){validation.Text="Проверь дату: дд.мм.гггг чч:мм:сс. Будущую дату указать нельзя.";validation.Visibility=Visibility.Visible;date.Focus();return;}
  Mmr=value;At=at;DialogResult=true;
 }
}

