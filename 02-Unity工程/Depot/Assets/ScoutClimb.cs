using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class ScoutClimb : MonoBehaviour {
    public enum Kind { StepUp, Waist, Head, High, Running }
    public Kind Style {get;private set;}
    public bool Active {get;private set;}
    public float Progress {get;private set;}
    public float maxHeight=2.28f;
    CharacterController motor;
    Transform support;
    Vector3 start,localLip,localNormal;
    float duration,height,landing;
    readonly float[] bend=new float[2],swing=new float[2];
    public bool HandsOnLedge {get;private set;}
    static float Ramp(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static Vector3 Up=>Vector3.up;
    void Awake(){motor=GetComponent<CharacterController>();}
    readonly Collider[] clearance=new Collider[24];
    bool Room(Vector3 p){
        float r=motor.radius-.012f;
        int count=Physics.OverlapCapsuleNonAlloc(p+Up*(r+.035f),p+Up*(motor.height-r+.02f),r,clearance,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)if(!clearance[i].transform.IsChildOf(transform))return false;
        return count<clearance.Length;
    }
    float window,runMemory,launchY;
    bool launchedRunning;
    public bool Request(Vector3 direction,bool advancing,bool jump,bool running,bool grounded,float dt){
        runMemory=Mathf.Max(0,runMemory-dt);
        if(running&&advancing&&Vector3.ProjectOnPlane(motor.velocity,Up).magnitude>2.5f)runMemory=.36f;
        if(grounded){
            window=jump?.75f:0;
            launchY=transform.position.y;
            launchedRunning=running||runMemory>0;
            // A planted low step is the only automatic traversal on takeoff.
            if(jump&&advancing&&Begin(direction,false,0,false,true)){window=0;return true;}
            return false;
        }
        window-=dt;
        if(window<=0||!jump)return false;
        float gained=Mathf.Max(0,transform.position.y-launchY);
        if(!Begin(direction,launchedRunning,gained,true))return false;
        window=0;return true;
    }
    readonly Collider[] nearby=new Collider[64];
    public bool Begin(Vector3 forward,bool sprint=false,float climbed=0,bool airborne=false,bool stepOnly=false){
        if(Active)return false;
        float limit=(sprint?2.68f:maxHeight)-climbed;
        start=transform.position;
        forward=Vector3.ProjectOnPlane(forward,Up).normalized;
        float range=sprint?1.48f:.91f;
        int count=Physics.OverlapBoxNonAlloc(start+Up*limit*.5f+forward*range*.5f,
            new Vector3(.24f,limit*.5f+.1f,range*.5f),nearby,Quaternion.LookRotation(forward),~0,QueryTriggerInteraction.Ignore);
        float best=float.PositiveInfinity;
        RaycastHit surface=default;
        Vector3 edge=default,normal=default;
        for(int i=0;i<count;i++){
            var c=nearby[i];
            if(c.transform.IsChildOf(transform))continue;
            var b=c.bounds;
            float y=Mathf.Min(start.y+limit,b.max.y-Mathf.Min(.018f,b.extents.y*.5f));
            if(y<start.y+.18f)continue;
            var ray=new Ray(new Vector3(start.x,y,start.z),forward);
            if(!c.Raycast(ray,out var face,range)||face.distance>=best||Mathf.Abs(face.normal.y)>.4f||Vector3.Dot(-face.normal,forward)<.32f)continue;
            var outward=Vector3.ProjectOnPlane(face.normal,Up).normalized;
            Vector3 probe=face.point-outward*.055f;
            probe.y=start.y+limit+.1f;
            if(!c.Raycast(new Ray(probe,-Up),out var top,limit)||top.normal.y<.87f)continue;
            var lip=top.point+outward*.055f;
            float h=lip.y-start.y;
            // Low steps require a planted foot at takeoff.
            float waist=GetComponent<ScoutPose>().Rig[1].position.y-start.y;
            if(stepOnly&&h>=waist)continue;
            if(h<waist&&(airborne||climbed>.01f||face.distance>.72f)){
                if(!airborne||h+climbed<waist||h<.45f)continue;
            }
            if(h<.26f||h>limit||!ValidLedge(lip,outward,h))continue;
            best=face.distance;surface=top;edge=lip;normal=outward;
        }
        if(!surface.collider)return false;
        return Attach(surface,edge,normal,sprint,climbed);
    }
    bool Supported(Vector3 p){
        return Physics.Raycast(p+Up*.085f,-Up,out var hit,.17f,~0,QueryTriggerInteraction.Ignore)&&hit.normal.y>.87f;
    }
    bool ValidLedge(Vector3 lip,Vector3 outward,float h){
        // An open rim may have a lower floor on its far side.
        if(!Supported(lip-outward*.35f)){
            var inside=lip-outward*.48f;
            if(!Physics.Raycast(inside+Up*.08f,-Up,out var floor,2.15f,~0,QueryTriggerInteraction.Ignore)
                ||floor.normal.y<.87f||!Room(floor.point+Up*.035f))return false;
        }
        if(h>=GetComponent<ScoutPose>().Rig[1].position.y-start.y){
            var side=Vector3.Cross(Up,outward)*.18f;
            if(!Supported(lip-outward*.065f+side)||!Supported(lip-outward*.065f-side))return false;
        }
        for(int i=0;i<=6;i++)if(!Room(lip+Up*.16f+outward*Mathf.Lerp(.37f,-.35f,i/6f)))return false;
        return true;
    }
    bool Attach(RaycastHit top,Vector3 lip,Vector3 outward,bool sprint,float climbed){
        landing=Supported(lip-outward*.35f)?.35f:.48f;
        height=lip.y-start.y;
        float waist=GetComponent<ScoutPose>().Rig[1].position.y-start.y;
        Style=height<waist?Kind.StepUp:height<1.16f?Kind.Waist:height<1.84f?Kind.Head:Kind.High;
        if(climbed>0&&Style==Kind.StepUp)Style=Kind.Waist;
        if(sprint&&height+climbed>1.65f)Style=Kind.Running;
        support=top.collider.transform;
        localLip=support.InverseTransformPoint(lip);
        localNormal=support.InverseTransformDirection(outward);
        duration=Style==Kind.Running?1.63f:Style==Kind.StepUp?.58f+height*.54f:.57f+height*.39f+(Style==Kind.High?.26f:0);
        swing[0]=swing[1]=bend[0]=bend[1]=0;
        HandsOnLedge=false;
        Active=true;Progress=0;
        return true;
    }
    public void Cancel(){Active=false;HandsOnLedge=false;window=runMemory=0;}
    public void Step(ScoutRig rig,float dt){
        if(!Active||!support){Cancel();return;}
        float t=Progress=Mathf.Min(1,Progress+dt/duration);
        var lip=support.TransformPoint(localLip);
        var outDir=support.TransformDirection(localNormal);
        if(outDir.y>.15f||outDir.y<-.15f){Cancel();return;}
        transform.rotation=Quaternion.LookRotation(-outDir,Up);
        if(!Room(lip-outDir*landing+Up*.04f)){Cancel();return;}
        bool step=Style==Kind.StepUp,low=Style==Kind.Waist,high=Style==Kind.High||Style==Kind.Running;
        float grip=step?.26f:low?.19f:high?.32f:.22f;
        float jump=high?Mathf.Max(.24f,height-1.66f):0;
        float reach=Ramp(t,0,grip);
        float hoist=Ramp(t,step?.29f:grip,.73f);
        float over=Ramp(t,.685f,.96f);
        Vector3 wall=lip+outDir*(step?.31f:.355f);
        Vector3 goal=Vector3.Lerp(start,wall,reach)-outDir*(((step?.31f:.355f)+landing)*over);
        float spring=step?Mathf.Max(0,height-.55f)*Ramp(t,.19f,.43f):jump*Ramp(t,Style==Kind.Running?.025f:.09f,grip);
        goal.y=start.y+spring+(lip.y-start.y-spring+.078f)*hoist-.048f*over;
        if(!step)goal.y+=.115f*Ramp(t,.55f,.69f)*(1-Ramp(t,.96f,1));
        motor.Move(goal-transform.position);
        if(Vector3.Distance(goal,transform.position)>.15f){Cancel();return;}

        float tuck=Ramp(t,grip*.6f,.58f)*(1-Ramp(t,.72f,1));
        float prep=high?.17f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.16f)):0;
        float crouch=step?.075f*Ramp(t,0,.18f)*(1-Ramp(t,.18f,.42f))+.12f*tuck:
            prep+tuck*(low?.30f:.36f)+(low?.18f*reach*(1-hoist):0);
        float lean=step?19*reach*(1-Ramp(t,.59f,.98f)):(low?34:12)*reach*(1-hoist)+tuck*42;
        rig[0].position-=Up*crouch;
        rig.Offset(1,lean);
        rig.Offset(3,-lean*.52f);
        float plant=step?0:reach*(1-Ramp(t,.59f,.85f));
        HandsOnLedge=plant>.95f;
        for(int side=-1;side<=1;side+=2){
            int arm=side>0?5:8,leg=side>0?11:14;
            var lateral=transform.right*side;
            if(step){
                // Arms counterbalance the stride without reaching for a grip.
                float balance=Mathf.Sin(t*Mathf.PI);
                rig.Offset(arm,side*26*Mathf.Sin(t*Mathf.PI*2)-lean,-side*9*balance);
                rig.Offset(arm+1,-30*balance);
            }else{
                var hold=lip+lateral*.19f+outDir*.06f+Up*.08f;
                var wrist=Vector3.Lerp(rig[arm+2].position,hold,plant);
                rig.Reach(arm,wrist,lateral*.66f-Up-outDir*.35f);
                var hand=rig[arm+2];
                hand.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(hand.up,-outDir),plant)*hand.rotation;
            }
            // Move the lead boot above the edge before it travels forward.
            float rise=side>0?Ramp(t,step?.045f:grip,step?.38f:.60f):Ramp(t,.47f,.77f);
            float cross=side>0?Ramp(t,step?.26f:.51f,step?.48f:.71f):Ramp(t,.71f,.94f);
            var ankle=rig[leg+2];
            var neutral=ankle.position+Up*crouch;
            float sole=neutral.y-transform.position.y+.025f;
            var target=lip+outDir*Mathf.Lerp(.22f,side>0?-.13f:-.22f,cross);
            float floor=start.y-.025f;
            float lift=side>0?.105f:.145f;
            target.y=Mathf.Lerp(floor,lip.y,rise)+sole+lift*4*rise*(1-rise);
            if(!step){
                // Keep the boots below the pelvis during the pull-up. Never fold through the hip.
                float brace=neutral.y+(side>0?.18f:.065f)*rise;
                target.y=Mathf.Lerp(brace,lip.y+sole,Ramp(t,side>0?.52f:.66f,side>0?.73f:.84f));
            }
            float weight=Ramp(t,0,.19f)*(1-Ramp(t,side>0?.81f:.88f,1));
            SolveKnee(rig,leg,Vector3.Lerp(neutral,target,weight),t,dt);
        }
        if(t>=1)Cancel();
    }

    // A knee is a hinge. Solve in the body's sagittal plane with one bend
    // direction, so a high ankle target cannot flip the projected pole.
    void SolveKnee(ScoutRig rig,int leg,Vector3 target,float t,float dt){
        int i=leg==11?0:1;
        var hip=rig[leg];var knee=rig[leg+1];var ankle=rig[leg+2];
        float a=Vector3.Distance(hip.position,knee.position), b=Vector3.Distance(knee.position,ankle.position);
        var delta=target-hip.position;
        float forward=Vector3.Dot(delta,transform.forward);
        float down=Mathf.Max(.045f,-delta.y);
        float flex=Mathf.Acos(Mathf.Clamp((down*down+forward*forward-a*a-b*b)/(2*a*b),-1,1));
        flex=Mathf.Min(flex,136*Mathf.Deg2Rad);
        float thigh=Mathf.Atan2(forward,down)+Mathf.Atan2(b*Mathf.Sin(flex),a+b*Mathf.Cos(flex));
        float settle=Ramp(t,0,.1f)*(1-Ramp(t,.76f,.985f));
        float rate=1-Mathf.Exp(-31*dt);
        float upper=Mathf.Clamp(thigh*Mathf.Rad2Deg,-28,125)*settle;
        float lower=flex*Mathf.Rad2Deg*settle;
        swing[i]=Mathf.MoveTowards(swing[i],Mathf.Lerp(swing[i],upper,rate),dt*435);
        bend[i]=Mathf.MoveTowards(bend[i],Mathf.Lerp(bend[i],lower,rate),dt*460);
        // Reserve enough time for the last degrees of extension. Multiplying a
        // filtered angle by a second fade would add a second angular velocity.
        float remaining=duration*(1-t);
        swing[i]=Mathf.Clamp(swing[i],-remaining*435,remaining*435);
        bend[i]=Mathf.Min(bend[i],remaining*460);
        var flat=ankle.rotation;
        rig.Offset(leg,-swing[i]);
        rig.Offset(leg+1,bend[i]);
        ankle.rotation=flat;
    }
}
