using UnityEngine;
using System.Collections.Generic;

// Static-equivalent loads for carrying and display. Only PhysX applies the
// actual reactions between rigid bodies. Each support patch receives a share.
public sealed class SupportedLoad {
    public struct Patch {
        public Rigidbody body;
        public Collider shape;
        public Vector3 point;
        public float kg;
    }
    sealed class Node {
        public Rigidbody body;
        public float mass;
        public Vector3 center;
        public bool resolved,visiting;
        public readonly List<Patch> below=new List<Patch>();
        public readonly List<int> above=new List<int>();
        public void Init(Rigidbody b){
            body=b;mass=b.mass;center=b.worldCenterOfMass;
            resolved=visiting=false;below.Clear();above.Clear();
        }
    }
    readonly List<Node> pool=new List<Node>();
    readonly Dictionary<Rigidbody,int> indices=new Dictionary<Rigidbody,int>();
    readonly List<Collider> shapes=new List<Collider>(),cargo=new List<Collider>();
    Collider[] hits=new Collider[32];
    public float Mass {get;private set;}
    public bool Loaded=>indices.Count>1;
    public bool Contains(Rigidbody item)=>item&&indices.ContainsKey(item);
    public IReadOnlyList<Collider> Cargo=>cargo;
    public IReadOnlyList<Patch> Supports=>pool[0].below;
    const float gap=.014f;
    int Add(Rigidbody body){
        if(indices.TryGetValue(body,out int id))return id;
        id=indices.Count;indices.Add(body,id);
        if(pool.Count==id)pool.Add(new Node());
        pool[id].Init(body);return id;
    }
    static bool Touch(Collider lower,Collider upper){
        var t=lower.transform;var u=upper.transform;
        if(!Physics.ComputePenetration(lower,t.position+Vector3.up*gap,t.rotation,
            upper,u.position,u.rotation,out var normal,out float depth)||normal.y>-.65f)return false;
        return !Physics.ComputePenetration(lower,t.position,t.rotation,upper,u.position,u.rotation,
            out _,out float existing)||depth>existing+.001f;
    }
    void Scan(int i){
        var node=pool[i];var body=node.body;
        body.GetComponentsInChildren(false,shapes);
        foreach(var c in shapes){
            if(!c.enabled||c.isTrigger||c.attachedRigidbody!=body)continue;
            if(i>0)cargo.Add(c);
            var b=c.bounds;
            int count;
            while((count=Physics.OverlapBoxNonAlloc(b.center,b.extents+Vector3.one*gap,hits,
                Quaternion.identity,~0,QueryTriggerInteraction.Ignore))==hits.Length)
                System.Array.Resize(ref hits,hits.Length*2);
            for(int j=0;j<count;j++){
                var other=hits[j];var item=other.attachedRigidbody;
                if(item==body||other is CharacterController)continue;
                if(item&&!item.isKinematic&&item.useGravity&&Touch(c,other)){
                    int id=Add(item);
                    if(!node.above.Contains(id))node.above.Add(id);
                }
                if(!Touch(other,c))continue;
                var ob=other.bounds;
                var p=(Vector3.Max(b.min,ob.min)+Vector3.Min(b.max,ob.max))*.5f;
                p=other.ClosestPoint(c.ClosestPoint(p));
                node.below.Add(new Patch{body=item,shape=other,point=p});
            }
        }
    }
    static Vector3 Flat(Vector3 v)=>new Vector3(v.x,0,v.z);
    static void Split(Node n){
        var p=n.below;int count=p.Count;
        if(count==0)return;
        if(count==1){
            var a=p[0];a.kg=n.mass;
            // Preserve an off-centre resultant through a single broad contact.
            a.point=a.shape.ClosestPoint(new Vector3(n.center.x,a.point.y,n.center.z));
            p[0]=a;return;
        }
        // Pairwise load transfers preserve the total and never create tension.
        // Two supports converge in one transfer to the lever rule.
        var moment=Vector3.zero;
        for(int i=0;i<count;i++){
            var a=p[i];a.kg=n.mass/count;p[i]=a;
            moment+=Flat(a.point-n.center)*a.kg;
        }
        for(int pass=0;pass<16;pass++){
            float change=0;
            for(int i=0;i<count;i++)for(int j=i+1;j<count;j++){
                var a=p[i];var b=p[j];var d=Flat(b.point-a.point);
                if(d.sqrMagnitude<.000001f)continue;
                float shift=Mathf.Clamp(-Vector3.Dot(moment,d)/d.sqrMagnitude,-b.kg,a.kg);
                a.kg-=shift;b.kg+=shift;p[i]=a;p[j]=b;
                moment+=shift*d;change+=Mathf.Abs(shift);
            }
            if(change<.0001f)break;
        }
    }
    void Solve(Node n){
        if(n.resolved)return;
        n.visiting=true;
        Vector3 sum=n.center*n.mass;
        foreach(var rider in ScoutMotion.Riders){
            if(!rider||!rider.WeightOn(n.body,out var foot))continue;
            n.mass+=rider.StandingMass;sum+=foot*rider.StandingMass;
        }
        foreach(int index in n.above){
            var child=pool[index];if(child.visiting)continue;
            Solve(child);
            foreach(var patch in child.below)if(patch.body==n.body){
                n.mass+=patch.kg;sum+=patch.point*patch.kg;
            }
        }
        n.center=sum/n.mass;Split(n);
        n.resolved=true;n.visiting=false;
    }
    public void Measure(Rigidbody root){
        indices.Clear();cargo.Clear();Mass=0;
        if(!root)return;
        Add(root);
        for(int i=0;i<indices.Count;i++)Scan(i);
        Solve(pool[0]);Mass=pool[0].mass;
    }
}
