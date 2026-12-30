using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace BetterBlox;

public partial class MainWindow
{
    Point dragPoint;
    double zoom=1;
    bool flat, exact;
    CancellationTokenSource? _cloudRequest;

    void SetAvatar(BitmapSource? image, Model3D? model)
    {
        AvatarArt.Source=image;
        Figure.Content=model;
        exact=false;
        ResetCamera();
        UpdateModelUi();
    }
    void UpdateModelUi()
    {
        bool show=!flat&&Figure.Content!=null;
        ModelStage.Visibility=show?Visibility.Visible:Visibility.Collapsed;
        AvatarArt.Visibility=show?Visibility.Collapsed:Visibility.Visible;
        ModelTools.Visibility=Figure.Content!=null?Visibility.Visible:Visibility.Collapsed;
        SwitchView.Content=show?"2D":"3D";
        TurnRight.Visibility=TurnLeft.Visibility=CenterView.Visibility=show?Visibility.Visible:Visibility.Collapsed;
        CenterView.Content=exact?L("Сбросить вид","Reset view"):L("3D-эскиз","3D sketch");
        CenterView.ToolTip=L("Вернуть начальный ракурс","Reset camera");
        ExactView.Content=_cloudRequest!=null?L("Загрузка…","Loading…"):exact?L("Сменить модель","Change model"):L("Модель Roblox","Roblox model");
        ExactView.IsEnabled=_cloudRequest==null;
        ToolTipService.SetInitialShowDelay(ModelStage,1400);
        ModelStage.ToolTip=(exact?"":L("Объёмный эскиз по фото. ","Approximation from a thumbnail. "))+
            L("Тяни мышью, чтобы вращать. Колесо меняет масштаб. Двойной щелчок сбрасывает вид.",
              "Drag to rotate. Scroll to zoom. Double-click to reset.");
    }
    void SetZoom()
    {
        if(Lens!=null)Lens.Width=1.42/zoom/Math.Clamp(_settings.AvatarScale/100d,.6,1.1);
    }
    void ResetCamera(){Yaw.Angle=exact?-16:0;Pitch.Angle=exact?6:0;zoom=1;SetZoom();}
    void SwitchModel(object sender,RoutedEventArgs e){flat=!flat; UpdateModelUi();}
    void ResetTurn(object sender,RoutedEventArgs e)=>ResetCamera();
    void StepTurn(object sender,RoutedEventArgs e)=>Yaw.Angle+=sender==TurnLeft?-30:30;
    void StartTurn(object sender,MouseButtonEventArgs e)
    {
        e.Handled=true;
        ToolTipService.SetIsEnabled(ModelStage,false);
        ModelStage.LostMouseCapture-=ReleaseHint;
        ModelStage.LostMouseCapture+=ReleaseHint;
        ModelStage.Focus();
        if(e.ClickCount==2){ResetCamera();ToolTipService.SetIsEnabled(ModelStage,true);return;}
        dragPoint=e.GetPosition(ModelStage);
        ModelStage.CaptureMouse();
    }
    void Turn(object sender,MouseEventArgs e)
    {
        if(!ModelStage.IsMouseCaptured)return;
        if(e.LeftButton!=MouseButtonState.Pressed){ModelStage.ReleaseMouseCapture();return;}
        var p=e.GetPosition(ModelStage);
        Yaw.Angle=(Yaw.Angle+(p.X-dragPoint.X)*.75)%360;
        Pitch.Angle=Math.Clamp(Pitch.Angle+(p.Y-dragPoint.Y)*.45,-68,68);
        dragPoint=p;
    }
    void ReleaseHint(object sender,MouseEventArgs e)=>ToolTipService.SetIsEnabled(ModelStage,true);
    void EndTurn(object sender,MouseButtonEventArgs e)=>ModelStage.ReleaseMouseCapture();
    void Zoom(object sender,MouseWheelEventArgs e)
    {
        zoom=Math.Clamp(zoom*Math.Pow(1.09,e.Delta/120d),.63,2.4);
        SetZoom(); e.Handled=true;
    }
    void TurnKey(object sender,KeyEventArgs e)
    {
        switch(e.Key){
            case Key.Left:Yaw.Angle-=15;break;
            case Key.Right:Yaw.Angle+=15;break;
            case Key.Home:ResetCamera();break;
            default:return;
        }
        e.Handled=true;
    }
    async void CloudModel(object sender,RoutedEventArgs e)
    {
        if(_profile is not { } target || _profileRequest!=null || _cloudRequest!=null)return;
        var panel=new StackPanel{Margin=new Thickness(26)};
        var popup=new Window{Owner=this,Title="Roblox 3D",Width=466,SizeToContent=SizeToContent.Height,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=new SolidColorBrush(Hex("101A30")),
            ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,Content=panel};
        panel.Children.Add(Caption("Roblox 3D   ·   @"+target.Name,20));
        panel.Children.Add(new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,14,0,14),Foreground=Brushes.LightSteelBlue,FontSize=14,
            Text=L("Для загрузки модели по сети нужен ключ Roblox Open Cloud с правом thumbnails → read. Он отправляется только на thumbnails.roblox.com и не сохраняется на диске. Никогда не вводи пароль или cookie. Без ключа доступен 3D-эскиз.",
                   "Online model loading requires a Roblox Open Cloud key with thumbnails → read access. It goes only to thumbnails.roblox.com and is not saved to disk. Never enter a password or cookie. The 3D sketch works without a key.")});
        string[]? files=null;
        var field=new PasswordBox{Padding=new Thickness(10),MaxLength=4096,Background=new SolidColorBrush(Hex("202D49")),Foreground=Brushes.White};
        panel.Children.Add(field);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,18,0,0)};
        var load=ActionButton(L("Загрузить","Load model"),()=>{if(field.Password.Length>0)popup.DialogResult=true;});
        load.IsDefault=true;
        buttons.Children.Add(load);
        buttons.Children.Add(ActionButton(L("Из файла OBJ","Open OBJ"),()=>{
            var picker=new Microsoft.Win32.OpenFileDialog{
                Title=L("Выбери вместе OBJ, MTL и изображения модели","Select OBJ, MTL and texture images together"),
                Filter="Roblox Studio|*.obj;*.mtl;*.png;*.jpg;*.jpeg",Multiselect=true
            };
            if(picker.ShowDialog(popup)==true){files=picker.FileNames;popup.DialogResult=true;}
        }));
        buttons.Children.Add(ActionButton(L("Отмена","Cancel"),()=>popup.DialogResult=false));
        panel.Children.Add(buttons);
        panel.Children.Add(new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,0),Foreground=Brushes.LightSteelBlue,
            Text=L("Из Roblox Studio можно открыть свой OBJ без ключа. Для цвета выдели вместе OBJ, MTL и картинки. Модель видна до обновления профиля.",
                   "Open your own Roblox Studio OBJ without a key. Select OBJ, MTL and images together for color. The model stays until profile refresh.")});
        if(popup.ShowDialog()!=true || _profile!=target || _profileRequest!=null){field.Clear();return;}
        string key=field.Password.Trim();field.Clear();
        using var request=new CancellationTokenSource(TimeSpan.FromSeconds(55));
        _cloudRequest=request;UpdateModelUi();
        try{
            var mesh=files!=null ? await Task.Run(()=>Services.CloudAvatar.Import(files))
                : await Task.Run(()=>Services.CloudAvatar.Fetch(target.Id,key,request.Token));
            request.Token.ThrowIfCancellationRequested();
            if(_profile==target){
                Figure.Content=mesh;
                flat=false;exact=true;ResetCamera();
            }
        }
        catch(OperationCanceledException) when (_profileRequest!=null||!IsLoaded||_profile!=target){}
        catch(Exception ex){
            MessageBox.Show(this,files!=null?L("Выбери один OBJ, его MTL и изображения. Ограничение 48 МБ.","Select one OBJ, its MTL and images. Limit 48 MB."):
                ex is UnauthorizedAccessException?
                L("Roblox отклонил ключ. Проверь право thumbnails → read.","Roblox declined the key. Check thumbnails → read access."):
                L("Модель недоступна. Попробуй позже. Эскиз остаётся доступен.","Model unavailable. Try again later. You can still use the sketch."),"Betterblox");
        }
        finally{key="";_cloudRequest=null; UpdateModelUi();}
    }
}
