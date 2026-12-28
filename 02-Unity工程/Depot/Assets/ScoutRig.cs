using UnityEngine;

// Indices follow PoseSetup.names. The FBX has positive X on its L side.
public sealed class ScoutRig {
    readonly Transform root;
    readonly Transform[] bone;
    readonly Quaternion[] bind, frame;
    readonly Vector3 hips;
    public Transform this[int i] => bone[i];
    public ScoutRig(Transform root, BoxCollider[] parts) {
        this.root=root;
        bone=new Transform[parts.Length];
        bind=new Quaternion[parts.Length];
        frame=new Quaternion[parts.Length];
        for(int i=0;i<parts.Length;i++){
            bone[i]=parts[i].transform;
            bind[i]=bone[i].localRotation;
            frame[i]=Quaternion.Inverse(root.rotation)*bone[i].rotation;
        }
        hips=bone[0].localPosition;
    }
    public void Reset() {
        bone[0].localPosition=hips;
        for(int i=0;i<bone.Length;i++)bone[i].localRotation=bind[i];
    }
    public void Offset(int i, float pitch,float roll=0) {
        var t=bone[i];
        t.rotation=root.rotation*Quaternion.Euler(pitch,0,roll)*Quaternion.Inverse(root.rotation)*t.rotation;
    }
    public static int Chain(int i)=>i<5?-1:5+3*((i-5)/3);
    // Clamp the rotation in the character's neutral axes, not the FBX import axes.
    public void Limit(int i) {
        Quaternion d=frame[i]*Quaternion.Inverse(bind[i])*bone[i].localRotation*Quaternion.Inverse(frame[i]);
        if(d.w<0)d=new Quaternion(-d.x,-d.y,-d.z,-d.w);
        d.ToAngleAxis(out float angle,out Vector3 axis);
        if(angle<.001f)return;
        Vector3 a=axis*angle, lo,hi;
        switch(i){
            case 0: lo=new Vector3(-75,-65,-55);hi=new Vector3(85,65,55);break;
            case 1: case 2: lo=new Vector3(-25,-40,-30);hi=new Vector3(55,40,30);break;
            case 3: case 4: lo=new Vector3(-35,-50,-30);hi=new Vector3(45,50,30);break;
            case 5: case 8: lo=new Vector3(-178,-95,-145);hi=new Vector3(65,95,145);break;
            case 6: case 9: lo=new Vector3(-150,-80,-12);hi=new Vector3(5,80,12);break;
            case 7: case 10: lo=new Vector3(-75,-40,-40);hi=-lo;break;
            case 11: case 14: lo=new Vector3(-130,-50,-55);hi=new Vector3(35,50,55);break;
            case 12: case 15: lo=new Vector3(-3,-12,-6);hi=new Vector3(145,12,6);break;
            default:lo=new Vector3(-45,-25,-20);hi=new Vector3(55,25,20);break;
        }
        a=Vector3.Min(hi,Vector3.Max(lo,a));
        bone[i].localRotation=bind[i]*Quaternion.Inverse(frame[i])*Quaternion.AngleAxis(a.magnitude,a.normalized)*frame[i];
    }
    // Analytic two-link solution. Limit flexion by restricting the reachable annulus.
    public void Reach(int i,Vector3 goal,Vector3 pole) {
        Transform a=bone[i],b=bone[i+1],c=bone[i+2];
        float l=(b.position-a.position).magnitude,m=(c.position-b.position).magnitude;
        Vector3 ray=goal-a.position;
        if(ray.sqrMagnitude<.000001f)return;
        float maxBend=(i<11?148:143)*Mathf.Deg2Rad;
        float dist=Mathf.Clamp(ray.magnitude,Mathf.Sqrt(l*l+m*m+2*l*m*Mathf.Cos(maxBend)),l+m-.0002f);
        Vector3 dir=ray.normalized;
        Vector3 bend=Vector3.ProjectOnPlane(pole,dir);
        if(bend.sqrMagnitude<.001f)bend=Vector3.ProjectOnPlane(root.right,dir);
        if(bend.sqrMagnitude<.001f)bend=Vector3.ProjectOnPlane(root.up,dir);
        float along=(dist*dist+l*l-m*m)/(2*dist);
        var elbow=dir*along+bend.normalized*Mathf.Sqrt(Mathf.Max(0,l*l-along*along));
        var end=a.position+dir*dist;
        a.rotation=Quaternion.FromToRotation(b.position-a.position,elbow)*a.rotation;
        b.rotation=Quaternion.FromToRotation(c.position-b.position,end-b.position)*b.rotation;
    }
    public void Drag(int i,Vector3 goal){
        int start=Chain(i);
        if(start<0)return;
        var offset=goal-bone[start].position;
        var dir=root.InverseTransformDirection(offset);
        if(start>=11){
            dir.z=Mathf.Max(dir.z,-.42f);
            dir.x=Mathf.Clamp(dir.x,-.55f,.55f);
            dir.y=Mathf.Min(dir.y,.04f);
        }else{
            dir.z=Mathf.Max(dir.z,-.38f);
            dir.x=start==5?Mathf.Max(-.38f,dir.x):Mathf.Min(.38f,dir.x);
        }
        Vector3 pole=start<11?new Vector3(start==5?.65f:-.65f,-1,-.55f):Vector3.forward;
        Reach(start,bone[start].position+root.TransformDirection(dir),root.TransformDirection(pole));
    }
    public void WalkGrip(float crouch,float phase,float amount,float lean,float turn,float reverse,float stair=0){
        var left=bone[13].position;
        var right=bone[16].position;
        bone[0].position-=Vector3.up*(crouch+.035f*amount*Mathf.Abs(Mathf.Sin(phase)));
        Offset(1,lean);
        Offset(3,-lean*.55f);
        float glance=reverse*(.8f+.2f*Mathf.Cos(phase*.4f));
        for(int j=2;j<=4;j++){
            float angle=j==2?12:j==3?36:44;
            bone[j].rotation=Quaternion.AngleAxis(angle*glance,root.up)*bone[j].rotation;
        }
        for(int i=11;i<=14;i+=3){
            float t=phase+(i==11?0:Mathf.PI);
            float swing=Mathf.Sin(t)*amount;
            var stride=root.forward*(.215f*(1-2*reverse))-root.right*(turn*.16f);
            var goal=(i==11?left:right)+stride*swing+Vector3.up*(.116f*amount*Mathf.Max(0,Mathf.Cos(t)));
            if(stair>0){
                float lift=Mathf.Max(0,Mathf.Cos(t))*amount;
                goal+=Vector3.up*stair*Mathf.Clamp01(lift*1.4f);
                goal+=root.forward*.075f*lift;
            }
            Reach(i,goal,root.forward+root.right*(i==11?.18f:-.18f));
            bone[i+2].rotation=root.rotation*frame[i+2];
        }
    }
}
