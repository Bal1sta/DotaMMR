using MessageBox = DotaMMR.DarkMessageBox;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;
namespace DotaMMR;
public partial class MainWindow : Window {
 readonly Storage storage=new();
 TrackerData data=new();
 bool ready;
 AnalyticsView? analyticsView;
 static Brush Green => new SolidColorBrush(Color.FromRgb(109,219,174));
 static Brush Red => new SolidColorBrush(Color.FromRgb(244,133,147));
 public MainWindow() {
  InitializeComponent();
  try { data=storage.Load(); }
  catch(Exception ex) {
   if(File.Exists(storage.FilePath+".bak") && MessageBox.Show("Основной файл не удалось прочитать. Загрузить предыдущую автоматическую копию?\n"+ex.Message,"Восстановление",MessageBoxButton.YesNo)==MessageBoxResult.Yes) {
    try { data=Storage.Read(storage.FilePath+".bak"); File.Copy(storage.FilePath,storage.FilePath+".damaged-"+DateTime.Now.ToString("yyyyMMddHHmmss"),true); storage.Save(data); }
    catch(Exception backupError) { MessageBox.Show(backupError.Message,"Ошибка восстановления"); Close(); return; }
   } else { MessageBox.Show("Данные оставлены без изменений. Приложение будет закрыто.\n"+ex.Message,"Ошибка чтения"); Close(); return; }
  }
  ready=true; Refresh();
  CommandBindings.Add(new CommandBinding(ApplicationCommands.Undo,(_,_)=>Undo_Click(this,new RoutedEventArgs()),(_,e)=>e.CanExecute=data.Undo!=null));
  InputBindings.Add(new KeyBinding(ApplicationCommands.Undo,Key.Z,ModifierKeys.Control));
  var addCommand=new RoutedCommand();CommandBindings.Add(new CommandBinding(addCommand,(_,_)=>Add_Click(this,new RoutedEventArgs())));InputBindings.Add(new KeyBinding(addCommand,Key.N,ModifierKeys.Control));
  var searchCommand=new RoutedCommand();CommandBindings.Add(new CommandBinding(searchCommand,(_,_)=>{Tab_Click(HistoryTab,new RoutedEventArgs());HistorySearch.Focus();HistorySearch.SelectAll();}));InputBindings.Add(new KeyBinding(searchCommand,Key.F,ModifierKeys.Control));
  var tabs=new[]{OverviewTab,HistoryTab,CalendarTab,StatisticsTab};for(int i=0;i<tabs.Length;i++){var button=tabs[i];var command=new RoutedCommand();CommandBindings.Add(new CommandBinding(command,(_,_)=>Tab_Click(button,new RoutedEventArgs())));InputBindings.Add(new KeyBinding(command,Key.D1+i,ModifierKeys.Control));}
 }
 List<MatchRow> Filtered() {
  DateTime since=PeriodBox.SelectedIndex switch {1=>DateTime.Today,2=>DateTime.Today.AddDays(-6),3=>DateTime.Today.AddDays(-29),_=>DateTime.MinValue};
  return Stats.Rows(data).Where(r=>r.At>=since).ToList();
 }
 void Refresh() {
  var all=Stats.Rows(data); var rows=Filtered(); int current=all.LastOrDefault()?.Mmr??data.InitialMmr??0;
  CurrentText.Text=data.InitialMmr==null?"—":current.ToString("N0");
  if(data.InitialMmr is null) {
   CurrentRankBadge.Rank=null;CurrentRankBadge.Visibility=Visibility.Collapsed;
   RankProgress.Visibility=Visibility.Collapsed;RankProgress.Value=0;
   RankText.Text="Ранг не определён";NextRankText.Text="Укажи начальный MMR";RankText.ToolTip=null;
  } else {
   var rank=Ranks.ForMmr(current);
   CurrentRankBadge.Rank=rank;CurrentRankBadge.Visibility=Visibility.Visible;
   RankProgress.Visibility=Visibility.Visible;
   RankProgress.Value=rank.NextMinimum is int upper?100.0*(current-rank.Minimum)/(upper-rank.Minimum):100;
   RankProgress.ToolTip=rank.NextMinimum is int target?$"{current-rank.Minimum} / {target-rank.Minimum} MMR к следующей ступени":"Высший ранг в выбранной таблице";
   RankText.Text=rank.ShortLabel;
   NextRankText.Text=rank.NextMinimum is int next?$"До следующего — {next-current:N0} MMR":"Высший ранг в таблице";
   RankText.ToolTip=$"{rank.EnglishName} {rank.Stars} · от {rank.Minimum:N0} MMR\nПороги из твоей таблицы Season 4."+(rank.NextMinimum is int n?$"\nСледующий: {Ranks.ForMmr(n).ShortLabel} — {n:N0} MMR":"\nПорог Immortal в таблице не указан.");
  }
  PeakText.Text="Рекорд: "+(data.InitialMmr==null?"—":Math.Max(data.InitialMmr.Value,all.Select(r=>r.Mmr).DefaultIfEmpty(0).Max()).ToString("N0"));
  int delta=rows.Sum(r=>r.Delta); DeltaText.Text=Signed(delta); DeltaText.Foreground=delta>=0?Green:Red;
  GainLossText.Text=$"+{rows.Where(r=>r.Delta>0).Sum(r=>r.Delta)} / {rows.Where(r=>r.Delta<0).Sum(r=>r.Delta)} MMR";
  int wins=rows.Count(r=>r.Delta>0); WinText.Text=rows.Count==0?"—":$"{100.0*wins/rows.Count:0.#}%";
  GamesText.Text=$"Побед: {wins} · поражений: {rows.Count(r=>r.Delta<0)}\nВсего матчей: {rows.Count}";
  var streak=Stats.Streaks(all); StreakText.Text=streak.current==0?"Нет серии":$"{Math.Abs(streak.current)} "+(streak.current>0?Plural(Math.Abs(streak.current),"победа","победы","побед"):Plural(Math.Abs(streak.current),"поражение","поражения","поражений")); StreakText.Foreground=streak.current>=0?Green:Red;
  BestText.Text=$"Лучшая серия побед: {streak.best}";
  BaselineText.Text="Старт: "+(data.InitialMmr?.ToString("N0")??"ещё не задан");
  RefreshHistory();
  AddButton.Content=data.InitialMmr==null?"+ Указать стартовый MMR":"+ Записать MMR";
  UndoButton.IsEnabled=data.Undo!=null;
  UndoButton.ToolTip=data.Undo==null?"Пока нечего отменять":$"Отменить: {data.Undo.Description} (Ctrl+Z)";
  StatusText.Text="● История сохраняется автоматически";
  StatusText.ToolTip="Файл истории: "+storage.FilePath+"\nПобеды и поражения определяются по изменению MMR.";
  DrawChart();
  analyticsView?.UpdateData(data.Copy());
 }
 void RefreshHistory(){
  if(!ready)return;
  var selectedId=(History.SelectedItem as MatchRow)?.Id;
  string query=HistorySearch.Text.Trim();int result=HistoryResultBox.SelectedIndex;
  var rows=Filtered().Where(r=>(result==0||result==1&&r.Delta>0||result==2&&r.Delta<0||result==3&&r.Delta==0)&&(query.Length==0||$"{r.Note} {r.Mmr} {r.RankLabel} {r.DateLabel} {r.Result}".Contains(query,StringComparison.OrdinalIgnoreCase))).Reverse().ToList();
  History.ItemsSource=rows;
  if(selectedId!=null)History.SelectedItem=rows.FirstOrDefault(r=>r.Id==selectedId);
  HistoryCountText.Text=$"Показано {rows.Count} из {data.Entries.Count} матчей";
  HistoryEmpty.Visibility=rows.Count==0?Visibility.Visible:Visibility.Collapsed;
  HistoryEmptyTitle.Text=data.Entries.Count==0?"Пока нет матчей":"Ничего не найдено";
  HistoryEmptyNote.Text=data.Entries.Count==0?"Нажми «Записать MMR» после первой игры.":"Измени период, результат или поисковый запрос.";
  UpdateSelectionActions();
 }
 void UpdateSelectionActions(){bool selected=History.SelectedItem is MatchRow;EditButton.IsEnabled=DeleteButton.IsEnabled=selected;}
 void History_SelectionChanged(object sender,SelectionChangedEventArgs e){if(ready)UpdateSelectionActions();}
 void HistorySearch_Changed(object sender,TextChangedEventArgs e){if(ready)RefreshHistory();}
 void HistoryFilter_Changed(object sender,SelectionChangedEventArgs e){if(ready)RefreshHistory();}
 static string Signed(int n)=>n>0?"+"+n:n.ToString();
 static string Plural(int n,string one,string few,string many)=>n%100 is >=11 and <=14?many:n%10==1?one:n%10 is >=2 and <=4?few:many;
 bool Commit(TrackerData next,string description="изменение") {
  try { next.Undo=UndoSnapshot.From(data,description);storage.Save(next); data=next; Refresh(); return true; }
  catch(Exception ex) { MessageBox.Show("Изменения не сохранены.\n"+ex.Message,"Ошибка записи"); return false; }
 }
 void Undo_Click(object sender,RoutedEventArgs e){
  if(data.Undo==null)return;
  try{var previous=data.Undo.Restore();storage.Save(previous);data=previous;Refresh();CommandManager.InvalidateRequerySuggested();}
  catch(Exception ex){MessageBox.Show("Не удалось отменить действие.\n"+ex.Message,"Ошибка записи");}
 }
 void Tab_Click(object sender,RoutedEventArgs e){
  int tab=int.Parse((string)((Button)sender).Tag);
  OverviewPanel.Visibility=tab==0?Visibility.Visible:Visibility.Collapsed;
  AnalyticsHost.Visibility=tab==1||tab==2?Visibility.Visible:Visibility.Collapsed;
  FullHistoryHost.Visibility=tab==3?Visibility.Visible:Visibility.Collapsed;
  if(tab==1||tab==2){
   if(analyticsView==null){analyticsView=new AnalyticsView(data.Copy());AnalyticsHost.Content=analyticsView;}
   analyticsView.ShowStatistics(tab==2);
  }
  foreach(var button in new[]{OverviewTab,HistoryTab,CalendarTab,StatisticsTab})button.Background=new SolidColorBrush((Color)ColorConverter.ConvertFromString(int.Parse((string)button.Tag)==tab?"#247958":"#17212C"));
  PageTitle.Text=tab switch{1=>"Календарь результатов",2=>"Статистика рейтинга",3=>"История матчей",_=>"Твой рейтинг. Твой прогресс."};
  PageSubtitle.Text=tab switch{1=>"Выбери день, чтобы посмотреть его матчи и итог.",2=>"Твои результаты за всё время и последние матчи.",3=>"Все записи, рейтинг и результаты — больше места для истории.",_=>"Запиши рейтинг после матча — остальное посчитаем."};
 }
 void Add_Click(object sender,RoutedEventArgs e) {
  bool initial=data.InitialMmr==null;
  var dlg=new EntryDialog(initial?"Начальный рейтинг":"Рейтинг после матча", initial?0:Stats.Rows(data).LastOrDefault()?.Mmr??data.InitialMmr??0,DateTime.Now,"",initial) {Owner=this};
  if(dlg.ShowDialog()!=true)return;
  var next=data.Copy(); if(initial) next.InitialMmr=dlg.Mmr; else next.Entries.Add(new Entry{Mmr=dlg.Mmr,At=dlg.At,Note=dlg.Note}); Commit(next,initial?"начальный рейтинг":"добавление матча");
 }
 void Edit_Click(object sender,RoutedEventArgs e) {
  if(History.SelectedItem is not MatchRow row) { MessageBox.Show("Выбери запись в истории.");return; }
  var dlg=new EntryDialog("Изменить запись",row.Mmr,row.At,row.Note,false){Owner=this}; if(dlg.ShowDialog()!=true)return;
  var next=data.Copy();var entry=next.Entries.Single(x=>x.Id==row.Id);entry.Mmr=dlg.Mmr;entry.At=dlg.At;entry.Note=dlg.Note;Commit(next,"изменение матча");
 }
 void Delete_Click(object sender,RoutedEventArgs e) {
  if(History.SelectedItem is not MatchRow row)return;
  if(MessageBox.Show("Удалить запись? Изменения последующих матчей будут пересчитаны.","Удаление",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  var next=data.Copy();next.Entries.RemoveAll(x=>x.Id==row.Id);Commit(next,"удаление матча");
 }
 void Export_Click(object sender,RoutedEventArgs e) {
  var dlg=new SaveFileDialog{Filter="Копия MMR (*.json)|*.json",FileName="DotaMMR-"+DateTime.Now.ToString("yyyy-MM-dd")+".json"};
  if(dlg.ShowDialog()!=true)return;
  try { if(System.IO.Path.GetFullPath(dlg.FileName).Equals(storage.FilePath,StringComparison.OrdinalIgnoreCase)) throw new IOException("Выбери другой путь для резервной копии."); Storage.Export(data,dlg.FileName);MessageBox.Show("Резервная копия сохранена."); }catch(Exception ex){MessageBox.Show(ex.Message,"Ошибка экспорта");}
 }
 void Import_Click(object sender,RoutedEventArgs e) {
  var dlg=new OpenFileDialog{Filter="Копия MMR (*.json)|*.json"};if(dlg.ShowDialog()!=true)return;
  try { var next=Storage.Read(dlg.FileName);if(MessageBox.Show($"Заменить текущую историю? В копии {next.Entries.Count} игр. Текущая история будет сохранена отдельно.","Восстановление",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
   Directory.CreateDirectory(storage.Folder);Storage.Export(data,System.IO.Path.Combine(storage.Folder,"before-import-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".json"));Commit(next,"восстановление из копии");
  }catch(Exception ex){MessageBox.Show(ex.Message,"Ошибка импорта");}
 }
 void History_DoubleClick(object sender,MouseButtonEventArgs e) { if(History.SelectedItem!=null)Edit_Click(sender,e); }
 void Period_Changed(object sender,SelectionChangedEventArgs e) {if(ready)Refresh();}
 void Chart_Resized(object sender,SizeChangedEventArgs e) {if(ready)DrawChart();}
 void DrawChart() {
  Chart.Children.Clear();double w=Chart.ActualWidth,h=Chart.ActualHeight;if(w<100||h<48)return;
  var rows=Filtered();
  if(data.InitialMmr==null || rows.Count==0) {var empty=new TextBlock{Text=data.InitialMmr==null?"Укажи стартовый MMR, затем добавляй рейтинг после каждой игры.":"За этот период ещё нет матчей.",Foreground=Brushes.LightSlateGray,FontSize=16};Canvas.SetLeft(empty,22);Canvas.SetTop(empty,h/2-10);Chart.Children.Add(empty);return;}
  var values=new List<int>{rows[0].Mmr-rows[0].Delta};values.AddRange(rows.Select(r=>r.Mmr));
  double min=values.Min()-15,max=values.Max()+15,left=64,top=12,cw=w-left-20,ch=h-42;
  int ticks=ch<80?2:4;
  for(int i=0;i<ticks;i++) {double fraction=(double)i/(ticks-1);double y=top+ch*fraction;var line=new Line{X1=left,X2=w-10,Y1=y,Y2=y,Stroke=new SolidColorBrush(Color.FromRgb(44,59,73)),StrokeThickness=1};Chart.Children.Add(line);var label=new TextBlock{Text=(max-(max-min)*fraction).ToString("0"),Foreground=Brushes.LightSlateGray,FontSize=11};Canvas.SetLeft(label,4);Canvas.SetTop(label,y-8);Chart.Children.Add(label);}
  var points=new PointCollection();for(int i=0;i<values.Count;i++)points.Add(new Point(left+cw*i/(values.Count-1),top+ch*(max-values[i])/(max-min)));
  bool gained=rows.Sum(r=>r.Delta)>=0;var accent=gained?Green:Red;
  var area=new PointCollection(points);area.Add(new Point(left+cw,top+ch));area.Add(new Point(left,top+ch));Chart.Children.Add(new Polygon{Points=area,Fill=new LinearGradientBrush(gained?Color.FromArgb(45,109,219,174):Color.FromArgb(45,244,133,147),Color.FromArgb(2,16,24,32),90)});
  Chart.Children.Add(new Polyline{Points=points,Stroke=accent,StrokeThickness=2.5});
  int step=Math.Max(1,(int)Math.Ceiling(points.Count/150.0));
  foreach(int i in Enumerable.Range(0,points.Count).Where(i=>i%step==0||i==points.Count-1)){var dot=new Ellipse{Width=8,Height=8,Fill=i==0?accent:rows[i-1].Delta>=0?Green:Red,Stroke=Background,StrokeThickness=1,ToolTip=i==0?$"Перед периодом: {values[i]} MMR":$"{rows[i-1].DateLabel} · {values[i]} MMR ({rows[i-1].DeltaLabel})"};Canvas.SetLeft(dot,points[i].X-4);Canvas.SetTop(dot,points[i].Y-4);Chart.Children.Add(dot);}
  void Caption(string text,double x,bool right=false){var label=new TextBlock{Text=text,FontSize=11,Foreground=Brushes.LightSlateGray};if(right)Canvas.SetRight(label,10);else Canvas.SetLeft(label,x);Canvas.SetTop(label,h-18);Chart.Children.Add(label);}
  Caption(rows[0].At.ToString("dd.MM.yyyy"),left);Caption($"{rows.Count} {Plural(rows.Count,"матч","матча","матчей")} · по порядку игр",left+cw/2-90);Caption(rows[^1].At.ToString("dd.MM.yyyy"),0,true);
 }
}


