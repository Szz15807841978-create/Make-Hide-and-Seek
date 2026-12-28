using UnityEngine;
using UnityEditor;
using System.Linq;
public static class CrawlBake {
    public static ScoutLocomotion.Track Bake(string file,Transform[] bones){
        var path="Assets/Motions/Crawl/"+file+".fbx";
        var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
        var nodes=go.GetComponentsInChildren<Transform>(true);
        string[] names="Hips Spine Spine2 Neck Head RightArm RightForeArm RightHand LeftArm LeftForeArm LeftHand RightUpLeg RightLeg RightFoot LeftUpLeg LeftLeg LeftFoot".Split(' ');
        var src=names.Select(n=>nodes.First(t=>t.name.Split(':').Last()==n)).ToArray();
        var saved=bones.Select(t=>t.localRotation).ToArray();
        var track=new ScoutLocomotion.Track{length=clip.length,keys=new Quaternion[17*64]};
        try{
            for(int k=0;k<64;k++){
                clip.SampleAnimation(go,clip.length*k/(file=="Getting Up"?63f:64f));
                for(int j=0;j<17;j++)bones[j].localRotation=saved[j];
                Vector3 torso=src[3].position-src[0].position;
                var right=Vector3.ProjectOnPlane(src[11].position-src[14].position,Vector3.up).normalized;
                var facing=Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(right,Vector3.up)));
                if(k%16==0||k==63)Debug.Log("CRAWL "+file+" "+k+" torso "+(facing*torso.normalized));
                foreach(int i in new[]{0,1,2,3,5,6,8,9,11,12,14,15}){
                    var goal=facing*(src[i+1].position-src[i].position).normalized;
                    if(i==0)goal=facing*torso.normalized;
                    if(i==3)goal=Vector3.Slerp(goal,Vector3.up,.48f);
                    if(i==5||i==8)goal.x+=i==5?.095f:-.095f;
                    // Retain the source stride timing and lateral reach while keeping Scout low.
                    if(file!="Getting Up"){
                        if(i<=3){
                            goal.z=Mathf.Max(.6f,goal.z);
                            goal.x*=.45f;
                            goal.y=i==3?.24f:.038f;
                        }else{
                            float side=i==5||i==6||i==11||i==12?1:-1;
                            if(i==5||i==8){goal.x=side*Mathf.Max(.46f,Mathf.Abs(goal.x));goal.y=-.42f;}
                            if(i==6||i==9){goal.z=Mathf.Max(.32f,goal.z);goal.y=-.09f;}
                            if(i==11||i==14){goal.z=Mathf.Min(goal.z,-.42f);goal.y=-.24f;}
                            if(i==12||i==15){goal.z=Mathf.Min(goal.z,-.42f);goal.y=.10f;}
                        }
                    }
                    var t=bones[i];
                    t.rotation=Quaternion.FromToRotation(bones[i+1].position-t.position,goal)*t.rotation;
                }
                if(file!="Getting Up"){
                    foreach(int j in new[]{7,10})bones[j].rotation=Quaternion.FromToRotation(bones[j].up,Vector3.forward)*bones[j].rotation;
                    foreach(int j in new[]{13,16})bones[j].rotation=Quaternion.FromToRotation(bones[j].up,Vector3.back)*bones[j].rotation;
                }
                for(int j=0;j<17;j++)track.keys[17*k+j]=bones[j].localRotation;
            }
        }finally{for(int j=0;j<17;j++)bones[j].localRotation=saved[j];Object.DestroyImmediate(go);}
        return track;
    }
}

