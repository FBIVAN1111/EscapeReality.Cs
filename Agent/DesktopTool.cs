using System.Drawing;
using static EscapeReality.Agent.DesktopGuard;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;

namespace EscapeReality.Agent;

internal sealed class DesktopTool : IAgentTool
{
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint h);
    [DllImport("user32.dll")] static extern bool GetClientRect(nint h,out Rectangle rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(nint h,ref Point p);
    [DllImport("user32.dll")] static extern bool PrintWindow(nint h,nint dc,uint flags);
    Target? target;
    (long At,Rectangle Area,byte[] Png)? frame;
    internal (string Key,byte[] Bytes)? Artifact {get;private set;}

    public string Review(Step s)=>"Desktop · allow once\n"+
        JsonSerializer.Serialize(new{window=target?.Title,pid=target?.Pid,s.operation,s.value,s.argument})+
        "\nMay bring the selected window forward. Window metadata and screenshot paths may go to Codex. Images stay local.";
    public Task<ToolResult> ExecuteAsync(Step s,CancellationToken ct)=>
        Task.FromResult(new ToolResult(false,"Desktop approval required."));
    internal Task<ToolResult> AfterApproval(Step s,CancellationToken ct)=>Task.Run(()=>Run(s,ct),ct);

    static Rectangle Client(nint h){
        Point p=default;
        Require(GetClientRect(h,out var r)&&ClientToScreen(h,ref p)&&r.Width>0&&r.Height>0&&
            (long)r.Width*r.Height<=16000000,"Invalid window size.");
        return new Rectangle(p,r.Size);
    }
    static byte[] CaptureWindow(nint h,Rectangle area){
        using var bitmap=new Bitmap(area.Width,area.Height,PixelFormat.Format24bppRgb);
        using(var g=Graphics.FromImage(bitmap)){
            var dc=g.GetHdc();
            try{Require(PrintWindow(h,dc,3),"Window capture failed.");}
            finally{g.ReleaseHdc(dc);}
        }
        using var stream=new MemoryStream();
        bitmap.Save(stream,ImageFormat.Png);
        return stream.ToArray();
    }
    ToolResult Run(Step s,CancellationToken ct){
        Artifact=null;
        var previous=frame;
        frame=null;
        ct.ThrowIfCancellationRequested();
        using var ui=new UIA3Automation();
        if(s.operation=="find" && s.value.Length>0){
            target=null;
            var windows=ui.GetDesktop().FindAllChildren(c=>c.ByName(s.value));
            Require(windows.Length==1&&windows[0].Name==s.value,"Need one exact window title.");
            var w=windows[0];
            target=new(w.Properties.NativeWindowHandle.Value,w.Properties.ProcessId.Value,w.Name);
        }
        var t=target??throw new InvalidOperationException("Find a window by title first.");
        var h=t.Handle;
        Require(h!=0&&t.Pid!=Environment.ProcessId,"Invalid target.");
        var root=ui.FromHandle(h);
        void Check(bool foreground=true){
            Require(root.Properties.ProcessId.Value==t.Pid&&root.Name==t.Title&&!root.IsOffscreen&&root.IsEnabled,
                "Window changed or unavailable.");
            ct.ThrowIfCancellationRequested();
            Require(!foreground||GetForegroundWindow()==h,"Target lost focus.");
        }
        AutomationElement Control(string id){
            Require(!string.IsNullOrWhiteSpace(id),"AutomationId required.");
            var matches=root.FindAllDescendants(c=>c.ByAutomationId(id));
            Require(matches.Length==1,"Need one matching control.");
            var a=matches[0];
            Require(!a.IsOffscreen&&a.IsEnabled&&!a.Properties.IsPassword.Value,"Unavailable or password control.");
            return a;
        }
        Check(false);
        if(s.operation=="find"){
            var a=s.argument.Length==0?root:Control(s.argument);
            var rect=a.BoundingRectangle;
            return new(true,JsonSerializer.Serialize(new{window=t.Title,handle=h.ToInt64(),pid=t.Pid,
                automationId=s.argument,rect=new{rect.X,rect.Y,rect.Width,rect.Height},emptyTree=root.FindAllChildren().Length==0}),"UI Automation lookup");
        }
        Require(s.operation is "screenshot" or "click" or "type" or "key" or "hotkey" or "drag" or "scroll","Unsupported desktop operation.");
        if(GetForegroundWindow()!=h)SetForegroundWindow(h);
        for(int i=0;i<20&&GetForegroundWindow()!=h;i++)Task.Delay(25,ct).GetAwaiter().GetResult();
        Check();
        if(s.operation=="screenshot"){
            var area=Client(h);
            var png=CaptureWindow(h,area);
            Check();
            var key=Audit.Write(new{desktop="screenshot",t.Title},png);
            Artifact=(key,png);
            frame=(Environment.TickCount64,area,png);
            return new(true,Path.Combine(Audit.Dir,key+".png"),$"Client {area.Width} × {area.Height}");
        }
        var last=previous??throw new InvalidOperationException("Take a screenshot before each input.");
        void Validate(){
            var area=Client(h);
            Frame(t,Identify(h),last.Area,area,last.Png,CaptureWindow(h,area),last.At);
            Ready(t,ct);
        }
        if(s.operation is "drag" or "scroll"){
            var args=new System.Text.Json.Nodes.JsonObject();
            if(s.operation=="scroll")args["amount"]=int.Parse(s.value);
            else{
                var points=s.value.Split(',');
                Require(points.Length==4,"Expected x,y,x2,y2.");
                int i=0;
                foreach(var key in new[]{"x","y","x2","y2"})args[key]=int.Parse(points[i++]);
            }
            Validate();
            var r=last.Area;
            Local(t,args,s.operation,r.Width,r.Height,r.Width,r.Height,r.Left,r.Top,ct);
            if(s.operation=="scroll")Input.Scroll(args["amount"]!.GetValue<int>());
            else Input.Drag(r.Left+args["x"]!.GetValue<int>(),r.Top+args["y"]!.GetValue<int>(),
                r.Left+args["x2"]!.GetValue<int>(),r.Top+args["y2"]!.GetValue<int>());
        }else if(s.operation=="click"&&s.argument=="pixels"){
            var area=Client(h);
            var parts=s.value.Split(',');
            Require(parts.Length==2,"Expected x,y.");
            var x=int.Parse(parts[0]);var y=int.Parse(parts[1]);
            Require(Inside(x,y,area.Width,area.Height),"Invalid client coordinates.");
            var p=new Point(area.X+x,area.Y+y);
            Validate();
            PointAt(t,p,true);
            Require(Input.SetCursorPos(p.X,p.Y),"Pointer unavailable.");
            PointAt(t,p,true);
            Validate();
            Input.ClickHere(p.X,p.Y);
        }else if(s.operation=="click"){
            var invoke=Control(s.value).Patterns.Invoke.Pattern;
            Validate();
            invoke.Invoke();
        }else{
            var edit=Control(s.argument);
            Editable(edit);
            Keyboard(s.operation,s.value);
            Validate();
            edit.Focus();
            Ready(t,ct);
            Require(edit.Properties.HasKeyboardFocus.Value&&!edit.Properties.IsPassword.Value&&GetForegroundWindow()==h,
                "Edit lost focus.");
            ct.ThrowIfCancellationRequested();
            if(s.operation=="type")Input.TypeUnicode(s.value);
            else Input.Hotkey(s.value.Split('+'));
        }
        return new(true,"Action dispatched","Delivery only. Verify the intended effect separately.");
    }
}
