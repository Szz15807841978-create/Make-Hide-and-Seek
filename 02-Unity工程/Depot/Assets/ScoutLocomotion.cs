using UnityEngine;
public sealed class ScoutLocomotion:MonoBehaviour {
    [System.Serializable] public class Track {public float length; public Quaternion[] keys;}
    public Track[] tracks;
    public int stance {get;private set;}
    public bool Transition=>elapsed<duration;
    public bool Low=>stance!=0||Transition;
    float duration,elapsed,oldFocus;
    int prior;
    readonly Quaternion[] from=new Quaternion[17];
    float DesiredFocus=>stance==2?.34f:stance==1?.83f:1.08f;
    float Blend=>Transition?Mathf.SmoothStep(0,1,elapsed/duration):1;
    public float Focus=>Mathf.Lerp(oldFocus,DesiredFocus,Blend);
    public string Hint=>Time.time<blocked?"Not enough room":stance==2?"Prone   Ctrl stand   X hands":stance==1?"Crouch   Ctrl prone   X hands":"F grip   X hands   Ctrl stance   Shift run   F4 view";
    CharacterController motor;
    ScoutPose pose;
    float blocked,clock,standHeight,step;
    Vector3 original;
    int current=-1;
    readonly Quaternion[] smooth=new Quaternion[17];
    void Awake(){
        motor=GetComponent<CharacterController>();pose=GetComponent<ScoutPose>();
        standHeight=motor.height;step=motor.stepOffset;original=motor.center;
    }
    bool Fits(Vector3 p,Quaternion q,int mode){
        float h=mode==2?.63f:mode==1?1.42f:standHeight;
        foreach(var c in Physics.OverlapBox(p+Vector3.up*(h*.5f+.015f),new Vector3(.245f,h*.5f-.012f,mode==2?1.01f:.25f),q,~0,QueryTriggerInteraction.Ignore))
            if(!c.transform.IsChildOf(transform))return false;
        return true;
    }
    float standTime;
    public void PressUp(float dt){
        if(standTime<=0||stance==0)return;
        standTime-=dt;
        if(Fits(transform.position,transform.rotation,0)){Change(0);return;}
        var origin=transform.position+Vector3.up*(motor.height-.23f);
        if(Physics.SphereCast(origin,.21f,Vector3.up,out var hit,standHeight-motor.height+.05f,~0,QueryTriggerInteraction.Ignore)){
            var rb=hit.rigidbody;
            if(rb&&!rb.isKinematic&&hit.normal.y<-.4f&&rb.GetPointVelocity(hit.point).y<2.6f)
                rb.AddForceAtPosition(Vector3.up*Mathf.Min(125,rb.mass*23)*dt,hit.point,ForceMode.Impulse);
        }
    }
    void FixedUpdate(){PressUp(Time.fixedDeltaTime);}
    public bool Change(int next,bool force=false){
        if(Transition&&!force)return false;
        if(!force&&!Fits(transform.position,transform.rotation,next)){if(next==0)standTime=.65f;blocked=Time.time+1;return false;}
        standTime=0;prior=stance;oldFocus=Focus;
        for(int j=0;j<17;j++)from[j]=current<0?pose.Rig[j].localRotation:smooth[j];

        duration=force?0:prior==2&&next==0?.72f:next==2?.62f:.34f;
        elapsed=0;stance=next;turn=0;blocked=0;current=-1;
        motor.stepOffset=next!=0?.08f:step;
        motor.height=stance==2?.63f:stance==1?1.42f:standHeight;
        motor.center=next!=0?Vector3.up*motor.height*.5f:original;
        return true;
    }
    float turn;
    public Vector3 Crawl(Vector3 delta,Quaternion heading,float dt=.02f){
        if(Transition)return Vector3.zero;
        if(stance!=2)return delta;
        float yaw=Mathf.DeltaAngle(transform.eulerAngles.y,heading.eulerAngles.y);
        float stepYaw=Mathf.Clamp(yaw,-112*dt,112*dt);
        var next=Quaternion.AngleAxis(stepYaw,Vector3.up)*transform.rotation;
        bool free=Fits(transform.position,next,2);
        if(free)transform.rotation=next;
        turn=Mathf.MoveTowards(turn,free?Mathf.Clamp(stepYaw/Mathf.Max(.001f,95*dt),-1,1):0,dt*7);
        var travel=transform.forward*Vector3.Dot(delta,heading*Vector3.forward);
        return Fits(transform.position+travel,transform.rotation,2)?travel:Vector3.zero;
    }
    float lastY,landingEase;
    // Seed the ordinary pose filter with what is actually shown on the last ladder frame.
    public void BlendLadderExit(ScoutRig rig,float amount){
        landingEase=amount;
        if(amount<=0)return;
        var idle=tracks[0].keys;
        for(int j=0;j<smooth.Length;j++){
            smooth[j]=Quaternion.Slerp(rig[j].localRotation,idle[j],amount);
            rig[j].localRotation=smooth[j];
        }
        current=0;clock=0;
        lastY=StandingOffset(rig)*amount;
        rig[0].position+=Vector3.up*lastY;
    }
    float StandingOffset(ScoutRig rig){
        float foot=Mathf.Min(rig[13].position.y,rig[16].position.y);
        return Mathf.Clamp(transform.position.y+.115f-foot,stance==1?-.62f:-.22f,.08f);
    }
    public void Play(ScoutRig rig,bool airborne,bool running,float speed,float dt,float forward=1){
        elapsed+=dt;
        bool moving=speed>.05f;
        bool rising=Transition&&prior==2&&stance==0;
        int index=rising?8:stance==2?(forward<-.04f?7:6):stance==1?(moving?5:2):airborne?4:!moving?0:running?3:1;
        bool snap=current<0;
        if(current!=index){current=index;clock=0;}
        Track track=tracks[index];
        clock+=dt*(stance==2?Mathf.Clamp01(speed*1.55f+Mathf.Abs(turn)*.68f):1)/(index==4?.62f:Mathf.Max(.1f,track.length));
        int n=track.keys.Length/17;
        float key=rising?Mathf.Min(.59f,elapsed/duration*.8f)*(n-1):index==4?Mathf.Min(clock*n,n-1):Mathf.Repeat(clock,1)*n;
        int a=(int)key,b=(a+1)%n;
        // Ease the sprint lean over the first few frames without delaying input or foot motion.
        float follow=1-Mathf.Exp(-24*dt);
        float torso=index==3?1-Mathf.Exp(-Mathf.Lerp(24,5,landingEase)*dt):follow;
        landingEase=Mathf.Max(0,landingEase-dt/.08f);
        float amount=rising?Mathf.SmoothStep(0,1,elapsed/.19f):Blend;
        for(int j=0;j<17;j++){
            var rot=Quaternion.Slerp(track.keys[a*17+j],track.keys[b*17+j],key-a);
            if(rising)rot=Quaternion.Slerp(rot,tracks[0].keys[j],Mathf.SmoothStep(0,1,(elapsed/duration-.49f)/.44f));
            smooth[j]=snap?rot:Quaternion.Slerp(smooth[j],rot,j<5?torso:follow);
            rig[j].localRotation=amount>=1?smooth[j]:Quaternion.Slerp(from[j],smooth[j],amount);
        }
        if(stance==2){
            float angle=turn*Blend;
            rig[1].rotation=Quaternion.AngleAxis(11*angle,Vector3.up)*rig[1].rotation;
            rig[3].rotation=Quaternion.AngleAxis(9*angle,Vector3.up)*rig[3].rotation;
            for(int k=0;k<2;k++){
                int arm=5+3*k,leg=11+3*k;
                float side=k==0?1:-1;
                rig[arm].rotation=Quaternion.AngleAxis(angle*(9+side*4),Vector3.up)*rig[arm].rotation;
                rig[leg].rotation=Quaternion.AngleAxis(-angle*(10-side*3),Vector3.up)*rig[leg].rotation;
            }
        }
        float y=StandingOffset(rig);
        if(index>=6||Transition){
            float floor=float.PositiveInfinity;
            foreach(var box in pose.parts){
                var t=box.transform;var half=box.size*.5f;
                float bottom=t.TransformPoint(box.center).y-Mathf.Abs(t.right.y)*half.x-Mathf.Abs(t.up.y)*half.y-Mathf.Abs(t.forward.y)*half.z;
                floor=Mathf.Min(floor,bottom);
            }
            y=transform.position.y-.012f-floor;
        }
        lastY=Mathf.Lerp(lastY,y,1-Mathf.Exp(-dt*32));
        rig[0].position+=Vector3.up*lastY;
    }
}
