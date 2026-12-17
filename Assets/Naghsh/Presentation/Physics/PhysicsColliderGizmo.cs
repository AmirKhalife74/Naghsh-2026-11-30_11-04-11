using Naghsh.Engine;
using UnityEngine;
namespace Naghsh.Presentation
{
    public sealed class PhysicsColliderGizmo:MonoBehaviour
    {
        private EntityDefinition definition;
        public void Bind(EntityDefinition value)=>definition=value;
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if(definition?.Physics==null)return;
            foreach(var c in definition.Physics.Colliders)
            {
                Gizmos.color=!c.Enabled?Color.gray:c.IsTrigger?Color.yellow:Color.green;
                if(c.Kind==PhysicsColliderKind.Circle)
                {
                    var previous=new Vector2(c.OffsetX+c.Radius,c.OffsetY);
                    for(var i=1;i<=32;i++){var t=i*Mathf.PI*2/32;var next=new Vector2(c.OffsetX+Mathf.Cos(t)*c.Radius,c.OffsetY+Mathf.Sin(t)*c.Radius);Line(previous,next);previous=next;}
                }
                else if(c.Kind==PhysicsColliderKind.Box)
                {
                    var a=new Vector2(c.OffsetX-c.Width/2,c.OffsetY-c.Height/2);var b=new Vector2(c.OffsetX+c.Width/2,c.OffsetY-c.Height/2);
                    var d=new Vector2(c.OffsetX-c.Width/2,c.OffsetY+c.Height/2);var e=new Vector2(c.OffsetX+c.Width/2,c.OffsetY+c.Height/2);Line(a,b);Line(b,e);Line(e,d);Line(d,a);
                }
                else for(var i=0;i<c.Points.Count;i++){var a=c.Points[i];var b=c.Points[(i+1)%c.Points.Count];Line(new Vector2(a.X+c.OffsetX,a.Y+c.OffsetY),new Vector2(b.X+c.OffsetX,b.Y+c.OffsetY));}
            }
        }
        private void Line(Vector2 a,Vector2 b)=>Gizmos.DrawLine(transform.TransformPoint(a),transform.TransformPoint(b));
#endif
    }
}
