using System;
using System.Collections.Generic;
using System.Linq;

namespace Codebreaker
{
    [Serializable] public struct PencilPoint
    {
        public float x, y;
        public PencilPoint(float x, float y) { this.x=x;this.y=y; }
    }
    [Serializable] public sealed class PencilStroke
    {
        public List<PencilPoint> points = new List<PencilPoint>();
        public PencilStroke Copy() => new PencilStroke { points = new List<PencilPoint>(points) };
    }
    [Serializable] public sealed class PaperDrawing
    {
        public List<PencilStroke> strokes = new List<PencilStroke>();
        [NonSerialized] private Stack<List<PencilStroke>> history;
        public bool CanUndo => history != null && history.Count > 0;
        public PaperDrawing Copy() => new PaperDrawing { strokes=strokes.Select(s=>s.Copy()).ToList() };
        public void BeginEdit(bool pencil)
        {
            if(history==null)history=new Stack<List<PencilStroke>>();
            if(history.Count>=24)history.Clear();
            history.Push(strokes.Select(s=>s.Copy()).ToList());
            if(pencil && strokes.Count<128)strokes.Add(new PencilStroke());
        }
        public void Point(float x,float y)
        {
            if(strokes.Count==0 || strokes.Count>128)return;
            var points=strokes[strokes.Count-1].points;
            if(points.Count<1024)points.Add(new PencilPoint(Math.Max(0,Math.Min(1,x)),Math.Max(0,Math.Min(1,y))));
        }
        public void Erase(float x,float y,float radius)
        {
            strokes.RemoveAll(stroke=>stroke.points.Any(p=>Distance(p,new PencilPoint(x,y))<=radius*radius) ||
                Enumerable.Range(1,Math.Max(0,stroke.points.Count-1)).Any(i=>OnSegment(stroke.points[i-1],stroke.points[i],x,y,radius)));
        }
        private static float Distance(PencilPoint a,PencilPoint b) => (a.x-b.x)*(a.x-b.x)+(a.y-b.y)*(a.y-b.y);
        private static bool OnSegment(PencilPoint a,PencilPoint b,float x,float y,float radius)
        {
            float length=Distance(a,b);
            float t=length==0?0:Math.Max(0,Math.Min(1,((x-a.x)*(b.x-a.x)+(y-a.y)*(b.y-a.y))/length));
            return Distance(new PencilPoint(a.x+t*(b.x-a.x),a.y+t*(b.y-a.y)),new PencilPoint(x,y))<=radius*radius;
        }
        public void Undo() { if(CanUndo)strokes=history.Pop(); }
    }
}
