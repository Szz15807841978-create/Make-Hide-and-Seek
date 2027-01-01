using UnityEngine;

// A sliding curtain is counterbalanced. Only its exposed section collides.
[RequireComponent(typeof(Rigidbody))]
public class HandDoor : MonoBehaviour {
    public bool shutter;
    public Transform[] slats;
    public Vector3 bottom;
    public float travel=2.25f;
    Rigidbody body;
    BoxCollider shape;
    void Awake(){
        body=GetComponent<Rigidbody>();
        shape=GetComponent<BoxCollider>();
        body.solverIterations=18;
        body.solverVelocityIterations=8;
        body.maxAngularVelocity=2.8f;
        if(shutter){
            body.centerOfMass=Vector3.up*.22f;
            body.inertiaTensor=Vector3.one*6;
            Guide();
        }
    }
    public void Apply(Vector3 at,Vector3 force){
        if(shutter)force=Vector3.up*force.y;
        body.AddForceAtPosition(Vector3.ClampMagnitude(force,ScoutContact.PushStrength),at,ForceMode.Force);
    }
    public Rigidbody Body=>body;
    void FixedUpdate(){Guide();}
    public void Guide(){
        if(!shutter)return;
        float y=body.position.y-bottom.y;
        var v=body.velocity;
        v.y=Mathf.Clamp(v.y,Mathf.Max(-1.65f,-y/Time.fixedDeltaTime),Mathf.Min(1.65f,(travel-y)/Time.fixedDeltaTime));
        if(Mathf.Abs(v.y)<.012f)v.y=0;
        body.velocity=v;
        float h=2.52f-Mathf.Clamp(y,0,travel);
        // Leave clearance inside the hood for the next physics step.
        shape.size=new Vector3(2.46f,h-.095f,.085f);
        shape.center=Vector3.up*((h-.095f)*.5f);
        for(int i=0;i<slats.Length;i++){
            float visible=Mathf.Clamp(h-i*.14f,0,.14f);
            slats[i].gameObject.SetActive(visible>.002f);
            if(visible>.002f){
                slats[i].localPosition=Vector3.up*(i*.14f+visible*.5f);
                slats[i].localScale=new Vector3(2.46f,Mathf.Max(.001f,visible-.006f),.085f);
            }
        }
    }
}

