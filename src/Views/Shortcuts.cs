using static Asmr.UI;
using static Asmr.Util;

namespace Asmr;

public partial class Main
{
    void Keys(object? sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LeftCtrl or Key.RightCtrl or Key.ImeProcessed or Key.LWin or Key.RWin)
            return;
        if (key == Key.Escape)
        {
            e.Handled = true;
            if (recording != "")
            {
                recording = "";
                Draw();
            }
            else if (sender == mini)
                HideMini();
            else if (restoreFull && overlay.Children.Count == 0)
                Full();
            else if (search.IsKeyboardFocusWithin)
            {
                search.Clear();
                Keyboard.ClearFocus();
            }
            else
                Back();
            return;
        }
        if (Keyboard.FocusedElement is TextBox || Keyboard.Modifiers.HasFlag(ModifierKeys.Windows))
            return;
        var mod = Keyboard.Modifiers;
        var combo = (mod.HasFlag(ModifierKeys.Control) ? "Ctrl+" : "") + (mod.HasFlag(ModifierKeys.Alt) ? "Alt+" : "") + (mod.HasFlag(ModifierKeys.Shift) ? "Shift+" : "") + key;
        if (recording != "")
        {
            e.Handled = true;
            if (combo == "Alt+F4" || recording == "鼠标穿透" && mod == 0 || data.Keys.Any(p => p.Key != recording && p.Value == combo))
            {
                Notify("请换一个未占用的组合键");
                return;
            }
            data.Keys[recording] = combo;
            recording = "";
            Register();
            Save();
            Draw();
            return;
        }
        var action = data.Keys.FirstOrDefault(p => p.Value == combo).Key;
        if (action == null)
            return;
        e.Handled = true;
        if (e.IsRepeat && action is not ("快退" or "快进" or "音量增加" or "音量降低"))
            return;
        switch (action)
        {
            case "播放或暂停":
                Toggle();
                break;
            case "快退":
                Seek(position - data.Seek);
                break;
            case "快进":
                Seek(position + data.Seek);
                break;
            case "上一章":
                Next(-1);
                break;
            case "下一章":
                Next(1);
                break;
            case "全屏":
                HideMini();
                Activate();
                Full();
                break;
            case "静音":
                Change(() => { data.Muted = !data.Muted; ApplyVolume(); });
                break;
            case "音量增加":
            case "音量降低":
                Change(() => { data.Muted = false; data.Volume = Math.Clamp(data.Volume + (action == "音量增加" ? 5 : -5), 0, 100); ApplyVolume(); });
                Notify($"音量  {data.Volume:0}%");
                break;
            case "显示字幕":
                Change(() => data.Captions = !data.Captions);
                break;
            case "字幕列表":
                Lyrics();
                break;
            case "播放列表":
                Queue();
                break;
            case "收藏":
                if ((stage ? active : detail ?? active) is Work w)
                    ToggleFavorite(w);
                break;
            case "迷你播放器":
                ToggleMini();
                break;
            case "搜索":
                if (stage)
                    LeaveStage();
                overlay.Children.Clear();
                sideName = "";
                SearchFocus();
                break;
        }
    }
}
