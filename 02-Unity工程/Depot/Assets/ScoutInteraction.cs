using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class ScoutInteraction : MonoBehaviour {
    public enum Mode { Free, Grip, Carry }
    public Mode State {get;private set;}
    public float maxMass=14,maxEdge=1.35f,maxVolume=1.05f,reach=1.05f;
    readonly SupportedLoad load=new SupportedLoad();
    bool liftingStack;
    public float TotalMass=>body?load.Mass:0;
    public float Speed=>State==Mode.Carry?2.45f/(1+TotalMass*.085f):1.42f/(1+Mathf.Max(0,TotalMass-9)*.023f+Mathf.Max(0,TotalMass-body.mass)*.018f);
    public bool Busy=>State!=Mode.Free;
    public bool Lifting=>State==Mode.Carry&&lift<1;
    public string Status=>Time.time<until?notice:"";
    public string Target=>body?body.name+"  "+TotalMass.ToString("0.#")+" kg"+(load.Loaded?" incl. cargo":""):"";
    public bool Pulling=>pull>.5f;
    Rigidbody body;
    Collider selected,contact;
    Vector3 anchor,contactNormal;
    SphereCollider sphere;
    bool SurfaceGrip=>contact&&State==Mode.Grip;
    Vector3 Surface=>body.transform.TransformPoint(anchor);
    CartPlatform cart;
    Vector3 half,localCenter,axis,liftStart,lastCenter,lastPlayer;
    float lift,until,throttle,steer,sideStep,pull,gait,effort;
    Quaternion orientation;
    string notice;
    readonly Collider[] overlaps=new Collider[64];
    void Message(string msg){notice=msg;until=Time.time+1.45f;}
    static Vector3 Flat(Vector3 v)=>Vector3.ProjectOnPlane(v,Vector3.up);
    Vector3 Normal=>SurfaceGrip?Flat(body.rotation*contactNormal).normalized:Flat(body.rotation*axis).normalized;
    Vector3 Center=>body.position+body.rotation*localCenter;
    float Extent(Vector3 dir,Quaternion rotation){
        var d=Quaternion.Inverse(rotation)*dir;
        if(sphere)return half.x;
        return Mathf.Abs(d.x)*half.x+Mathf.Abs(d.y)*half.y+Mathf.Abs(d.z)*half.z;
    }
    float Depth=>Extent(Normal,body.rotation);
    float Vertical=>Extent(Vector3.up,body.rotation);
    bool Handle=>cart&&axis.z<-.7f;
    float ContactDepth=>Handle?.525f:Depth;
    float Height=>cart?(Handle?.966f:.26f):Mathf.Clamp(Vertical*2-.083f,.28f,1.27f);
    float DeckInset=>cart?.17f:0;
    Vector3 Error=>Flat((SurfaceGrip?Surface:Center+Normal*ContactDepth)+Normal*Mathf.Lerp(.53f,.45f,pull)-transform.position);
    public Rigidbody Find(Vector3 forward){
        var origin=transform.position+Vector3.up*.53f;
        float best=reach;
        Rigidbody result=null;selected=null;
        var floor=ScoutContact.Floor(transform,out _);
        foreach(var c in Physics.OverlapSphere(origin,reach,~0,QueryTriggerInteraction.Ignore)){
            var rb=c.attachedRigidbody;
            if(!rb||rb==floor||rb.isKinematic||(rb.GetComponent<Joint>()&&!rb.GetComponent<HingeJoint>())||(rb.GetComponent<HandDoor>()&&!rb.GetComponent<HingeJoint>())||rb.transform.IsChildOf(transform))continue;
            var delta=c.ClosestPoint(origin)-origin;
            if((!rb.GetComponent<Collider>()||rb.GetComponent<HingeJoint>())&&!rb.GetComponent<CartPlatform>()){
                if(!c.Raycast(new Ray(origin,forward),out var face,reach))continue;
                delta=face.point-origin;
            }
            if(Vector3.Dot(Flat(rb.worldCenterOfMass-origin).normalized,forward)<.52f)continue;
            if(Physics.Raycast(origin,delta.normalized,out var hit,delta.magnitude+.01f,~0,QueryTriggerInteraction.Ignore)&&hit.rigidbody!=rb)continue;
            float score=delta.magnitude;
            var platform=rb.GetComponent<CartPlatform>();
            if(platform&&c==platform.deck)score-=.14f;
            if(platform&&rb.transform.InverseTransformPoint(origin).z<-.5f)score-=.38f;
            if(score<best){best=score;result=rb;selected=c;}
        }
        return result;
    }
    public void Cycle(Vector3 forward){
        until=0;
        if(State==Mode.Carry){Release();return;}
        if(State==Mode.Free){
            body=Find(forward);
            if(!body){Message("Face a nearby movable prop");return;}
            load.Measure(body);
            cart=body.GetComponent<CartPlatform>();
            var box=body.GetComponent<BoxCollider>();
            var scale=body.transform.lossyScale;
            sphere=body.GetComponent<SphereCollider>();contact=null;
            if(sphere){
                half=Vector3.one*sphere.bounds.extents.x;
                localCenter=Vector3.Scale(sphere.center,scale);
            }else if(!box||body.GetComponent<HingeJoint>()){
                contact=selected;
                var origin=transform.position+Vector3.up*.53f;
                if(!contact.Raycast(new Ray(origin,forward),out var face,reach)){body=null;return;}
                anchor=body.transform.InverseTransformPoint(face.point);
                contactNormal=Quaternion.Inverse(body.rotation)*face.normal;
                var bounds=new Bounds();bool first=true;
                foreach(var shape in body.GetComponentsInChildren<Collider>()){
                    if(shape.isTrigger||!shape.enabled||shape.attachedRigidbody!=body)continue;
                    var rect=shape as BoxCollider;
                    for(int k=0;k<8;k++){
                        var signs=new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1);
                        var corner=rect?shape.transform.TransformPoint(rect.center+Vector3.Scale(rect.size*.5f,signs)):
                            shape.bounds.center+Vector3.Scale(shape.bounds.extents,signs);
                        var point=Quaternion.Inverse(body.rotation)*(corner-body.position);
                        if(first){bounds=new Bounds(point,Vector3.zero);first=false;}else bounds.Encapsulate(point);
                    }
                }
                half=bounds.extents;localCenter=bounds.center;
            }else{
            half=cart?new Vector3(.35f,.5f,.57f):Vector3.Scale(box.size*.5f,scale);
            localCenter=cart?Vector3.up*.5f:Vector3.Scale(box.center,scale);
            }
            var local=Quaternion.Inverse(body.rotation)*Flat(transform.position-Center);
            float best=-1;
            for(int j=0;j<3;j++){
                float score=Mathf.Abs(local[j])/half[j];
                if(score>best){axis=Vector3.zero;axis[j]=Mathf.Sign(local[j]);best=score;}
            }
            if(contact)axis=contactNormal;
            if(sphere)axis=Quaternion.Inverse(body.rotation)*Flat(transform.position-Center).normalized;
            if(Normal.sqrMagnitude<.9f){body=null;return;}
            throttle=steer=sideStep=pull=gait=effort=0;
            lastPlayer=transform.position;
            State=Mode.Grip;
            return;
        }
        if(!body){Release();return;}
        if(body.GetComponent<Joint>()){Message("Attached to a joint  /  G release");return;}
        load.Measure(body);
        if(TotalMass>maxMass){
            Message("Too heavy  "+TotalMass.ToString("0.#")+" / "+maxMass+" kg");return;
        }
        if(half.x*half.y*half.z*8>maxVolume||Mathf.Max(half.x,half.y,half.z)*2>maxEdge){
            Message("Too heavy or large  /  G release");return;
        }
        liftingStack=load.Loaded;
        if(Error.magnitude>.18f){Message("Wait for grip");return;}
        orientation=body.rotation;
        liftStart=Center;
        var above=Overhead(transform.position);
        var high=new Vector3(liftStart.x,above.y,liftStart.z);
        if(!ClearPath(liftStart,high)||!ClearPath(high,above)){Message("No overhead clearance");return;}
        body.velocity=body.angularVelocity=Vector3.zero;
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        body.isKinematic=true;
        lift=0;lastCenter=liftStart;State=Mode.Carry;
    }
    Vector3 Overhead(Vector3 p)=>p+Vector3.up*(1.91f+Vertical-DeckInset);
    bool ClearPath(Vector3 a,Vector3 b){
        int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.055f));
        for(int i=1;i<=steps;i++){
            var pos=Vector3.Lerp(a,b,(float)i/steps);
            int n=sphere?Physics.OverlapSphereNonAlloc(pos,half.x*.99f,overlaps,~0,QueryTriggerInteraction.Ignore):Physics.OverlapBoxNonAlloc(pos,half*.994f,overlaps,orientation,~0,QueryTriggerInteraction.Ignore);
            if(n==overlaps.Length)return false;
            for(int j=0;j<n;j++)
                if(!load.Contains(overlaps[j].attachedRigidbody)&&!overlaps[j].transform.IsChildOf(transform))return false;
            foreach(var shape in load.Cargo){
                if(!shape||!shape.enabled)continue;
                var cargoBounds=shape.bounds;
                int count=Physics.OverlapBoxNonAlloc(cargoBounds.center+pos-Center,cargoBounds.extents*.985f,overlaps,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
                if(count==overlaps.Length)return false;
                for(int j=0;j<count;j++)
                    if(!load.Contains(overlaps[j].attachedRigidbody)&&!overlaps[j].transform.IsChildOf(transform))return false;
            }
        }
        return true;
    }
    public bool CanHop=>State==Mode.Carry&&!Lifting&&TotalMass<=6.5f;
    public bool Headroom(float rise)=>State!=Mode.Carry||ClearPath(lastCenter,lastCenter+Vector3.up*rise);
    float charge=-1;
    float Power=>Mathf.PingPong(Mathf.Max(0,charge-.24f)*1.25f,1);
    public void Prepare(){charge=0;}
    public void Aim(float dt,bool held,Vector3 forward){
        if(charge<0||State!=Mode.Carry)return;
        if(held){charge+=dt;return;}
        if(charge<.24f||Lifting){Release();return;}
        var item=body;
        float power=Power;float thrownMass=TotalMass;
        transform.rotation=Quaternion.LookRotation(forward);
        Release();
        var impulse=(forward+Vector3.up*.45f).normalized*Mathf.Lerp(1.4f,11,power)*Mathf.Sqrt(6/Mathf.Max(6,thrownMass));
        item.velocity=GetComponent<CharacterController>().velocity+impulse;
        item.angularVelocity=(transform.right+Random.insideUnitSphere*.85f)*Mathf.Lerp(.6f,6,power);
        item.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
    }
    public void CancelCarry(){
        charge=-1;
        if(State!=Mode.Carry){Release();return;}
        int n=sphere?Physics.OverlapSphereNonAlloc(liftStart,half.x*.97f,overlaps,~0,QueryTriggerInteraction.Ignore):Physics.OverlapBoxNonAlloc(liftStart,half*.97f,overlaps,orientation,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(overlaps[i].attachedRigidbody!=body){
            Message("Return space blocked");return;
        }
        body.position=liftStart-orientation*localCenter;body.rotation=orientation;
        body.isKinematic=false;body.velocity=body.angularVelocity=Vector3.zero;
        State=Mode.Free;body=null;cart=null;
    }
    void OnGUI(){
        if(charge<.24f||Lifting)return;
        float x=Screen.width*.5f-150,y=Screen.height*.71f;
        GUI.Box(new Rect(x-10,y-29,320,62),"Throw  "+Mathf.RoundToInt(Power*100)+"%     G  Return");
        var old=GUI.color;
        GUI.color=Color.Lerp(Color.cyan,Color.yellow,Power);
        GUI.DrawTexture(new Rect(x,y,300*Power,14),Texture2D.whiteTexture);
        GUI.color=Color.white;GUI.DrawTexture(new Rect(x+300*Power-2,y-5,4,24),Texture2D.whiteTexture);GUI.color=old;
    }
    void Drop(){
        var ahead=transform.forward;
        float radius=Extent(ahead,orientation);
        var destination=lastCenter+ahead*(radius+.49f);
        // Always let go, even in a corner or part way through the lift.
        var free=lastCenter;
        if(!Lifting)for(int i=1;i<=24;i++){
            var next=Vector3.Lerp(lastCenter,destination,i/24f);
            if(!ClearPath(free,next))break;
            free=next;
        }
        body.rotation=orientation;body.position=free-orientation*localCenter;
        body.isKinematic=false;
        body.velocity=Vector3.down*.35f;
    }
    public void Release(bool force=false){
        charge=-1;if(!Busy)return;
        if(body){
            if(State==Mode.Carry)Drop();
            body.WakeUp();
        }
        State=Mode.Free;body=null;cart=null;until=0;
    }
    void OnDisable(){Release(true);}
    // Grip accepts local steering and throttle. Carry accepts world-space movement.
    public Vector3 Travel(Vector3 desired,float dt,float lateral=0){
        if(!body){Release(true);return Vector3.zero;}
        if(State==Mode.Carry){
            if(Lifting)return Vector3.zero;
            var delta=desired*Speed*dt;
            if(ClearPath(lastCenter,Overhead(transform.position+delta)))return delta;
            Message("Load blocked");return Vector3.zero;
        }
        if(sphere)axis=Quaternion.Inverse(body.rotation)*Flat(transform.position-Center).normalized;
        if(Normal.sqrMagnitude<.5f){Release();return Vector3.zero;}
        transform.rotation=Quaternion.LookRotation(-Normal);
        if(Error.magnitude>1.4f||Mathf.Abs(Center.y-transform.position.y-Vertical)>.55f){Release();return Vector3.zero;}
        sideStep=Mathf.MoveTowards(sideStep,lateral,dt*5);
        throttle=Mathf.MoveTowards(throttle,desired.z,dt*5);
        // When backing up, the player is on the near side of the pivot.
        // Reverse the yaw demand so the rear travels toward the pressed key.
        float steerInput=desired.z<-.01f ? -desired.x : desired.x;
        steer=Mathf.MoveTowards(steer,steerInput,dt*5);
        pull=Mathf.MoveTowards(pull,throttle<-.05f?1:0,dt*3.5f);
        return Vector3.ClampMagnitude(Error,dt*2.65f);
    }
    void FixedUpdate(){Drive();}
    public void Drive(){
        if(!body||!Busy)return;
        load.Measure(body);
        if(State==Mode.Carry){
            if(TotalMass>maxMass){Release();Message("Overloaded");}
            return;
        }
        if(ScoutContact.Floor(transform,out _)==body){Release();return;}
        float coupling=1-Mathf.InverseLerp(.09f,.27f,Error.magnitude);
        // A/D steers around the prop. Q/E requests a separate, slower side step.
        float targetYaw=steer*Mathf.Lerp(1.03f,.75f,Mathf.Abs(throttle))*coupling;
        float turnForce=0;
        if(!SurfaceGrip&&!sphere){
            // A contact may resist turning. Never prescribe the angular velocity.
            float lever=Mathf.Max(.22f,Depth);
            float error=targetYaw-body.angularVelocity.y;
            float inertia=body.mass*(half.x*half.x+half.z*half.z)/3;
            float limit=ScoutContact.PushStrength*.55f;
            turnForce=Mathf.Clamp(error*inertia*35/lever,-limit,limit);
            body.AddTorque(Vector3.up*(turnForce*lever),ForceMode.Force);
        }
        var target=Vector3.ClampMagnitude(-Normal*throttle+transform.right*(sideStep*.6f),1)*Speed*coupling;
        var point=SurfaceGrip?contact.ClosestPoint(Surface+Vector3.up*.47f):body.worldCenterOfMass;
        var requested=(target-Flat(body.GetPointVelocity(point)))*(target.sqrMagnitude>.001f?11f:24f)*body.mass;
        float budget=Mathf.Sqrt(Mathf.Max(0,ScoutContact.PushStrength*ScoutContact.PushStrength-turnForce*turnForce));
        var force=Vector3.ClampMagnitude(requested,Mathf.Min(budget,body.mass*15f));
        if(SurfaceGrip){
            
            force+=transform.right*steer*85;
            body.AddForceAtPosition(ScoutContact.Limit(body,point,force,Speed,budget),point);
        }else body.AddForce(force,ForceMode.Force);
    }
    public float StepRise {get;private set;}
    public void Animate(ScoutRig rig,float wave,float dt){
        if(!body)return;
        bool carry=State==Mode.Carry;
        if(carry){
            // Limit lateral acceleration of loose cargo. The load stays fully dynamic.
            float phaseTime=liftingStack?(lift<.65f?1.55f/.65f:3.4f/.35f):1.05f;
            float next=Mathf.Min(1,lift+dt/phaseTime);
            if(lift<.65f&&next>.65f)next=.65f;
            var above=Overhead(transform.position);
            var high=new Vector3(liftStart.x,above.y,liftStart.z);
            var center=next<.65f?Vector3.Lerp(liftStart,high,Mathf.SmoothStep(0,1,next/.65f)):
                Vector3.Lerp(high,above,Mathf.SmoothStep(0,1,(next-.65f)/.35f));
            if(ClearPath(lastCenter,center)){
                lift=next;lastCenter=center;
                if(load.Loaded)body.MovePosition(center-orientation*localCenter);
                else body.position=center-orientation*localCenter;
            }else Message("Lift blocked  /  F drop");
        }
        float stand=carry?Mathf.SmoothStep(0,1,lift/.63f):0;
        float bend=Mathf.Clamp(.93f-Height,.065f,.435f);
        float lean=Mathf.Lerp(Mathf.Lerp(37,14,Mathf.InverseLerp(.6f,1.25f,Height)),7,pull);
        var movement=Flat(transform.position-lastPlayer);
        lastPlayer=transform.position;
        gait+=movement.magnitude*8.6f;
        effort=Mathf.Lerp(effort,Mathf.Clamp01(movement.magnitude/Mathf.Max(.001f,dt)),1-Mathf.Exp(-12*dt));
        float rise=0;
        if(carry&&!Lifting&&Physics.Raycast(transform.position+transform.forward*.38f+Vector3.up*.33f,Vector3.down,out var tread,.43f,~0,QueryTriggerInteraction.Ignore)&&tread.normal.y>.98f)
            rise=Mathf.Clamp(tread.point.y-transform.position.y,0,.26f);
        StepRise=Mathf.MoveTowards(StepRise,rise,dt*2.4f);
        rig.WalkGrip(Mathf.Lerp(bend,.025f,stand),gait,effort,Mathf.Lerp(lean,0,stand),carry?0:steer-sideStep,carry?0:pull,carry?StepRise:0);
        for(int side=-1;side<=1;side+=2){
            int arm=side>0?5:8;
            var palm=rig[arm+2].GetComponent<BoxCollider>();
            float extent=palm.center.y+palm.size.y*.5f;
            Vector3 front=Center+Normal*(ContactDepth+extent);
            front.y=Center.y-Vertical+Height;
            float scoop=carry?Mathf.SmoothStep(0,1,(lift-.12f)/.31f):0;
            Vector3 underside=Center-Vector3.up*(Vertical+extent-DeckInset)+Normal*(Depth-.04f)*(1-Mathf.SmoothStep(0,1,(lift-.66f)/.34f));
            var corner=front;corner.y=underside.y;
            var wrist=Vector3.Lerp(Vector3.Lerp(front,corner,Mathf.Min(1,scoop*1.5f)),underside,Mathf.Max(0,3*scoop-2))
                +transform.right*(side*.195f);
            if(SurfaceGrip)wrist=contact.ClosestPoint(Surface+Vector3.up*.47f+transform.right*(side*.195f))+Normal*extent;
            rig.Reach(arm,wrist,transform.right*(side*.6f)-Vector3.up-transform.forward*.4f);
            var hand=rig[arm+2];
            hand.rotation=Quaternion.FromToRotation(hand.up,Vector3.Slerp(-Normal,Vector3.up,scoop))*hand.rotation;
        }
    }
}
