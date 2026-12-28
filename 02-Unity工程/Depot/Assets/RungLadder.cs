using UnityEngine;

public class RungLadder : MonoBehaviour {
    public float height=3,spacing=.3f;
    public bool Active {get; private set;}
    float path,entry;
    Vector3 start;
    const float cross=1.08f;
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
    public void Step(CharacterController cc,ScoutRig rig,float input,float dt){
        var t=cc.transform;
        entry=Mathf.Min(1,entry+dt*4);
        if(entry>=1)path=Mathf.Clamp(path+input*dt*1.04f,0,height+cross);
        float y=Mathf.Min(path,height);
        float over=Mathf.Clamp01((path-height)/cross);
        var local=new Vector3(0,y+.035f+.115f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(height-.35f,height,y))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.68f,1,over))),-.4f+over*cross);
        var goal=Vector3.Lerp(start,transform.TransformPoint(local),Mathf.SmoothStep(0,1,entry));
        t.rotation=Quaternion.RotateTowards(t.rotation,transform.rotation,dt*720);
        var step=cc.stepOffset;cc.stepOffset=0;
        cc.Move(goal-t.position);cc.stepOffset=step;
        if(Vector3.Distance(goal,t.position)>.14f){Detach();return;}
        if(entry>=1&&((path<=0&&input<0)||(path>=height+cross-.0001f&&input>0))){Detach();return;}
        float blend=entry*(1-Mathf.SmoothStep(0,1,over));
        rig.Offset(1,12*blend);
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<2;j++){
                bool hand=j==0;
                int limb=hand?(side>0?5:8):(side>0?11:14);
                float offset=(side>0)==hand?0:1;
                float phase=(y/spacing+offset)*.5f;
                float u=Mathf.Repeat(phase,1);
                float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1,u));
                float rung=(Mathf.Floor(phase)*2-offset+reach*2+(hand?5:1))*spacing;
                float level=Mathf.Clamp(rung,.3f,height);
                var target=transform.TransformPoint(new Vector3(side*(hand?.29f:.18f),level+(hand?0:.09f),
                    -(hand?.105f:.15f)-.10f*Mathf.Sin(Mathf.PI*reach)));
                var pole=t.right*side*.48f+(hand?-t.up-t.forward:t.forward);
                rig.Reach(limb,Vector3.Lerp(rig[limb+2].position,target,blend),pole);
            }
        }
    }
}

