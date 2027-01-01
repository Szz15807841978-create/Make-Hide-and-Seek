using UnityEngine;

public class RungLadder : MonoBehaviour {
    public float height=3,spacing=.3f;
    public bool Active {get; private set;}
    float path,entry;
    Vector3 start;
    const float climbSpeed=1.04f, crossingTime=.62f;
    // Path is measured in climb-equivalent metres, so reversing across the lip is continuous.
    const float cross=climbSpeed*crossingTime;
    const float approachZ=-.4f, landingZ=.68f;
    static float Ramp(float value,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,value));
    public bool Near(Vector3 world){
        var p=transform.InverseTransformPoint(world);
        return Mathf.Abs(p.x)<.56f&&((Mathf.Abs(p.y)<.24f&&p.z<0&&p.z>-1.32f)||
            (Mathf.Abs(p.y-height)<.22f&&p.z>.17f&&p.z<1.24f));
    }
    public bool Mount(CharacterController cc){
        if(!Near(cc.transform.position))return false;
        start=cc.transform.position;
        path=transform.InverseTransformPoint(start).y>height*.5f?height+cross:0;
        Active=true;entry=0;return true;
    }
    public void Detach(){Active=false;}
    public void Step(CharacterController cc,ScoutRig rig,ScoutLocomotion locomotion,float input,float dt){
        var t=cc.transform;
        entry=Mathf.Min(1,entry+dt*4);
        if(entry>=1)path=Mathf.Clamp(path+input*dt*climbSpeed,0,height+cross);
        float y=Mathf.Min(path,height);
        float over=Mathf.Clamp01((path-height)/cross);
        bool finish=entry>=1&&path>=height+cross-.0001f&&input>0;
        float top=Ramp(y,height-.45f,height);
        float lift=.115f*top*(1-Ramp(over,.3f,.83f));
        // Ease into the crossing, keeping forward speed through the handoff to walking.
        float travel=over*over*(2-over);
        var local=new Vector3(0,y+.035f+lift,Mathf.Lerp(approachZ,landingZ,travel));
        var goal=Vector3.Lerp(start,transform.TransformPoint(local),Mathf.SmoothStep(0,1,entry));
        t.rotation=Quaternion.RotateTowards(t.rotation,transform.rotation,dt*720);
        var step=cc.stepOffset;cc.stepOffset=0;
        cc.Move(goal-t.position);cc.stepOffset=step;
        if(Vector3.Distance(goal,t.position)>.14f){Detach();return;}
        if(entry>=1&&path<=0&&input<0){Detach();return;}
        // Make a real downward contact before handing gravity back to ScoutMotion.
        if(finish)cc.Move(Vector3.down*(cc.skinWidth+.045f));
        float brace=entry*top*(1-Ramp(over,.48f,.97f));
        rig[0].position-=t.up*(.28f*brace);
        rig.Offset(1,12*entry*(1-Ramp(over,.46f,.94f))+16*brace);
        rig.Offset(3,-14*brace);
        for(int side=-1;side<=1;side+=2){
            bool lead=side>0;
            int arm=lead?5:8,leg=lead?11:14;
            var lateral=t.right*(side*.48f);
            var grip=RungTarget(side,true,y);
            var rail=transform.TransformPoint(new Vector3(side*.44f,height+.66f,-.065f));
            float release=lead?Ramp(over,.16f,.61f):Ramp(over,.28f,.72f);
            var wrist=Vector3.Lerp(rig[arm+2].position,Vector3.Lerp(grip,rail,top),entry*(1-release));
            rig.Reach(arm,wrist,lateral-t.up-t.forward);

            // Keep one boot planted in ladder space while the other clears the lip.
            float swing=lead?Ramp(over,0,.48f):Ramp(over,.48f,.93f);
            var takeoff=RungTarget(side,false,y)+t.up*(.07f*top);
            var plant=transform.TransformPoint(new Vector3(side*.12f,height+.13f,lead?.365f:.74f));
            var target=Vector3.Lerp(takeoff,plant,swing)+t.up*(.13f*4*swing*(1-swing));
            var ankle=rig[leg+2];
            var flat=ankle.rotation;
            rig.Reach(leg,Vector3.Lerp(ankle.position,target,entry),lateral+t.forward);
            ankle.rotation=Quaternion.Slerp(ankle.rotation,flat,top*entry);
        }
        locomotion.BlendLadderExit(rig,Ramp(over,.71f,1));
        if(finish)Detach();
    }
    Vector3 RungTarget(int side,bool hand,float y){
        float offset=(side>0)==hand?0:1;
        float phase=(y/spacing+offset)*.5f;
        float reach=Ramp(Mathf.Repeat(phase,1),.45f,1);
        float rung=(Mathf.Floor(phase)*2-offset+reach*2+(hand?5:1))*spacing;
        float level=Mathf.Clamp(rung,.3f,height);
        return transform.TransformPoint(new Vector3(side*(hand?.29f:.18f),level+(hand?0:.09f),
            -(hand?.105f:.15f)-.10f*Mathf.Sin(Mathf.PI*reach)));
    }
}