// A normal grip keeps a material point on a hinged leaf. On a roller shutter
// the slats disappear into the hood, so the palms slide to the visible edge.
public sealed class DoorGrip {
    HandDoor door;
    Collider panel;
    readonly RaycastHit[] hits=new RaycastHit[24];
    Vector3 localPoint,localNormal;
    float throttle,offset;
    public bool Shutter=>door&&door.shutter;
    public bool Pulling=>!Shutter&&throttle<-.1f;
    Vector3 Normal=>Vector3.ProjectOnPlane(door.transform.TransformDirection(localNormal),Vector3.up).normalized;
    Vector3 Point=>door.transform.TransformPoint(localPoint);
    // Skip only the player. A wall or prop in front of the leaf blocks the grip.
    bool FirstHit(Transform player,Vector3 origin,Vector3 direction,float distance,out RaycastHit face){
        face=default;
        if(distance<.0001f)return false;
        int n=Physics.RaycastNonAlloc(origin,direction,hits,distance,~0,QueryTriggerInteraction.Ignore);
        var found=hits;
        if(n==hits.Length){
            found=Physics.RaycastAll(origin,direction,distance,~0,QueryTriggerInteraction.Ignore);
            n=found.Length;
        }
        for(int i=0;i<n;i++){
            var h=found[i];
            if(h.collider.transform.IsChildOf(player))continue;
            if(!face.collider||h.distance<face.distance)face=h;
        }
        return face.collider;
    }
    public bool TryGrab(Transform player,Vector3 direction,float reach){
        // Use the first solid surface. A second ray can reach the bottom of
        // a raised shutter, but cannot select a hinged door over an obstacle.
        var origin=player.position+Vector3.up*1.1f;
        bool hit=FirstHit(player,origin,direction,reach,out var face);
        if(!hit){
            var high=player.position+Vector3.up*2.32f;
            if(!FirstHit(player,high,direction,reach,out face))return false;
        }
        var rb=face.rigidbody;
        if(!rb||rb.isKinematic||!rb.TryGetComponent<HandDoor>(out var target)||!target.enabled)return false;
        if(!target.shutter&&(!hit||ScoutContact.VerticalDrag(rb)))return false;
        if(Mathf.Abs(face.normal.y)>.5f)return false;
        var shoulder=player.position+Vector3.up*1.5f;
        var ray=face.point-shoulder;
        if(!hit&&FirstHit(player,shoulder,ray.normalized,ray.magnitude,out var block)&&block.rigidbody!=rb)return false;
        door=target;panel=face.collider;
        localPoint=door.transform.InverseTransformPoint(face.point);
        localNormal=door.transform.InverseTransformDirection(face.normal);
        throttle=offset=0;
        return true;
    }
    public void Release(){door=null;panel=null;throttle=offset=0;}
    public bool Reachable(Transform player,float reach){
        if(!door||!door.isActiveAndEnabled||!panel||!panel.enabled||!panel.gameObject.activeInHierarchy||
            !door.Body||door.Body.isKinematic)return false;
        var diff=Point-player.position;
        diff.y=0;
        if(diff.magnitude>reach+.12f||Vector3.Dot(diff,Normal)>=-.04f)return false;
        if(Shutter)return Mathf.Abs(panel.bounds.min.y-player.position.y)<2.35f;
        return Mathf.Abs(Point.y-player.position.y-1.1f)<.75f&&!ScoutContact.VerticalDrag(door.Body);
    }
    public Vector3 Follow(Transform player,Vector3 input,float dt){
        var n=Normal;
        player.rotation=Quaternion.LookRotation(-n);
        throttle=Mathf.MoveTowards(throttle,input.z,dt*6);
        offset=Mathf.Clamp(offset+input.x*dt*.8f,-.27f,.27f);
        var stand=Point+n*.54f+player.right*offset;
        return Vector3.ClampMagnitude(Vector3.ProjectOnPlane(stand-player.position,Vector3.up),dt*2.65f);
    }
    Vector3 Contact(Transform player){
        if(!Shutter)return Point;
        var p=Point;p.y=player.position.y+1.18f;
        return panel.ClosestPoint(p);
    }
    public static float Effort(float input,float speed,float mass){
        float target=input*1.28f;
        float effort=(target-speed)*mass*8f;
        float limit=ScoutContact.PushStrength;
        return Mathf.Clamp(effort,-limit,limit);
    }
    public void Drive(Transform player){
        var at=Contact(player);
        var origin=player.position+Vector3.up*1.35f;
        var ray=at-origin;
        if(FirstHit(player,origin,ray.normalized,ray.magnitude,out var block)&&block.rigidbody!=door.Body)return;
        var axis=Shutter?Vector3.up:-Normal;
        float speed=Vector3.Dot(door.Body.GetPointVelocity(at),axis);
        // The character steps up to the panel before exerting full force.
        float distance=Vector3.ProjectOnPlane(at-origin,Vector3.up).magnitude;
        float contact=1-Mathf.InverseLerp(.78f,1.02f,distance);
        door.Apply(at,axis*(contact*Effort(throttle,speed,door.Body.mass)));
    }
    public void Pose(Transform player,ScoutRig rig){
        var point=Contact(player);
        for(int arm=8;arm>=5;arm-=3){
            float sign=arm==5?1:-1;
            var palm=panel.ClosestPoint(point+player.right*(sign*.14f));
            rig.Reach(arm,palm+Normal*.12f,player.right*sign*.55f-Vector3.up);
            var hand=rig[arm+2];
            hand.rotation=Quaternion.FromToRotation(hand.up,-Normal)*hand.rotation;
        }
    }
}
