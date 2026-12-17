using Naghsh.Engine;
using UnityEngine;
using UnityEngine.UI;
namespace Naghsh.Presentation
{
    // Overlay Canvas entities do not receive URP Light2D illumination. Render the committed solution directly.
    public sealed class OpticalPresentationAdapter:MaskableGraphic
    {
        private GameSession session;private long revision=-1;private OpticalSolver solver;
        public void Bind(GameSession value){session=value;raycastTarget=false;rectTransform.sizeDelta=new Vector2(720,700);Refresh();}
        public void Refresh(){if(session?.State==null)return;if(solver!=session.Optics||revision!=session.Optics.Revision){solver=session.Optics;revision=solver.Revision;SetVerticesDirty();}}
        private static Color Display(OpticalColor e,float alpha=.8f){var c=e.Chromaticity;return new Color((float)c.R,(float)c.G,(float)c.B,alpha*Mathf.Clamp01((float)e.Intensity));}
        private void Line(VertexHelper vh,OpticalVector a,OpticalVector b,Color c,float width=2)
        {var p=new Vector2((float)a.X,(float)a.Y);var q=new Vector2((float)b.X,(float)b.Y);var n=new Vector2(-(q-p).y,(q-p).x).normalized*width;var i=vh.currentVertCount;vh.AddVert(p-n,c,Vector2.zero);vh.AddVert(p+n,c,Vector2.zero);vh.AddVert(q+n,c,Vector2.zero);vh.AddVert(q-n,c,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);}
        private void Circle(VertexHelper vh,OpticalVector p,double radius,Color c,bool fill=false)
        {for(var i=0;i<24;i++){var a=p+OpticalVector.Direction(i*15)*radius;var b=p+OpticalVector.Direction((i+1)*15)*radius;if(fill){var at=vh.currentVertCount;vh.AddVert(new Vector2((float)p.X,(float)p.Y),c,Vector2.zero);vh.AddVert(new Vector2((float)a.X,(float)a.Y),c,Vector2.zero);vh.AddVert(new Vector2((float)b.X,(float)b.Y),c,Vector2.zero);vh.AddTriangle(at,at+1,at+2);}else Line(vh,a,b,c,1);}}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(session?.State==null||solver==null||session.State.Status==LevelStatus.Completed)return;
            var shown=0;foreach(var path in solver.Paths){if(++shown>4096)break;Line(vh,path.Start,path.End,Display(path.Energy,path.Reflections>0?.95f:.65f),path.Reflections>0?2.5f:1.5f);}
            foreach(var boundary in solver.Boundaries){var m=solver.Materials[boundary.MaterialId];Line(vh,boundary.Start,boundary.End,m.Kind==OpticalMaterialKind.Mirror?Color.cyan:m.Kind==OpticalMaterialKind.Transmissive?Display(m.Transmission):new Color(.12f,.12f,.18f),2.5f);}
            foreach(var d in session.Definition.Optics.Sources)if(solver.SourcePose(d.Id,out var p,out _)){Circle(vh,p,12,Display(solver.Sources[d.Id].Color*solver.Sources[d.Id].Intensity,.35f),true);Circle(vh,p,6,Display(solver.Sources[d.Id].Color*solver.Sources[d.Id].Intensity),true);}
            foreach(var d in session.Definition.Optics.Receivers){if(d.OwnerId!=null&&!session.State.Entities[d.OwnerId].Visible)continue;var r=solver.Receivers[d.Id];var p=solver.WorldPosition(d.Position,d.OwnerId);Circle(vh,p,d.Radius,r.Activated?Color.green:r.Illuminated?Display(r.Energy):Color.gray);if(r.Illuminated)Circle(vh,p,d.Radius*.65,Display(r.Energy,.35f),true);}
            foreach(var d in session.Definition.Optics.Shadows){if(d.OwnerId!=null&&!session.State.Entities[d.OwnerId].Visible)continue;var r=solver.Shadows[d.Id];for(var i=0;i<d.Samples.Count;i++){var p=solver.WorldPosition(d.Position+d.Samples[i].Position,d.OwnerId);Circle(vh,p,12,r.Shadowed[i]?new Color(.05f,.05f,.12f,.9f):new Color(1,.85f,.3f,.6f),true);Circle(vh,p,15,d.Samples[i].MustBeShadowed?Color.magenta:Color.cyan);}}
        }
        private void OnDrawGizmosSelected()
        {
            if(solver==null)return;foreach(var path in solver.Paths){Gizmos.color=Display(path.Energy);Gizmos.DrawLine(transform.TransformPoint(new Vector3((float)path.Start.X,(float)path.Start.Y)),transform.TransformPoint(new Vector3((float)path.End.X,(float)path.End.Y)));}
        }
    }
}
