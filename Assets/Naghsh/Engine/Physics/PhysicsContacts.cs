using System;
using System.Collections.Generic;
namespace Naghsh.Engine
{
    public readonly struct PhysicsContactObservation
    {
        public int FirstCollider { get; } public int SecondCollider { get; }
        public string First { get; } public string Second { get; }
        public bool FirstTrigger { get; } public bool SecondTrigger { get; }
        public float X { get; } public float Y { get; } public float NormalX { get; } public float NormalY { get; } public float RelativeX { get; } public float RelativeY { get; }
        public PhysicsContactObservation(int firstCollider,int secondCollider,string first,string second,bool firstTrigger,bool secondTrigger,
            float x=0,float y=0,float normalX=0,float normalY=0,float relativeX=0,float relativeY=0)
        {
            FirstCollider=Math.Min(firstCollider,secondCollider);SecondCollider=Math.Max(firstCollider,secondCollider);
            var swap=string.CompareOrdinal(first,second)>0;
            First=swap?second:first;Second=swap?first:second;FirstTrigger=swap?secondTrigger:firstTrigger;SecondTrigger=swap?firstTrigger:secondTrigger;
            X=x;Y=y;NormalX=swap?-normalX:normalX;NormalY=swap?-normalY:normalY;RelativeX=swap?-relativeX:relativeX;RelativeY=swap?-relativeY:relativeY;
        }
    }
    public sealed class PhysicsContacts
    {
        private readonly struct ColliderPair : IEquatable<ColliderPair>
        {
            public readonly int A,B; public readonly bool Trigger;
            public ColliderPair(PhysicsContactObservation c){A=c.FirstCollider;B=c.SecondCollider;Trigger=c.FirstTrigger||c.SecondTrigger;}
            public bool Equals(ColliderPair o)=>A==o.A&&B==o.B&&Trigger==o.Trigger;
            public override bool Equals(object o)=>o is ColliderPair p&&Equals(p);
            public override int GetHashCode()=>((A*397)^B)*2+(Trigger?1:0);
        }
        private readonly struct EntityPair : IEquatable<EntityPair>
        {
            public readonly string A,B; public readonly bool Trigger;
            public EntityPair(PhysicsContactObservation c){A=c.First;B=c.Second;Trigger=c.FirstTrigger||c.SecondTrigger;}
            public EntityPair(string a,string b,bool trigger){if(string.CompareOrdinal(a,b)>0){A=b;B=a;}else{A=a;B=b;}Trigger=trigger;}
            public bool Equals(EntityPair o)=>A==o.A&&B==o.B&&Trigger==o.Trigger;
            public override bool Equals(object o)=>o is EntityPair p&&Equals(p);
            public override int GetHashCode()=>((A.GetHashCode()*397)^B.GetHashCode())*2+(Trigger?1:0);
        }
        private struct Summary { public PhysicsContactObservation Contact; public bool FirstTrigger,SecondTrigger; }
        private struct Change { public EntityPair Pair; public Summary Summary; public bool Started; }
        private Dictionary<EntityPair,Summary> current,next;
        private readonly HashSet<ColliderPair> pairs;
        private readonly List<Change> changes;
        private readonly int maximum;
        private static readonly Comparison<Change> ChangeOrder=CompareChanges;
        public int LogicalPairCount=>current.Count;
        public int ColliderPairCount=>pairs.Count;
        public PhysicsContacts(int maximumPairs)
        {maximum=maximumPairs;current=new Dictionary<EntityPair,Summary>(maximumPairs);next=new Dictionary<EntityPair,Summary>(maximumPairs);pairs=new HashSet<ColliderPair>();changes=new List<Change>(maximumPairs*2);}
        public void BeginStep(){next.Clear();pairs.Clear();changes.Clear();}
        public bool Observe(PhysicsContactObservation c)
        {
            if(c.First==c.Second)return true;
            var key=new ColliderPair(c);if(pairs.Contains(key))return true;
            if(pairs.Count>=maximum)return false;pairs.Add(key);
            var entity=new EntityPair(c);
            if(!next.TryGetValue(entity,out var summary))summary=new Summary{Contact=c};
            summary.FirstTrigger|=c.FirstTrigger;summary.SecondTrigger|=c.SecondTrigger;next[entity]=summary;return true;
        }
        public bool Touching(string a,string b)=>a!=null&&b!=null&&current.ContainsKey(new EntityPair(a,b,false));
        public bool Inside(string entity,string trigger)
        {
            if(entity==null||trigger==null||!current.TryGetValue(new EntityPair(entity,trigger,true),out var s))return false;
            return string.CompareOrdinal(entity,trigger)<0?s.SecondTrigger:s.FirstTrigger;
        }
        public void PrepareCommit()
        {
            foreach(var pair in current)if(!next.ContainsKey(pair.Key))changes.Add(new Change{Pair=pair.Key,Summary=pair.Value,Started=false});
            foreach(var pair in next)if(!current.ContainsKey(pair.Key))changes.Add(new Change{Pair=pair.Key,Summary=pair.Value,Started=true});
            var old=current;current=next;next=old;
            if(changes.Count>1)changes.Sort(ChangeOrder);
        }
        public void PublishChanges(string level,Action<PuzzleEvent> publish)
        {
            for(var i=0;i<changes.Count;i++)
            {
                var change=changes[i];var c=change.Summary.Contact;
                var kind=change.Pair.Trigger?(change.Started?PuzzleEventKind.TriggerEntered:PuzzleEventKind.TriggerExited):(change.Started?PuzzleEventKind.CollisionStarted:PuzzleEventKind.CollisionEnded);
                publish(new PhysicsContactEvent(kind,level,c.First,c.Second,change.Summary.FirstTrigger,change.Summary.SecondTrigger,c.X,c.Y,c.NormalX,c.NormalY,c.RelativeX,c.RelativeY));
            }
        }
        public void Commit(string level,Action<PuzzleEvent> publish){PrepareCommit();PublishChanges(level,publish);}
        private static int CompareChanges(Change a,Change b)
        {var order=string.CompareOrdinal(a.Pair.A,b.Pair.A);if(order!=0)return order;order=string.CompareOrdinal(a.Pair.B,b.Pair.B);return order!=0?order:a.Pair.Trigger.CompareTo(b.Pair.Trigger);}
        public void Clear(){current.Clear();next.Clear();pairs.Clear();changes.Clear();}
    }
}
