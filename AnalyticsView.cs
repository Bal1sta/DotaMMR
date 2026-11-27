using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
namespace DotaMMR;
public sealed class AnalyticsView : UserControl {
 TrackerData data;
 Dictionary<DateTime,DayResult> days;
 readonly Grid calendar=new(),statistics=new();
 readonly UniformGrid dates=new(){Columns=7,Rows=6};
 readonly TextBlock monthText=new(),dayTitle=new(),daySummary=new(),empty=new();
 readonly DataGrid matches=new();
 readonly Button previous=new(){Content="‹"},next=new(){Content="›"};
 DateTime month,selected;
 static readonly CultureInfo Ru=CultureInfo.GetCultureInfo("ru-RU");
 static Brush B(string hex)=>(Brush)new BrushConverter().ConvertFromString(hex)!;
 static string Signed(int n)=>n>0?"+"+n:n.ToString();
 public AnalyticsView(TrackerData snapshot){
  data=snapshot;days=Analytics.Days(data).ToDictionary(x=>x.Day);
  selected=days.Count>0?days.Keys.Max():DateTime.Today;month=new DateTime(selected.Year,selected.Month,1);
  var root=new Grid();Content=root;root.Children.Add(calendar);root.Children.Add(statistics);
  BuildCalendar();BuildStats();ShowStatistics(false);SelectDay(selected);
 }
 public void UpdateData(TrackerData snapshot){
  data=snapshot;days=Analytics.Days(data).ToDictionary(x=>x.Day);
  statistics.Children.Clear();BuildStats();SelectDay(selected);
 }
 public void ShowStatistics(bool stats){calendar.Visibility=stats?Visibility.Collapsed:Visibility.Visible;statistics.Visibility=stats?Visibility.Visible:Visibility.Collapsed;}
 void BuildCalendar(){
  calendar.ColumnDefinitions.Add(new(){Width=new GridLength(1.1,GridUnitType.Star)});calendar.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
  var left=new Grid();left.RowDefinitions.Add(new(){Height=GridLength.Auto});left.RowDefinitions.Add(new(){Height=GridLength.Auto});left.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});left.RowDefinitions.Add(new(){Height=GridLength.Auto});calendar.Children.Add(left);
  var nav=new DockPanel{Margin=new Thickness(0,0,0,18)};var controls=new StackPanel{Orientation=Orientation.Horizontal};previous.Padding=next.Padding=new Thickness(13,6,13,6);controls.Children.Add(previous);controls.Children.Add(next);DockPanel.SetDock(controls,Dock.Right);nav.Children.Add(controls);monthText.FontSize=20;monthText.FontWeight=FontWeights.SemiBold;monthText.VerticalAlignment=VerticalAlignment.Center;nav.Children.Add(monthText);left.Children.Add(nav);
  previous.Click+=(_,_)=>{month=month.AddMonths(-1);RenderMonth();};next.Click+=(_,_)=>{month=month.AddMonths(1);RenderMonth();};
  var weekdays=new UniformGrid{Columns=7,Margin=new Thickness(0,0,0,8)};foreach(var label in new[]{"ПН","ВТ","СР","ЧТ","ПТ","СБ","ВС"})weekdays.Children.Add(new TextBlock{Text=label,TextAlignment=TextAlignment.Center,Foreground=B("#8FA3B7"),FontSize=11});Grid.SetRow(weekdays,1);left.Children.Add(weekdays);
  Grid.SetRow(dates,2);left.Children.Add(dates);
  var legend=new TextBlock{Text="Зелёный — плюс MMR  ·  Красный — минус\nЗолотой — итог 0  ·  Серый — без матчей",Foreground=B("#8FA3B7"),FontSize=12,LineHeight=22,Margin=new Thickness(3,14,0,0)};Grid.SetRow(legend,3);left.Children.Add(legend);
  var detail=new Grid{Margin=new Thickness(22,0,0,0)};detail.RowDefinitions.Add(new(){Height=GridLength.Auto});detail.RowDefinitions.Add(new(){Height=GridLength.Auto});detail.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});Grid.SetColumn(detail,1);calendar.Children.Add(detail);
  dayTitle.FontSize=20;dayTitle.FontWeight=FontWeights.SemiBold;detail.Children.Add(dayTitle);
  daySummary.Foreground=B("#A6B8C8");daySummary.TextWrapping=TextWrapping.Wrap;daySummary.LineHeight=23;daySummary.Margin=new Thickness(0,10,0,18);Grid.SetRow(daySummary,1);detail.Children.Add(daySummary);
  matches.AutoGenerateColumns=false;matches.IsReadOnly=true;matches.CanUserAddRows=false;matches.CanUserReorderColumns=false;matches.HeadersVisibility=DataGridHeadersVisibility.Column;matches.RowHeight=44;matches.ColumnHeaderHeight=34;matches.Background=B("#17212C");matches.RowBackground=B("#17212C");matches.AlternatingRowBackground=B("#1C2834");matches.BorderThickness=new Thickness(0);matches.GridLinesVisibility=DataGridGridLinesVisibility.None;matches.Foreground=B("#EAF0F5");
  matches.Columns.Add(new DataGridTextColumn{Header="Время",Binding=new Binding("At"){StringFormat="HH:mm"},Width=80});matches.Columns.Add(new DataGridTextColumn{Header="MMR",Binding=new Binding("Mmr"),Width=75});matches.Columns.Add(new DataGridTextColumn{Header="±",Binding=new Binding("DeltaLabel"),Width=65});matches.Columns.Add(new DataGridTextColumn{Header="Заметка",Binding=new Binding("Note"),Width=new DataGridLength(1,DataGridLengthUnitType.Star)});
  Grid.SetRow(matches,2);detail.Children.Add(matches);empty.Text="В этот день матчей нет";empty.Foreground=B("#8FA3B7");empty.HorizontalAlignment=HorizontalAlignment.Center;empty.VerticalAlignment=VerticalAlignment.Center;Grid.SetRow(empty,2);detail.Children.Add(empty);
 }
 void RenderMonth(){
  monthText.Text=Ru.TextInfo.ToTitleCase(month.ToString("MMMM yyyy",Ru));dates.Children.Clear();previous.IsEnabled=month>new DateTime(2000,1,1);next.IsEnabled=month<new DateTime(DateTime.Today.Year,DateTime.Today.Month,1);
  int offset=((int)month.DayOfWeek+6)%7,count=DateTime.DaysInMonth(month.Year,month.Month);
  for(int slot=0;slot<42;slot++){
   int number=slot-offset+1;if(number<1||number>count){dates.Children.Add(new Border());continue;}
   DateTime date=month.AddDays(number-1);days.TryGetValue(date,out var result);
   string color=result==null?"#17212C":result.Delta>0?"#1D4939":result.Delta<0?"#4C2935":"#4A4026";
   var cell=new Button{Background=B(color),Margin=new Thickness(3),Padding=new Thickness(5),BorderThickness=new Thickness(date==selected?2:1),BorderBrush=B(date==selected?"#8CEBC4":date==DateTime.Today?"#71899D":"#263544"),ToolTip=result==null?date.ToString("d MMMM",Ru)+" · без матчей":$"{date:d}: матчей: {result.Matches.Count} · {Signed(result.Delta)} MMR"};
   var content=new StackPanel{VerticalAlignment=VerticalAlignment.Center};content.Children.Add(new TextBlock{Text=number.ToString(),TextAlignment=TextAlignment.Center,FontSize=15,FontWeight=date==DateTime.Today?FontWeights.Bold:FontWeights.Normal});content.Children.Add(new TextBlock{Text=result==null?"—":Signed(result.Delta),TextAlignment=TextAlignment.Center,FontSize=12,Margin=new Thickness(0,5,0,0),Foreground=B(result==null?"#61778B":result.Delta>0?"#8CEBC4":result.Delta<0?"#FFADB8":"#E8C987")});cell.Content=content;cell.Click+=(_,_)=>SelectDay(date);dates.Children.Add(cell);
  }
 }
 void SelectDay(DateTime date){selected=date;dayTitle.Text=date.ToString("d MMMM yyyy",Ru);days.TryGetValue(date,out var result);matches.ItemsSource=result?.Matches.AsEnumerable().Reverse().ToList();empty.Visibility=result==null?Visibility.Visible:Visibility.Collapsed;
  if(result==null)daySummary.Text="Выбери день с играми в календаре.";
  else{var first=result.Matches[0];var last=result.Matches[^1];daySummary.Text=$"{Signed(result.Delta)} MMR · матчей: {result.Matches.Count}\nПобед: {result.Wins} · поражений: {result.Losses} · без изменения: {result.Matches.Count-result.Wins-result.Losses}\nРейтинг: {first.Mmr-first.Delta:N0} → {last.Mmr:N0}";}
  RenderMonth();
 }
 void BuildStats(){
  var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto};statistics.Children.Add(scroll);var cards=new UniformGrid{Columns=2};scroll.Content=cards;
  void Card(string label,string value,string note,string accent="#EAF0F5"){
   var panel=new StackPanel();panel.Children.Add(new TextBlock{Text=label.ToUpper(Ru),FontSize=11,Foreground=B("#8FA3B7")});panel.Children.Add(new TextBlock{Text=value,FontSize=28,FontWeight=FontWeights.SemiBold,Foreground=B(accent),Margin=new Thickness(0,8,0,6),TextWrapping=TextWrapping.Wrap});panel.Children.Add(new TextBlock{Text=note,FontSize=13,Foreground=B("#A6B8C8"),TextWrapping=TextWrapping.Wrap,LineHeight=20});cards.Children.Add(new Border{Background=B("#17212C"),CornerRadius=new CornerRadius(12),Padding=new Thickness(20),Margin=new Thickness(0,0,14,14),MinHeight=148,Child=panel});
  }
  var best=Analytics.BestDay(data);Card("Лучший день",best==null?"—":Signed(best.Delta)+" MMR",best==null?"Добавь первый матч":$"{best.Day.ToString("d MMMM yyyy",Ru)} · матчей: {best.Matches.Count}",best==null?"#EAF0F5":best.Delta>=0?"#6DDBAE":"#F48593");
  Card("Максимальная просадка",Analytics.Drawdown(data)+" MMR","Наибольшее падение от достигнутого пика до последующего минимума", "#F48593");
  var average=Analytics.Average(data);Card("Среднее за игру",average.HasValue?average.Value.ToString("+0.0;-0.0;0.0",Ru)+" MMR":"—","Суммарное изменение / число записанных матчей",average>=0?"#6DDBAE":"#F48593");
  Card("Игровые дни",days.Count.ToString(),$"Всего матчей: {data.Entries.Count}\nДней в плюс: {days.Values.Count(x=>x.Delta>0)} · в минус: {days.Values.Count(x=>x.Delta<0)} · итог 0: {days.Values.Count(x=>x.Delta==0)}");
  foreach(int n in new[]{10,20}){var recent=Analytics.Recent(data,n);Card($"Последние {n} матчей",recent.Count==0?"—":Signed(recent.Delta)+" MMR",$"Учтено {recent.Count} из {n} матчей\nПобед: {recent.Wins} · поражений: {recent.Losses} · без изменения: {recent.Count-recent.Wins-recent.Losses}\n"+(recent.WinRate.HasValue?$"Процент побед: {recent.WinRate:0.#}%":"Пока нет матчей"),recent.Delta>=0?"#6DDBAE":"#F48593");}
 }
}



