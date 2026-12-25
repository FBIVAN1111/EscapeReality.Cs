using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;

namespace EscapeReality.Agent;

internal static class DesktopGuard
{
    [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint h,out uint pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(nint h,StringBuilder text,int size);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern nint WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern nint GetAncestor(nint h,uint flag);

    internal sealed record Target(nint Handle,int Pid,string Title);
    internal static Target Identify(nint h){
        var title=new StringBuilder(4096);
        GetWindowThreadProcessId(h,out var pid);
        Require(h!=0 && pid!=0 && pid!=Environment.ProcessId && GetWindowText(h,title,title.Capacity)<title.Capacity-1,"Invalid target.");
        return new(h,(int)pid,title.ToString());
    }
    internal static void Require(bool ok,string message){
        if(!ok)throw new InvalidOperationException(message);
    }
    internal static bool Fresh(nint expected,nint current,byte[] before,byte[] after,long age)
        => expected!=0 && expected==current && age is >=0 and <=180000 &&
           before.Length>0 && before.AsSpan().SequenceEqual(after);

    internal static void Frame(Target target,Target current,Rectangle area,Rectangle latest,byte[] before,byte[] after,long at){
        Require(target==current && area==latest && Fresh(target.Handle,current.Handle,before,after,Environment.TickCount64-at),
            "Window or frame changed, or frame expired. Observe again.");
    }
    internal static void Ready(Target target,CancellationToken ct){
        ct.ThrowIfCancellationRequested();
        Require(!Input.CursorInCorner(),"Cursor corner stop.");
        Require(Identify(GetForegroundWindow())==target,"Target changed or lost focus.");
        Require(!new[]{1,2,16,17,18,91,92}.Any(k=>GetAsyncKeyState(k)<0),"Release mouse and modifier keys.");
        ct.ThrowIfCancellationRequested();
    }
    internal static bool Inside(int x,int y,int width,int height)=>x>=0&&y>=0&&x<width&&y<height;
    internal static bool Bounds(JsonObject a,string op,int w,int h){
        bool Pair(string x,string y)=>a[x] is JsonValue j&&j.TryGetValue<int>(out var px)&&
            a[y] is JsonValue k&&k.TryGetValue<int>(out var py)&&Inside(px,py,w,h);
        return op is not ("move" or "click" or "double_click" or "right_click" or "drag") ||
            (Pair("x","y")&&(op!="drag"||Pair("x2","y2")));
    }
    internal static void Tree(bool coordinateClick,bool empty){
        Require(!coordinateClick||empty,"Use a structured control.");
    }
    internal static void PointAt(Target target,Point point,bool coordinateClick){
        var hit=WindowFromPoint(point);
        Require(hit!=0&&GetAncestor(hit,2)==target.Handle,"Point outside target or obscured.");
        if(coordinateClick){
            using var ui=new UIA3Automation();
            Tree(coordinateClick,hit==target.Handle && ui.FromHandle(target.Handle).FindAllChildren().Length==0);
        }
    }
    internal static void Keyboard(string op,string value){
        Require(op=="type"? value.Length is >0 and <=256&&!value.Any(char.IsControl):
            op is ("key" or "hotkey") && value is ("ctrl+a" or "ctrl+c" or "left" or "right" or "home" or "end"),
            "Blocked text or shortcut.");
    }
    internal static void Editable(AutomationElement edit){
        Require(edit.ControlType==FlaUI.Core.Definitions.ControlType.Edit&&edit.IsEnabled&&!edit.IsOffscreen&&
            !edit.Properties.IsPassword.Value&&!edit.Patterns.Value.Pattern.IsReadOnly.Value,"Requires a writable non-password text control.");
    }
    internal static void Local(Target target,JsonObject a,string op,int sw,int sh,int tw,int th,int left,int top,CancellationToken ct){
        Require(Bounds(a,op,tw,th),"Out of bounds.");
        if(op is "key" or "hotkey" or "type"){
            var value=op=="type"?a["text"]?.GetValue<string>():op=="key"?a["key"]?.GetValue<string>():
                a["keys"] is JsonArray keys&&keys.Count is 1 or 2&&keys.All(k=>k!=null&&!k.GetValue<string>().Contains('+'))
                ?string.Join("+",keys.Select(k=>k!.GetValue<string>())):null;
            Keyboard(op,value??"");
            using var ui=new UIA3Automation();
            var field=ui.FocusedElement();
            Editable(field);
            Require(field.Properties.HasKeyboardFocus.Value && field.Properties.ProcessId.Value==target.Pid,"Edit lost focus.");
        }
        if(op=="scroll"){
            Require(a["amount"]!.GetValue<int>() is >=-10 and <=10,"Invalid scroll.");
            Require(Input.GetCursorPos(out var p),"Pointer unavailable.");
            PointAt(target,new Point(p.X,p.Y),false);
        }
        if(op is "move" or "click" or "double_click" or "right_click" or "drag"){
            Point Map(string suffix)=>new(left+Scale(a["x"+suffix]!.GetValue<int>(),sw,tw),top+Scale(a["y"+suffix]!.GetValue<int>(),sh,th));
            PointAt(target,Map(""),op!="move");
            if(op=="drag")PointAt(target,Map("2"),true);
        }
        Ready(target,ct);
    }
    internal static int Scale(int v,int size,int pixels)=>Math.Clamp((int)Math.Round(v*(size/(double)pixels)),0,size-1);
}
