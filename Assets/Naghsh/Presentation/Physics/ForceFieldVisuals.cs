using System.Collections.Generic;
using Naghsh.Engine;
using UnityEngine;
using UnityEngine.UI;
namespace Naghsh.Presentation
{
    // One noninteractive UI graphic per field; geometry is presentation only.
    public sealed class ForceFieldVisuals:MonoBehaviour
    {
        private GameSession session;private RectTransform coordinates;private MagneticResponseGraphic magnetic;
        // Production presentation draws the same authored geometry with a quieter palette.
        public bool ProductionStyle { get; set; }
        private readonly List<ForceFieldGraphic> graphics=new List<ForceFieldGraphic>();
        public void Bind(GameSession session,RectTransform coordinates)
        {this.session=session;this.coordinates=coordinates;var overlay=new GameObject("Magnetic indicators",typeof(RectTransform),typeof(CanvasRenderer));overlay.transform.SetParent(transform,false);magnetic=overlay.AddComponent<MagneticResponseGraphic>();magnetic.raycastTarget=false;magnetic.Bind(session,coordinates);foreach(var field in session.Definition.ForceFields)
         {var go=new GameObject(field.Id,typeof(RectTransform),typeof(CanvasRenderer));go.transform.SetParent(transform,false);var graphic=go.AddComponent<ForceFieldGraphic>();graphic.raycastTarget=false;graphic.Field=field;graphics.Add(graphic);}}
        public void Refresh()
        {
            if(session?.State==null)return;magnetic.SetVerticesDirty();
            foreach(var g in graphics)
            {var f=session.Environment.Fields[g.Field.Id];var active=session.Environment.TryWorldField(g.Field.Id,out var x,out var y,out var dx,out var dy);
             g.rectTransform.position=coordinates.TransformPoint(new Vector3(x,y));g.rectTransform.sizeDelta=g.Field.Region==ForceRegion.Circle?Vector2.one*f.Range*2:new Vector2(g.Field.Width,g.Field.Height);
             g.rectTransform.rotation=coordinates.rotation*Quaternion.Euler(0,0,g.Field.OwnerId==null?0:session.State.Entities[g.Field.OwnerId].Rotation);
             g.Direction=((Vector2)g.rectTransform.InverseTransformVector(coordinates.TransformVector(new Vector3(dx,dy)))).normalized;g.Power=f.Strength;g.color=active?(ProductionStyle?new Color(.80f,.70f,.48f,.34f):(g.Field.Kind==ForceFieldKind.Magnetic?new Color(1,.3f,.6f,.6f):new Color(.25f,.8f,1,.6f))):new Color(.5f,.5f,.5f,ProductionStyle?.08f:.2f);g.SetVerticesDirty();}
        }
        private void OnDrawGizmos()
        {
            foreach(var g in graphics){if(g==null)continue;Gizmos.color=g.color;var r=g.rectTransform;var corners=new Vector3[4];r.GetWorldCorners(corners);for(var i=0;i<4;i++)Gizmos.DrawLine(corners[i],corners[(i+1)%4]);Gizmos.DrawRay(r.position,r.TransformVector(g.Direction*50));}
        }
    }
    public sealed class ForceFieldGraphic:MaskableGraphic
    {
        [System.NonSerialized]public ForceFieldDefinition Field;public Vector2 Direction;public float Power;
        private void Line(VertexHelper vh,Vector2 a,Vector2 b,float width)
        {var n=new Vector2(-(b-a).y,(b-a).x).normalized*width;var i=vh.currentVertCount;vh.AddVert(a-n,color,Vector2.zero);vh.AddVert(a+n,color,Vector2.zero);vh.AddVert(b+n,color,Vector2.zero);vh.AddVert(b-n,color,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(Field==null)return;var h=rectTransform.rect.size/2;
            if(Field.Region==ForceRegion.Circle){for(var i=0;i<48;i++){var a=i*Mathf.PI/24;var b=(i+1)*Mathf.PI/24;Line(vh,new Vector2(Mathf.Cos(a)*h.x,Mathf.Sin(a)*h.y),new Vector2(Mathf.Cos(b)*h.x,Mathf.Sin(b)*h.y),1);}}
            else{Line(vh,-h,new Vector2(h.x,-h.y),1);Line(vh,new Vector2(h.x,-h.y),h,1);Line(vh,h,new Vector2(-h.x,h.y),1);Line(vh,new Vector2(-h.x,h.y),-h,1);}
            var direction=Field.Kind==ForceFieldKind.RadialRepulsion?Vector2.right:Field.Kind==ForceFieldKind.RadialAttraction||Field.Kind==ForceFieldKind.Magnetic?Vector2.left:Direction;
            var tip=direction*Mathf.Min(70,20+Power*10);Line(vh,Vector2.zero,tip,2);Line(vh,tip,tip-direction*12+new Vector2(-direction.y,direction.x)*8,2);Line(vh,tip,tip-direction*12-new Vector2(-direction.y,direction.x)*8,2);
        }
    }
}

namespace Naghsh.Presentation
{
    public sealed class MagneticResponseGraphic:MaskableGraphic
    {
        private GameSession session;private RectTransform coordinates;private readonly List<string> ids=new List<string>();
        public void Bind(GameSession value,RectTransform space){session=value;coordinates=space;foreach(var e in session.Definition.Entities)if(e.Physics!=null)ids.Add(e.Id);}
        private Vector2 Point(string id){var e=session.State.Entities[id];return rectTransform.InverseTransformPoint(coordinates.TransformPoint(new Vector3(e.X,e.Y)));}
        private void Line(VertexHelper vh,Vector2 a,Vector2 b,Color c)
        {var n=new Vector2(-(b-a).y,(b-a).x).normalized;var i=vh.currentVertCount;vh.AddVert(a-n,c,Vector2.zero);vh.AddVert(a+n,c,Vector2.zero);vh.AddVert(b+n,c,Vector2.zero);vh.AddVert(b-n,c,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(session?.State==null)return;var shown=0;
            for(var i=0;i<ids.Count;i++)for(var j=i+1;j<ids.Count&&shown<32;j++)
            {var a=ids[i];var b=ids[j];if(!session.State.Entities[a].Visible||!session.State.Entities[b].Visible)continue;
             var sign=ForceMath.MagneticSign(session.Environment.Polarities[a],session.Environment.Polarities[b]);if(sign==0)continue;
             var p=Point(a);var q=Point(b);if(!session.Environment.MagneticInRange(a,b))continue;shown++;
             var c=sign>0?new Color(.2f,.7f,1,.45f):new Color(1,.3f,.3f,.45f);Line(vh,p,q,c);var mid=(p+q)/2;var d=(q-p).normalized*sign;
             Line(vh,mid,mid+d*20,c);Line(vh,mid+d*20,mid+d*10+new Vector2(-d.y,d.x)*6,c);}
        }
    }
}
