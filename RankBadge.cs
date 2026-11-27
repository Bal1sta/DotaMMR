using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Automation;
namespace DotaMMR;
public sealed class RankBadge : UserControl {
 public static readonly DependencyProperty RankProperty=DependencyProperty.Register(nameof(Rank),typeof(RankInfo),typeof(RankBadge),new PropertyMetadata(null,Changed));
 public RankInfo? Rank {get=>(RankInfo?)GetValue(RankProperty);set=>SetValue(RankProperty,value);}
 static readonly Dictionary<string,BitmapImage> Icons=new();
 readonly Canvas art=new(){Width=100,Height=100};
 public RankBadge(){Content=new Viewbox{Stretch=Stretch.Uniform,Child=art};IsHitTestVisible=false;}
 static void Changed(DependencyObject d,DependencyPropertyChangedEventArgs e)=>((RankBadge)d).Render();
 void Render(){
  art.Children.Clear();if(Rank is not RankInfo rank)return;
  if(!Icons.TryGetValue(rank.IconPath,out var bitmap)){
   bitmap=new BitmapImage(new Uri(rank.IconPath));bitmap.Freeze();Icons[rank.IconPath]=bitmap;
  }
  art.Children.Add(new Image{Source=bitmap,Width=100,Height=100,Stretch=Stretch.Uniform});
  // Vector stars stay sharp at desktop scaling and match the selected sub-rank.
  double start=50-(rank.Stars-1)*7;
  for(int i=0;i<rank.Stars;i++){
   var points=new PointCollection();double x=start+i*14;
   for(int p=0;p<10;p++){double angle=-Math.PI/2+p*Math.PI/5;double radius=p%2==0?6:2.7;points.Add(new Point(x+Math.Cos(angle)*radius,8+Math.Sin(angle)*radius));}
   art.Children.Add(new Polygon{Points=points,Fill=new LinearGradientBrush(Color.FromRgb(255,239,173),Color.FromRgb(184,133,49),90),Stroke=new SolidColorBrush(Color.FromRgb(115,84,35)),StrokeThickness=.65});
  }
  AutomationProperties.SetName(this,rank.ShortLabel);
 }
}
