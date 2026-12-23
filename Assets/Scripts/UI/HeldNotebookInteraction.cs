using System;
using System.Collections.Generic;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private Vector2 NotebookPointer => heldNotebook!=null?notebookPointer:Event.current.mousePosition;
        private bool NotebookTouch(Rect rect,string description)
        {
            if(heldNotebook==null)return Touch(rect,description);
            if(!notebookPointing || !heldNotebook.Interactive || !rect.Contains(notebookPointer))return false;
            if(Event.current.type!=EventType.MouseDown || Event.current.button!=0)return false;
            Event.current.Use();return true;
        }
        private void NotebookFill(Rect rect,Color color)
        {
            if(heldNotebook==null)FieldUI.Fill(rect,color);
            else if(Event.current.type==EventType.Repaint)heldNotebook.Print.Fill(rect,color);
        }
        private void NotebookWire(Vector2 a,Vector2 b,Color color,float width=1)
        {
            if(heldNotebook==null)FieldUI.Wire(a,b,color,width);
            else if(Event.current.type==EventType.Repaint)heldNotebook.Print.Wire(a,b,color,width);
        }
        private void NotebookBorder(Rect rect,Color color,float width=1)
        {
            NotebookFill(new Rect(rect.x,rect.y,rect.width,width),color);NotebookFill(new Rect(rect.x,rect.yMax-width,rect.width,width),color);
            NotebookFill(new Rect(rect.x,rect.y,width,rect.height),color);NotebookFill(new Rect(rect.xMax-width,rect.y,width,rect.height),color);
        }
        private void NotebookText(Rect rect,string text,int size=16,Color? color=null,Font font=null,bool wrap=false,TextAnchor align=TextAnchor.UpperLeft)
        {
            if(heldNotebook==null)ui.Text(rect,text,size,color,font,wrap,align);
            else if(Event.current.type==EventType.Repaint)heldNotebook.Print.Text(rect,text,size,color??NotebookInk,font??ui.Sans,wrap,align);
        }
        private static List<string> NotebookLines(string text,int columns)
        {
            var lines=new List<string>();
            foreach(string paragraph in text.Replace("\r","").Split('\n'))
            {
                if(paragraph.Length==0){lines.Add("");continue;}
                for(int i=0;i<paragraph.Length;i+=columns)lines.Add(paragraph.Substring(i,Math.Min(columns,paragraph.Length-i)));
            }
            return lines;
        }
        private void DrawNotebookLongText(Rect rect,string text,int size,ref Vector2 scroll)
        {
            int columns=Math.Max(1,(int)(rect.width/(size*.61f)));
            var lines=NotebookLines(text,columns);int visible=Math.Max(1,(int)(rect.height/(size*1.25f)));
            if(rect.Contains(notebookPointer) && Event.current.type==EventType.ScrollWheel)
            {scroll.y=Mathf.Clamp(scroll.y+(Event.current.delta.y>0?1:-1),0,Math.Max(0,lines.Count-visible));Event.current.Use();}
            int first=Mathf.Clamp((int)scroll.y,0,Math.Max(0,lines.Count-visible));
            for(int i=0;i<visible && i+first<lines.Count;i++)NotebookText(new Rect(rect.x,rect.y+i*size*1.25f,rect.width,30),lines[first+i],size,NotebookInk,ui.Mono);
            if(lines.Count>visible)NotebookText(new Rect(rect.xMax-35,rect.yMax-14,40,14),(first+1)+"/"+lines.Count,10,PencilBlue,ui.Mono);
        }
        private void DrawNotebookWriting(CipherCaseNote note)
        {
            var rect=new Rect(840,631,540,67);
            if(NotebookTouch(rect,"WRITE WITH PENCIL"))
            {notebookWriting=true;notebookCaret=note.reason.Length;notebookSelectAll=false;}
            string text=note.reason;
            if(notebookWriting)
            {
                notebookCaret=Mathf.Clamp(notebookCaret,0,text.Length);
                if(notebookSelectAll)NotebookFill(rect,new Color(.3f,.47f,.56f,.12f));
                if((int)(Time.unscaledTime*2)%2==0)text=text.Insert(notebookCaret,"|");
            }
            else if(text.Length==0)NotebookText(new Rect(841,634,530,28),"Pencil your reasoning here…",15,FieldUI.Hex("7D8B82"),ui.Sans);
            DrawNotebookLongText(rect,text,17,ref notebookNoteScroll);
        }
        private void UpdateHeldNotebook(float dt)
        {
            if(heldNotebook==null)return;
            heldNotebook.SetOpen(roomFocus==RoomFocus.Analysis && !analystDesk);
            heldNotebook.Tick(dt);
            if(roomFocus==RoomFocus.Analysis && PaperWorkbenchOpen && heldNotebook.Interactive)
            return; // Worksheet text is handled once, through queued IMGUI keyboard events.
            if(roomFocus!=RoomFocus.Analysis){notebookWriting=false;return;}
            if(!notebookWriting || !heldNotebook.Interactive || NotebookPacket==null)return;
            if(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl)||Input.GetKey(KeyCode.LeftCommand)||Input.GetKey(KeyCode.RightCommand))return;
            var note=notebook.Entry(notebookPacket,CipherHandbook.Methods[notebookMethod].Id);
            foreach(char c in Input.inputString)
            {
                notebookCaret=Mathf.Clamp(notebookCaret,0,note.reason.Length);
                if(c=='\b')
                {
                    if(notebookSelectAll){note.reason="";notebookCaret=0;notebookSelectAll=false;}
                    else if(notebookCaret>0)note.reason=note.reason.Remove(--notebookCaret,1);
                    else continue;
                }
                else if(!char.IsControl(c))
                {
                    if(notebookSelectAll){note.reason="";notebookCaret=0;notebookSelectAll=false;}
                    if(note.reason.Length>=1200)continue;
                    note.reason=note.reason.Insert(notebookCaret++,c.ToString());
                }
                else continue;
                DirtyNotebook();FollowNotebookCaret(note.reason);
                OfficeSfx(OfficeSound.Pencil,modeledRoom.view.transform.position);
            }
        }
        private void FollowNotebookCaret(string text)
        {
            int line=NotebookLines(text.Substring(0,Mathf.Clamp(notebookCaret,0,text.Length)),52).Count-1;
            notebookNoteScroll.y=Mathf.Max(0,line-2);
        }
        private void HandleNotebookWriting(Event e)
        {
            if(NotebookPacket==null)return;
            var note=notebook.Entry(notebookPacket,CipherHandbook.Methods[notebookMethod].Id);
            notebookCaret=Mathf.Clamp(notebookCaret,0,note.reason.Length);
            if(e.control && e.keyCode==KeyCode.A)notebookSelectAll=true;
            else if(e.control && e.keyCode==KeyCode.V)
            {
                if(notebookSelectAll){note.reason="";notebookCaret=0;notebookSelectAll=false;}
                string paste=(GUIUtility.systemCopyBuffer??"").Replace("\r","");
                paste=paste.Substring(0,Math.Min(paste.Length,1200-note.reason.Length));
                note.reason=note.reason.Insert(notebookCaret,paste);notebookCaret+=paste.Length;DirtyNotebook();
            }
            else if(e.keyCode==KeyCode.LeftArrow){notebookCaret=Math.Max(0,notebookCaret-1);notebookSelectAll=false;}
            else if(e.keyCode==KeyCode.RightArrow){notebookCaret=Math.Min(note.reason.Length,notebookCaret+1);notebookSelectAll=false;}
            else if(e.keyCode==KeyCode.Home){notebookCaret=0;notebookSelectAll=false;}
            else if(e.keyCode==KeyCode.End){notebookCaret=note.reason.Length;notebookSelectAll=false;}
            else if(e.keyCode==KeyCode.Delete)
            {
                if(notebookSelectAll){note.reason="";notebookCaret=0;notebookSelectAll=false;}
                else if(notebookCaret<note.reason.Length)note.reason=note.reason.Remove(notebookCaret,1);
                DirtyNotebook();
            }
            else if(e.keyCode==KeyCode.Return && note.reason.Length<1200)
            {note.reason=note.reason.Insert(notebookCaret++,"\n");DirtyNotebook();}
            FollowNotebookCaret(note.reason);e.Use();
        }
        private void DrawCipherSketch(string methodId,Vector2 center)
        {
            Color color=FieldUI.Hex("686451");
            for(int i=0;i<24;i++)
            {float a=i*Mathf.PI*2/24,b=(i+1)*Mathf.PI*2/24;NotebookWire(center+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*24,center+new Vector2(Mathf.Sin(b),Mathf.Cos(b))*24,color,1.5f);}
            NotebookText(new Rect(center.x-17,center.y-10,40,25),methodId=="caesar"?"+3":"KEY",12,color,ui.Mono);
        }
    }
}
