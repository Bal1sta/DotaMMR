using System.IO;
using System.Text.Json;
namespace DotaMMR;
public sealed class Entry {
 public Guid Id { get; set; } = Guid.NewGuid();
 public DateTime At { get; set; } = DateTime.Now;
 public int Mmr { get; set; }
 public string Note { get; set; } = "";
}
public sealed class TrackerData {
 public int Version { get; set; } = 1;
 public int? InitialMmr { get; set; }
 public List<Entry> Entries { get; set; } = new();
 public UndoSnapshot? Undo { get; set; }
 public void Validate() {
  if (Version != 1 || InitialMmr is < 0 or > 100000 || Entries == null || Entries.Count > 100000 || (Entries.Count > 0 && InitialMmr == null)) throw new InvalidDataException("Неподдерживаемый формат данных.");
  if (Entries.Any(e => e == null || e.Id == Guid.Empty || e.Mmr < 0 || e.Mmr > 100000 || e.At.Year < 2000 || e.At > DateTime.Now.AddMinutes(1) || e.Note == null || e.Note.Length > 500) || Entries.Select(e=>e.Id).Distinct().Count() != Entries.Count) throw new InvalidDataException("В файле есть некорректные записи.");
  if(Undo!=null){if(string.IsNullOrWhiteSpace(Undo.Description)||Undo.Description.Length>100)throw new InvalidDataException("Некорректная отмена действия.");Undo.Restore().Validate();}
 }
 public TrackerData Copy() => JsonSerializer.Deserialize<TrackerData>(JsonSerializer.Serialize(this))!;
}
public sealed class UndoSnapshot {
 public int? InitialMmr {get;set;}
 public List<Entry> Entries {get;set;}=new();
 public string Description {get;set;}="изменение";
 public static UndoSnapshot From(TrackerData data,string description){var copy=data.Copy();return new(){InitialMmr=copy.InitialMmr,Entries=copy.Entries,Description=description};}
 public TrackerData Restore()=>new TrackerData{InitialMmr=InitialMmr,Entries=Entries}.Copy();
}
public sealed record DayResult(DateTime Day,List<MatchRow> Matches) {
 public int Delta=>Matches.Sum(x=>x.Delta);
 public int Wins=>Matches.Count(x=>x.Delta>0);
 public int Losses=>Matches.Count(x=>x.Delta<0);
}
public sealed record RecentResult(int Count,int Delta,int Wins,int Losses) {
 public double? WinRate=>Count==0?null:100.0*Wins/Count;
}
public static class Analytics {
 public static List<DayResult> Days(TrackerData data)=>Stats.Rows(data).GroupBy(x=>x.At.Date).Select(g=>new DayResult(g.Key,g.ToList())).OrderBy(x=>x.Day).ToList();
 public static DayResult? BestDay(TrackerData data)=>Days(data).OrderByDescending(x=>x.Delta).ThenByDescending(x=>x.Day).FirstOrDefault();
 public static double? Average(TrackerData data){var rows=Stats.Rows(data);return rows.Count==0?null:rows.Average(x=>x.Delta);}
 // Largest fall from any earlier peak to a later rating, including initial MMR.
 public static int Drawdown(TrackerData data){int peak=data.InitialMmr??0,largest=0;foreach(var row in Stats.Rows(data)){peak=Math.Max(peak,row.Mmr);largest=Math.Max(largest,peak-row.Mmr);}return largest;}
 public static RecentResult Recent(TrackerData data,int limit){if(limit<=0)throw new ArgumentOutOfRangeException(nameof(limit));var rows=Stats.Rows(data).TakeLast(limit).ToList();return new(rows.Count,rows.Sum(x=>x.Delta),rows.Count(x=>x.Delta>0),rows.Count(x=>x.Delta<0));}
}
public sealed record MatchRow(Guid Id, DateTime At, int Mmr, int Delta, string Note) {
 public RankInfo Rank => Ranks.ForMmr(Mmr);
 public string RankLabel => Ranks.ForMmr(Mmr).ShortLabel;
 public string DateLabel => At.ToString("dd.MM.yyyy HH:mm");
 public string DeltaLabel => Delta > 0 ? "+" + Delta : Delta.ToString();
 public string Result => Delta > 0 ? "Победа" : Delta < 0 ? "Поражение" : "Без изменения";
 public string ChangeColor => Delta>0?"#6DDBAE":Delta<0?"#F48593":"#A6B8C8";
}
public sealed record RankInfo(string Name, string EnglishName, int Stars, int Minimum, int? NextMinimum) {
 public string IconPath => $"pack://application:,,,/DotaMMR;component/Assets/Ranks/rank_icon_{Array.IndexOf(new[]{"Herald","Guardian","Crusader","Archon","Legend","Ancient","Divine"},EnglishName)+1}.png";
 public string ShortLabel => $"{Name} {Stars}";
 public string Label => Name + " " + new string('★',Stars) + new string('☆',5-Stars);
}
public static class Ranks {
 // Exact thresholds from the user's Season 4 table; the last supplied rank is Divine 5.
 public static IReadOnlyList<RankInfo> Levels { get; } = Build();
 static IReadOnlyList<RankInfo> Build() {
  string[] names=["Рекрут","Страж","Рыцарь","Герой","Легенда","Властелин","Божество"];
  string[] english=["Herald","Guardian","Crusader","Archon","Legend","Ancient","Divine"];
  int[][] thresholds=[ [0,154,308,462,616], [770,924,1078,1232,1386], [1540,1694,1848,2002,2156], [2310,2464,2618,2772,2926], [3080,3234,3388,3542,3696], [3850,4004,4158,4312,4466], [4620,4820,5020,5220,5420] ];
  var levels=new List<RankInfo>();
  for(int tier=0;tier<names.Length;tier++)for(int star=0;star<5;star++) {
   int? next=star<4?thresholds[tier][star+1]:tier<6?thresholds[tier+1][0]:null;
   levels.Add(new(names[tier],english[tier],star+1,thresholds[tier][star],next));
  }
  return levels.AsReadOnly();
 }
 public static RankInfo ForMmr(int mmr) {
  if(mmr<0)throw new ArgumentOutOfRangeException(nameof(mmr));
  return Levels.Last(r=>mmr>=r.Minimum);
 }
}
public static class Stats {
 public static List<MatchRow> Rows(TrackerData data) {
  int previous = data.InitialMmr ?? 0;
  var result = new List<MatchRow>();
  foreach (var e in data.Entries.OrderBy(e=>e.At)) { result.Add(new(e.Id,e.At,e.Mmr,e.Mmr-previous,e.Note)); previous=e.Mmr; }
  return result;
 }
 public static (int current, int best) Streaks(IEnumerable<MatchRow> rows) {
  int current=0,best=0;
  foreach (var r in rows) { int sign=Math.Sign(r.Delta); current=sign==0?0:Math.Sign(current)==sign?current+sign:sign; best=Math.Max(best,current); }
  return (current,best);
 }
}
public sealed class Storage {
 public string Folder { get; }
 public Storage(string? folder=null) { Folder=folder??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DotaMMR"); }
 public string FilePath => Path.Combine(Folder,"data.json");
 private static readonly JsonSerializerOptions Options = new() { WriteIndented=true };
 public static TrackerData Read(string path) { var d=JsonSerializer.Deserialize<TrackerData>(File.ReadAllText(path)) ?? throw new InvalidDataException("Пустой файл."); d.Validate(); return d; }
 public TrackerData Load() => File.Exists(FilePath)?Read(FilePath):new();
 public void Save(TrackerData data) {
  data.Validate(); Directory.CreateDirectory(Folder);
  string temp=FilePath+".tmp";
  using (var stream=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)) { JsonSerializer.Serialize(stream,data,Options); stream.Flush(true); }
  if(File.Exists(FilePath)) File.Replace(temp,FilePath,FilePath+".bak"); else File.Move(temp,FilePath);
 }
 public static void Export(TrackerData data,string path) => File.WriteAllText(path,JsonSerializer.Serialize(data,Options));
}

