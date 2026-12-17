using System;
using System.Collections.Generic;
using Naghsh.Engine;
using UnityEngine;
using UnityEngine.UI;
namespace Naghsh.Presentation
{
    public sealed class LiquidPresentationAdapter:MaskableGraphic
    {
        // Production presentation keeps the committed fill and flow, without fixture labels.
        public bool ProductionStyle { get; set; }
        private readonly Dictionary<string,bool> visibility=new Dictionary<string,bool>();
        private Text ledger;private GameSession session;private LiquidSimulation simulation;private long revision=-1;private readonly Dictionary<string,Text> labels=new Dictionary<string,Text>();private readonly Dictionary<string,string> shown=new Dictionary<string,string>();private readonly Dictionary<string,Vector2> positions=new Dictionary<string,Vector2>();
        public void Bind(GameSession value)
        {session=value;raycastTarget=false;rectTransform.sizeDelta=new Vector2(720,700);foreach(var c in session.Definition.Liquids.Containers)Label(c.Id);foreach(var s in session.Definition.Liquids.Sources)Label(s.Id);foreach(var v in session.Definition.Liquids.Valves)Label(v.Id);ledger=NewLabel("Liquid accounting");Refresh();}
        private Text NewLabel(string id){var go=new GameObject(id+" value",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));go.transform.SetParent(transform,false);var t=go.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=16;t.alignment=TextAnchor.MiddleCenter;t.color=new Color(.1f,.15f,.2f);t.raycastTarget=false;t.rectTransform.sizeDelta=new Vector2(210,28);return t;}
        private void Label(string id)=>labels.Add(id,NewLabel(id));
        private void TextAt(string id,string value,Vector2 position){if(ProductionStyle){labels[id].gameObject.SetActive(false);return;}if(!shown.TryGetValue(id,out var old)||old!=value){labels[id].text=value;shown[id]=value;}labels[id].rectTransform.anchoredPosition=position;}
        private Vector2 Centre(string id){simulation.Region(id,out var left,out var bottom,out var width,out var height);return new Vector2((float)(left+width/2),(float)(bottom+height));}
        public void Refresh()
        {
            if(session?.State==null)return;var changed=simulation!=session.Liquids||revision!=session.Liquids.Revision;simulation=session.Liquids;revision=simulation.Revision;
            foreach(var c in session.Definition.Liquids.Containers){var p=Centre(c.Id);if(!positions.TryGetValue(c.Id,out var old)||old!=p){changed=true;positions[c.Id]=p;}var visible=c.OwnerId==null||session.State.Entities[c.OwnerId].Visible;if(!visibility.TryGetValue(c.Id,out var wasVisible)||wasVisible!=visible)changed=true;visibility[c.Id]=visible;labels[c.Id].gameObject.SetActive(visible);}
            foreach(var source in session.Definition.Liquids.Sources)if(source.OwnerId!=null){var e=session.State.Entities[source.OwnerId];var point=new Vector2(e.X,e.Y);if(!positions.TryGetValue(source.Id,out var old)||old!=point){changed=true;positions[source.Id]=point;}if(!visibility.TryGetValue(source.Id,out var wasVisible)||wasVisible!=e.Visible)changed=true;visibility[source.Id]=e.Visible;labels[source.Id].gameObject.SetActive(e.Visible);}
            foreach(var valve in session.Definition.Liquids.Valves)if(valve.OwnerId!=null){var e=session.State.Entities[valve.OwnerId];var point=new Vector2(e.X,e.Y);if(!positions.TryGetValue(valve.Id,out var old)||old!=point){changed=true;positions[valve.Id]=point;}if(!visibility.TryGetValue(valve.Id,out var wasVisible)||wasVisible!=e.Visible)changed=true;visibility[valve.Id]=e.Visible;labels[valve.Id].gameObject.SetActive(e.Visible);}
            if(!changed)return;
            foreach(var c in session.Definition.Liquids.Containers){var v=simulation.Containers[c.Id];TextAt(c.Id,$"{c.Id}  {v.Volume:0.00} / {v.Capacity:0.##}",Centre(c.Id)+Vector2.up*14);}
            ledger.gameObject.SetActive(!ProductionStyle);
            if(ProductionStyle){SetVerticesDirty();return;}
            foreach(var s in session.Definition.Liquids.Sources){var v=simulation.Sources[s.Id];var p=s.OwnerId==null?Centre(s.TargetId)+Vector2.up*48:new Vector2(session.State.Entities[s.OwnerId].X,session.State.Entities[s.OwnerId].Y)+Vector2.down*35;TextAt(s.Id,v.Infinite?$"{s.Id}: infinite":$"{s.Id}: {v.Remaining:0.00} left",p);}
            foreach(var v in session.Definition.Liquids.Valves){var p=v.OwnerId==null?Vector2.zero:new Vector2(session.State.Entities[v.OwnerId].X,session.State.Entities[v.OwnerId].Y)+Vector2.down*32;TextAt(v.Id,$"{v.Id}: {simulation.Valves[v.Id].Opening:0%}",p);}
            ledger.text=$"Drained {simulation.Drained:0.00}    Spilled {simulation.Spilled:0.00}";ledger.rectTransform.anchoredPosition=new Vector2(0,-265);SetVerticesDirty();
        }
        private void Quad(VertexHelper vh,Vector2 min,Vector2 max,Color c){var i=vh.currentVertCount;vh.AddVert(min,c,Vector2.zero);vh.AddVert(new Vector2(min.x,max.y),c,Vector2.zero);vh.AddVert(max,c,Vector2.zero);vh.AddVert(new Vector2(max.x,min.y),c,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);}
        private void Line(VertexHelper vh,Vector2 a,Vector2 b,Color c,float width=2){var n=new Vector2(-(b-a).y,(b-a).x).normalized*width;var i=vh.currentVertCount;vh.AddVert(a-n,c,Vector2.zero);vh.AddVert(a+n,c,Vector2.zero);vh.AddVert(b+n,c,Vector2.zero);vh.AddVert(b-n,c,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(session?.State==null||simulation==null||session.State.Status==LevelStatus.Completed)return;
            var rgb=session.Definition.Liquids.Liquids[0].Color;var water=new Color((float)rgb.R,(float)rgb.G,(float)rgb.B,.5f);
            foreach(var c in session.Definition.Liquids.Containers){if(c.OwnerId!=null&&!session.State.Entities[c.OwnerId].Visible)continue;simulation.Region(c.Id,out var left,out var bottom,out var width,out var height);var fill=height*simulation.Containers[c.Id].FillRatio;var a=new Vector2((float)left,(float)bottom);var b=a+new Vector2((float)width,(float)height);if(fill>0)Quad(vh,a,a+new Vector2((float)width,(float)fill),water);Line(vh,a,new Vector2(a.x,b.y),Color.gray);Line(vh,a,new Vector2(b.x,a.y),Color.gray);Line(vh,new Vector2(b.x,a.y),b,Color.gray);Line(vh,new Vector2(a.x,(float)(bottom+fill)),new Vector2(b.x,(float)(bottom+fill)),Color.cyan);}
            foreach(var d in session.Definition.Liquids.Connections){if(!visibility[d.SourceId]||!visibility[d.DestinationId])continue;var a=Centre(d.SourceId);var b=Centre(d.DestinationId);var active=simulation.Connections[d.Id].Enabled&&simulation.Connections[d.Id].Active;Line(vh,a,b,active?Color.cyan:new Color(.4f,.4f,.4f,.45f),active?3:1);if(active){var mid=(a+b)/2;var direction=(b-a).normalized;Line(vh,mid-direction*10,mid+direction*10,Color.blue,2);Line(vh,mid+direction*10,mid+new Vector2(-direction.y,direction.x)*7,Color.blue);}}
            foreach(var d in session.Definition.Liquids.Drains){if(!visibility[d.SourceId]||(d.DestinationId!=null&&!visibility[d.DestinationId]))continue;var from=Centre(d.SourceId);var to=d.DestinationId==null?from+Vector2.down*80:Centre(d.DestinationId);Line(vh,from,to,simulation.Drains[d.Id].Enabled&&simulation.LastFlows[d.Id]>LiquidMath.Epsilon?Color.cyan:Color.gray);}
            foreach(var d in session.Definition.Liquids.Sources){if(!simulation.Sources[d.Id].Enabled||simulation.LastFlows[d.Id]<=LiquidMath.Epsilon||!visibility[d.TargetId]||(d.OwnerId!=null&&!session.State.Entities[d.OwnerId].Visible))continue;var to=Centre(d.TargetId);var from=d.OwnerId==null?to+Vector2.up*60:new Vector2(session.State.Entities[d.OwnerId].X,session.State.Entities[d.OwnerId].Y);Line(vh,from,to,Color.cyan,2);}
        }
        private void OnDrawGizmosSelected(){if(simulation==null)return;Gizmos.color=Color.cyan;foreach(var c in session.Definition.Liquids.Containers){simulation.Region(c.Id,out var x,out var y,out var w,out var h);Gizmos.DrawWireCube(transform.TransformPoint(new Vector3((float)(x+w/2),(float)(y+h/2))),transform.TransformVector(new Vector3((float)w,(float)h)));var level=(float)simulation.SurfaceHeight(c.Id);Gizmos.DrawLine(transform.TransformPoint(new Vector3((float)x,level)),transform.TransformPoint(new Vector3((float)(x+w),level)));}}
    }
}
