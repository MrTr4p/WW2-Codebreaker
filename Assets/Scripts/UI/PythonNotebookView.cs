using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private void DrawPythonNotebook(BookPrintCanvas canvas, DeskSession desk)
        {
            DesktopText(canvas,new Rect(65,108,1470,40),"scripts/"+desk.ScriptFile+"  /  Change your variables using the evidence on paper.",25);
            DesktopFill(canvas,new Rect(65,160,1465,432),FieldUI.Hex("F2E6CA"));
            for(int row=0;row<16;row++)
                DesktopFill(canvas,new Rect(65,194+row*26,1465,1),FieldUI.Hex("D3CCB7"));
            string text=desk.Script;
            if(AtComputer && CurrentDesk==desk && (int)(Time.unscaledTime*2)%2==0)
                text=text.Insert(Mathf.Clamp(desk.EditorCaret,0,text.Length),"|");
            string[] lines=text.Replace("\r","").Split('\n');
            int caretLine=desk.Script.Substring(0,Mathf.Clamp(desk.EditorCaret,0,desk.Script.Length)).Count(c=>c=='\n');
            desk.EditorTop=Mathf.Clamp(desk.EditorTop,Math.Max(0,caretLine-14),caretLine);
            if(desk.EditorSelectAll)DesktopFill(canvas,new Rect(104,168,1415,408),new Color(.2f,.4f,.6f,.12f));
            for(int row=0;row<16 && row+desk.EditorTop<lines.Length;row++)
            {
                DesktopText(canvas,new Rect(69,169+row*26,48,38),(desk.EditorTop+row+1).ToString(),19,DesktopDark,true);
                DesktopText(canvas,new Rect(120,169+row*26,1400,38),lines[desk.EditorTop+row],21,FieldUI.Hex("334F66"),true);
            }
            desk.Controls.Add(new DesktopControl{Rect=new Rect(65,160,1465,432),Action="Editor",Enabled=!desk.Running});
            DesktopButton(canvas,desk,new Rect(65,606,140,49),"CBC attack","AesTemplate",!desk.Running);
            DesktopButton(canvas,desk,new Rect(215,606,120,49),"Caesar","CaesarTemplate",!desk.Running);
            DesktopButton(canvas,desk,new Rect(345,606,145,49),"Vigenère","VigenereTemplate",!desk.Running);
            DesktopButton(canvas,desk,new Rect(500,606,115,49),"Counts","FrequencyTemplate",!desk.Running);
            DesktopButton(canvas,desk,new Rect(625,606,150,49),"All methods","MethodsTemplate",!desk.Running);
            DesktopButton(canvas,desk,new Rect(785,606,265,49),"Save","SaveScript",!desk.Running);
            DesktopButton(canvas,desk,new Rect(1060,606,470,49),"Run Python · 30 sec · 5 power","RunPython",!desk.Running);
            DesktopText(canvas,new Rect(65,667,1465,35),"CBC: complete forge() and choose BLOCKS. F2: paper.",21);
            string output=string.Join("\n",desk.Output.TrimEnd().Split('\n').Reverse().Take(2).Reverse());
            DesktopText(canvas,new Rect(65,708,975,87),desk.Running?(desk.ScriptRun!=null?"COMPUTING  /  "+Mathf.CeilToInt(desk.ScriptRun.Remaining)+" sec remaining  /  5 power\nYou can step away and keep working on paper.":"Executing Python…"):desk.DesktopNotice+"\n"+output,20,desk.Verification==null?Color.black:VerdictColor(desk.Verification),true,true);
            if(desk.Running)
            {
                DesktopBevel(canvas,new Rect(65,791,975,13),true);
                DesktopFill(canvas,new Rect(68,794,969*(desk.ScriptRun?.Progress??1),7),DesktopBlue);
                DesktopButton(canvas,desk,new Rect(1060,716,470,55),"Cancel run","CancelPython");
            }
            else DesktopButton(canvas,desk,new Rect(1060,716,470,55),"Attach reading to dispatch","CheckSavedReading");
        }

        private bool UseNotebookControl(DeskSession desk,int index,string action)
        {
            switch(action)
            {
                case "CancelPython": CancelDeskRun(desk,index); return true;
                case "CheckSavedReading": CheckSavedReading(desk); return true;
                case "Editor": desk.EditorCaret=desk.Script.Length; return true;
                case "AesTemplate": LoadScriptTemplate(desk,"aes.py",CipherPython.AesTemplate); return true;
                case "CaesarTemplate": LoadScriptTemplate(desk,"crack.py",TerminalRuntime.StarterScript); return true;
                case "VigenereTemplate": LoadScriptTemplate(desk,"vigenere.py",TerminalRuntime.VigenereScript); return true;
                case "FrequencyTemplate": LoadScriptTemplate(desk,"frequency.py",TerminalRuntime.FrequencyScript); return true;
                case "MethodsTemplate": LoadScriptTemplate(desk,"methods.py",CipherPython.Template); return true;
                case "SaveScript":
                case "RunPython":
                    try
                    {
                        desk.Runtime.SaveScript(desk.Script,desk.ScriptFile);
                        desk.ScriptDrafts[desk.ScriptFile]=desk.Script;
                        desk.DesktopNotice="Saved scripts/"+desk.ScriptFile+". Output is also available in Bash.";
                        if(action=="RunPython")
                        { desk.Input="python3 scripts/"+desk.ScriptFile; _ = RunDeskCommand(desk,index==0); }
                    }
                    catch(Exception ex) when(ex is IOException || ex is UnauthorizedAccessException){desk.DesktopNotice=ex.Message;}
                    return true;
                default:return false;
            }
        }

        private void LoadScriptTemplate(DeskSession desk,string filename,string template)
        {
            if(desk.Running)return;
            desk.ScriptDrafts[desk.ScriptFile]=desk.Script;
            desk.ScriptFile=filename;
            string path=Path.Combine(desk.Runtime.Workspace,"scripts",filename);
            desk.Script=desk.ScriptDrafts.TryGetValue(filename,out var draft)?draft:File.Exists(path)?File.ReadAllText(path):template;
            desk.EditorCaret=0;desk.EditorTop=0;desk.EditorSelectAll=false;
            desk.DesktopNotice="Edit your hypothesis. Every run costs 30 seconds, including failed experiments.";
        }

        private void CancelDeskRun(DeskSession desk,int index)
        {
            if(!desk.Running)return;
            desk.Generation++;desk.Runtime.Dispose();
            desk.Runtime=new TerminalRuntime(Terminal.Workspace,false);
            if(index==1)Terminal=desk.Runtime;
            _=desk.Runtime.ProbeAsync();
            Mission.Power.Stop(index,PowerActivity.Shell);
            desk.Running=false;desk.ScriptRun=null;
            desk.DesktopNotice="Run cancelled. Elapsed mission time is spent. Edit your variables to try again.";
            AddDeskOutput(desk,desk.DesktopNotice);
        }

        private void HandleNotebookEditorKeys(DeskSession desk,Event e)
        {
            bool scriptEditor=desk.Desktop.App==DesktopApp.Scripts;
            if(desk.Running || (!scriptEditor && (!desk.EditingKey || desk.Desktop.Locked)))return;
            string value=scriptEditor?desk.Script:desk.TrialKey;
            int caret=Mathf.Clamp(desk.EditorCaret,0,value.Length);
            if((e.control||e.command) && e.keyCode==KeyCode.A)desk.EditorSelectAll=true;
            else if((e.control||e.command) && e.keyCode==KeyCode.V)
                InsertNotebookText(desk,GUIUtility.systemCopyBuffer??"");
            else if(e.keyCode==KeyCode.Return || e.keyCode==KeyCode.KeypadEnter)
            {
                if(scriptEditor && (e.control||e.command))UseNotebookControl(desk,ReceiverSeat?0:1,"RunPython");
                else if(scriptEditor)InsertNotebookText(desk,"\n");
                else desk.EditingKey=false;
            }
            else if(e.keyCode==KeyCode.Tab && scriptEditor)InsertNotebookText(desk,"    ");
            else if(e.keyCode==KeyCode.Backspace)InsertNotebookText(desk,"\b");
            else if(e.keyCode==KeyCode.Delete)
            {
                if(desk.EditorSelectAll){value="";caret=0;desk.EditorSelectAll=false;}
                else if(caret<value.Length)value=value.Remove(caret,1);
                if(scriptEditor)desk.Script=value;else desk.TrialKey=value;
                desk.EditorCaret=caret;
            }
            else
            {
                int start=caret==0?0:value.LastIndexOf('\n',caret-1)+1;
                int end=value.IndexOf('\n',caret);if(end<0)end=value.Length;
                if(e.keyCode==KeyCode.LeftArrow)caret=Math.Max(0,caret-1);
                else if(e.keyCode==KeyCode.RightArrow)caret=Math.Min(value.Length,caret+1);
                else if(e.keyCode==KeyCode.Home)caret=(e.control||e.command)?0:start;
                else if(e.keyCode==KeyCode.End)caret=(e.control||e.command)?value.Length:end;
                else if(e.keyCode==KeyCode.UpArrow && start>0)
                { int previous=value.LastIndexOf('\n',Math.Max(0,start-2))+1;caret=Math.Min(start-1,previous+caret-start); }
                else if(e.keyCode==KeyCode.DownArrow && end<value.Length)
                { int next=value.IndexOf('\n',end+1);caret=Math.Min(next<0?value.Length:next,end+1+caret-start); }
                else return;
                desk.EditorCaret=caret;desk.EditorSelectAll=false;
            }
        }

        private void InsertNotebookText(DeskSession desk,string text)
        {
            if(string.IsNullOrEmpty(text))return;
            bool scriptEditor=desk.Desktop.App==DesktopApp.Scripts;
            string value=scriptEditor?desk.Script:desk.TrialKey;
            int caret=Mathf.Clamp(desk.EditorCaret,0,value.Length);
            if(desk.EditorSelectAll){value="";caret=0;desk.EditorSelectAll=false;}
            foreach(char c in text.Replace("\r",""))
            {
                if(c=='\b'){if(caret>0)value=value.Remove(--caret,1);}
                else if(value.Length<(scriptEditor?16000:12) && (!char.IsControl(c) || scriptEditor && c=='\n'))
                { value=value.Insert(caret++,c.ToString()); }
            }
            if(scriptEditor)desk.Script=value;else desk.TrialKey=value;
            desk.EditorCaret=caret;
        }

        private void ReadNotebookEditorText(DeskSession desk)
        {
            if(desk.Running || (desk.Desktop.App!=DesktopApp.Scripts && (!desk.EditingKey || desk.Desktop.Locked)))return;
            if(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl)||Input.GetKey(KeyCode.LeftCommand)||Input.GetKey(KeyCode.RightCommand))return;
            // Enter and Tab are handled once by key events; translated characters
            // preserve keyboard layout and modifiers, as in the Bash terminal.
            InsertNotebookText(desk,new string(Input.inputString.Where(c=>c!='\n' && c!='\r' && c!='\t' && c!='\b').ToArray()));
        }

        private void OpenPaperScript(Transmission packet)
        {
            var desk=equipment!=null && equipment.Powered(0) && !receiverDesk.Desktop.Locked?receiverDesk:
                equipment!=null && equipment.Powered(1) && !transmitterDesk.Desktop.Locked?transmitterDesk:null;
            if(desk==null){paperNotice="Power on a computer, then open Python Editor from Start.";return;}
            SelectPacket(packet);SaveCipherNotebook();
            desk.Desktop.Open(DesktopApp.Scripts);desk.EditorCaret=desk.Script.Length;
            SetRoomFocus(desk==receiverDesk?RoomFocus.Receiver:RoomFocus.Transmitter);
        }
    }
}
