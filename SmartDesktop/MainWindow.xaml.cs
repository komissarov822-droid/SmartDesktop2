using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace SmartDesktop;
public partial class MainWindow : Window
{
 readonly string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SmartDesktop");
 string DataFile => Path.Combine(dir, "data.json");
 readonly ObservableCollection<Note> notes = new();
 readonly ObservableCollection<ShortcutItem> shortcuts = new();
 readonly ObservableCollection<string> clips = new();
 readonly ObservableCollection<string> tasks = new();
 readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromSeconds(1) };
 readonly DispatcherTimer clipTimer = new() { Interval = TimeSpan.FromSeconds(2) };
 readonly DispatcherTimer systemTimer = new() { Interval = TimeSpan.FromSeconds(2) };
 TimeSpan lastCpuTime; DateTime lastCpuSample = DateTime.Now;
 string lastClip = "";
 public MainWindow()
 {
  InitializeComponent(); Directory.CreateDirectory(dir);
  NotesList.ItemsSource=notes; AppsList.ItemsSource=shortcuts; ClipboardList.ItemsSource=clips; TasksList.ItemsSource=tasks;
  LoadData(); RefreshQuick();
  try { var proc=Process.GetCurrentProcess(); lastCpuTime=proc.TotalProcessorTime; lastCpuSample=DateTime.Now; } catch {}
  systemTimer.Tick += (_,_) => UpdateSystemStatus(); systemTimer.Start(); UpdateSystemStatus();
  OpacitySlider.Value=Opacity*100; UpdateAutoStartButton();
  clock.Tick += (_,_) => UpdateClock(); clock.Start(); UpdateClock();
  clipTimer.Tick += (_,_) => CheckClipboard(); clipTimer.Start();
 }
 void UpdateClock(){ ClockText.Text=DateTime.Now.ToString("HH:mm:ss"); DateText.Text=DateTime.Now.ToString("dddd, d MMMM yyyy",new System.Globalization.CultureInfo("ru-RU")); }
 void LoadData(){ try { if(!File.Exists(DataFile)) return; var d=JsonSerializer.Deserialize<AppData>(File.ReadAllText(DataFile)); if(d==null)return; foreach(var n in d.Notes??new())notes.Add(n); foreach(var s in d.Shortcuts??new())shortcuts.Add(s); foreach(var c in (d.Clipboard??new()).Take(8))clips.Add(c); foreach(var t in (d.Tasks??new()).Take(12))tasks.Add(t); } catch{} }
 void SaveData(){ try { File.WriteAllText(DataFile,JsonSerializer.Serialize(new AppData{Notes=notes.ToList(),Shortcuts=shortcuts.ToList(),Clipboard=clips.ToList(),Tasks=tasks.ToList()},new JsonSerializerOptions{WriteIndented=true})); } catch(Exception ex){MessageBox.Show("Ошибка сохранения: "+ex.Message);} }
 void Header_MouseLeftButtonDown(object s,MouseButtonEventArgs e){if(e.ButtonState==MouseButtonState.Pressed)DragMove();}
 void Pin_Click(object s,RoutedEventArgs e){Topmost=!Topmost;PinButton.Content=Topmost?"📌 Закреплено":"📌 Поверх";}
 void Minimize_Click(object s,RoutedEventArgs e)=>WindowState=WindowState.Minimized;
 void Close_Click(object s,RoutedEventArgs e)=>Close();
 void NewNote_Click(object s,RoutedEventArgs e){NotesList.SelectedItem=null;NoteTitle.Text="";NoteBody.Text="";NoteTitle.Focus();}
 void NotesList_SelectionChanged(object s,SelectionChangedEventArgs e){if(NotesList.SelectedItem is Note n){NoteTitle.Text=n.Title;NoteBody.Text=n.Body;}}
 void SaveNote_Click(object s,RoutedEventArgs e){var title=string.IsNullOrWhiteSpace(NoteTitle.Text)?"Без названия":NoteTitle.Text.Trim(); if(NotesList.SelectedItem is Note n){n.Title=title;n.Body=NoteBody.Text;n.Updated=DateTime.Now;}else{n=new Note{Title=title,Body=NoteBody.Text,Updated=DateTime.Now};notes.Insert(0,n);NotesList.SelectedItem=n;} NotesList.Items.Refresh();SaveData();}
 void AddShortcut_Click(object s,RoutedEventArgs e){var d=new OpenFileDialog{Title="Выбери программу или файл",Filter="Программы и файлы|*.exe;*.lnk;*.bat;*.cmd;*.url;*.*"};if(d.ShowDialog()!=true)return;shortcuts.Add(new ShortcutItem{Name=Path.GetFileNameWithoutExtension(d.FileName),Path=d.FileName});SaveData();RefreshQuick();}
 void LaunchShortcut_Click(object s,RoutedEventArgs e){if((s as Button)?.Tag is string p)Launch(p);}
 void RefreshQuick(){ShortcutPanel.Children.Clear();foreach(var a in shortcuts.Take(3)){var b=new Button{Content=a.Name,Tag=a.Path,Padding=new Thickness(8,5,8,5)};b.Click+=(s,_)=>{if(s is Button x&&x.Tag is string p)Launch(p);};ShortcutPanel.Children.Add(b);}}
 static void Launch(string p){try{Process.Start(new ProcessStartInfo(p){UseShellExecute=true});}catch(Exception ex){MessageBox.Show("Не удалось открыть: "+ex.Message);}}
 void CheckClipboard(){try{if(!Clipboard.ContainsText())return;var t=Clipboard.GetText().Trim();if(string.IsNullOrWhiteSpace(t)||t==lastClip)return;lastClip=t;if(clips.Contains(t))clips.Remove(t);clips.Insert(0,t.Length>220?t[..220]+"…":t);while(clips.Count>8)clips.RemoveAt(clips.Count-1);SaveData();}catch{}}
 void ClipboardList_SelectionChanged(object s,SelectionChangedEventArgs e){if(ClipboardList.SelectedItem is string t){try{Clipboard.SetText(t);}catch{}ClipboardList.SelectedItem=null;}}
 void Downloads_Click(object s,RoutedEventArgs e)=>Launch(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"));
 void ThisPc_Click(object s,RoutedEventArgs e)=>Launch("explorer.exe");
 void Settings_Click(object s,RoutedEventArgs e)
 {
  try { Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = "ms-settings:", UseShellExecute = true }); }
  catch { try { Process.Start(new ProcessStartInfo("ms-settings:") { UseShellExecute = true }); } catch(Exception ex) { MessageBox.Show("Не удалось открыть настройки Windows: " + ex.Message); } }
 }
 void ControlPanel_Click(object s,RoutedEventArgs e)=>Launch("control.exe");
 void AddTask_Click(object s,RoutedEventArgs e)
 {
  var value=TaskInput.Text.Trim(); if(string.IsNullOrWhiteSpace(value)) return;
  tasks.Insert(0,"□ "+value); while(tasks.Count>12) tasks.RemoveAt(tasks.Count-1);
  TaskInput.Clear(); SaveData();
 }
 void TasksList_MouseDoubleClick(object s,MouseButtonEventArgs e)
 {
  if(TasksList.SelectedItem is not string value) return;
  var index=TasksList.SelectedIndex; if(index<0) return;
  if(value.StartsWith("□ ")) tasks[index]="✓ "+value[2..];
  else if(value.StartsWith("✓ ")) tasks[index]="□ "+value[2..];
  else tasks.RemoveAt(index);
  SaveData();
 }
 void UpdateSystemStatus()
 {
  try { var now=DateTime.Now; var proc=Process.GetCurrentProcess(); var cpuNow=proc.TotalProcessorTime; var elapsed=(now-lastCpuSample).TotalMilliseconds; var cpu=elapsed>0?Math.Clamp((cpuNow-lastCpuTime).TotalMilliseconds/elapsed/Environment.ProcessorCount*100,0,100):0; lastCpuTime=cpuNow; lastCpuSample=now; CpuText.Text=$"Процессор приложения: {cpu:0}%"; CpuBar.Value=cpu;
   var mem=new MemoryStatusEx(); mem.Length=(uint)Marshal.SizeOf<MemoryStatusEx>(); if(GlobalMemoryStatusEx(ref mem)){var used=mem.TotalPhys-mem.AvailPhys; var percent=mem.TotalPhys>0?(double)used/mem.TotalPhys*100:0; RamText.Text=$"ОЗУ: {used/1073741824d:0.0} / {mem.TotalPhys/1073741824d:0.0} ГБ ({percent:0}%)"; RamBar.Value=percent;}
   var drive=new DriveInfo(Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows))!); DiskText.Text=$"Диск Windows: {(drive.TotalSize-drive.AvailableFreeSpace)/1073741824d:0.0} / {drive.TotalSize/1073741824d:0.0} ГБ занято";
  } catch { CpuText.Text="Системная информация временно недоступна"; }
 }
 [StructLayout(LayoutKind.Sequential)] struct MemoryStatusEx { public uint Length,MemoryLoad; public ulong TotalPhys,AvailPhys,TotalPageFile,AvailPageFile,TotalVirtual,AvailVirtual,AvailExtendedVirtual; }
 [DllImport("kernel32.dll", SetLastError=true)] static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx lpBuffer);
 void AutoStart_Click(object s,RoutedEventArgs e){try{using var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)!; const string app="SmartDesktop"; if(key.GetValue(app)==null)key.SetValue(app,$"\"{Environment.ProcessPath}\"");else key.DeleteValue(app,false);UpdateAutoStartButton();}catch(Exception ex){MessageBox.Show("Не удалось изменить автозапуск: "+ex.Message);}}
 void UpdateAutoStartButton(){try{using var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");AutoStartButton.Content=key?.GetValue("SmartDesktop")!=null?"Автозапуск: вкл.":"Автозапуск: выкл.";}catch{}}
 void OpacitySlider_ValueChanged(object s,RoutedPropertyChangedEventArgs<double> e){if(IsInitialized)Opacity=e.NewValue/100;}
 protected override void OnClosed(EventArgs e){clock.Stop();clipTimer.Stop();systemTimer.Stop();SaveData();base.OnClosed(e);}
}
public class Note{public string Title{get;set;}="";public string Body{get;set;}="";public DateTime Updated{get;set;}}
public class ShortcutItem{public string Name{get;set;}="";public string Path{get;set;}="";}
public class AppData{public List<Note>? Notes{get;set;}public List<ShortcutItem>? Shortcuts{get;set;}public List<string>? Clipboard{get;set;}public List<string>? Tasks{get;set;}}
