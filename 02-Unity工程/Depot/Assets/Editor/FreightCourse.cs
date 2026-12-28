using UnityEditor;
using UnityEngine;
using System.Linq;

public static class FreightCourse {
    public static void Build(GameObject player){
        var baseFloor=Object.FindObjectsOfType<BoxCollider>().Single(c=>c.name=="Concrete"&&c.transform.position.y<0);
        baseFloor.transform.position=new Vector3(0,-.1f,0);baseFloor.transform.localScale=new Vector3(36,.2f,36);
        if(!GameObject.Find("Freight floor")){
            var extension=Object.Instantiate(baseFloor.gameObject);
            extension.name="Freight floor";extension.transform.position=new Vector3(-26,-.1f,0);
            extension.transform.localScale=new Vector3(16,.2f,36);
        }
        if(!GameObject.Find("Freight signs")){
            var signs=new GameObject("Freight signs").transform;
            void Mark(string caption,float x,float z,float size){
                var label=new GameObject(caption).AddComponent<TextMesh>();
                label.transform.SetParent(signs);label.transform.position=new Vector3(x,.014f,z);
                label.transform.rotation=Quaternion.Euler(90,0,0);
                label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.GetComponent<Renderer>().sharedMaterial=label.font.material;
                label.fontSize=80;label.characterSize=size;label.anchor=TextAnchor.MiddleCenter;label.text=caption;
            }
            Mark("<   FREIGHT",-16,-8.8f,.068f);
            Mark("01   RAMP",-29,-11,.06f);
            Mark("02   STAIRS",-23,-6.6f,.058f);
            Mark("03   LADDER",-26,1.9f,.052f);
            Mark("04   DROP   /   3 m",-26,16.8f,.085f);
        }
        if(GameObject.Find("Freight course"))return;
        foreach(var c in Object.FindObjectsOfType<BoxCollider>().Where(c=>c.name=="Concrete"&&!c.transform.parent)){
            var t=c.transform;var p=t.position;
            if(p.y<0)continue;
            else if(p.x< -17)t.position=new Vector3(-34,p.y,0);
            else if(Mathf.Abs(p.z)>17){t.position=new Vector3(-8,p.y,p.z);t.localScale=new Vector3(52,4,.2f);}
        }
        var root=new GameObject("Freight course").transform;
        GameObject Block(string name,Vector3 pos,Vector3 size,string mat="CoursePlatform",bool solid=true){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=name;g.transform.SetParent(root);g.transform.position=pos;g.transform.localScale=size;
            g.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/"+mat+".mat");
            if(!solid)Object.DestroyImmediate(g.GetComponent<BoxCollider>());
            return g;
        }
        Block("Dispatch deck",new Vector3(-26,1.5f,6.5f),new Vector3(12,3,5));
        for(int i=0;i<15;i++){
            float h=(i+1)*.2f,z=-3.2f+(i+.5f)*.48f;
            Block("Tread "+i,new Vector3(-23,h*.5f,z),new Vector3(2.6f,h,.48f));
            Block("Nosing",new Vector3(-23,h+.002f,z-.21f),new Vector3(2.57f,.004f,.048f),"LabGold",false);
        }
        var rotation=Quaternion.Euler(-Mathf.Atan(.25f)*Mathf.Rad2Deg,0,0);
        var ramp=Block("Freight ramp",new Vector3(-29,1.5f,-2)-rotation*Vector3.up*.12f,new Vector3(3,.24f,Mathf.Sqrt(153)));
        ramp.transform.rotation=rotation;
        ramp.GetComponent<BoxCollider>().sharedMaterial=AssetDatabase.LoadAssetAtPath<PhysicMaterial>("Assets/SurfaceLab/WarehouseFloor.physicMaterial");
        for(int side=-1;side<=1;side+=2){
            Block("Lane",new Vector3(-29+side*1.4f,1.5f,-2)+rotation*Vector3.up*.004f,new Vector3(.08f,.006f,12.34f),"LabDoors",false).transform.rotation=rotation;
            Block("Rail",new Vector3(-26+side*.49f,1.91f,3.8f),new Vector3(.09f,3.82f,.1f),"LabGold");
            Block("Guard",new Vector3(-26+side*5.92f,3.24f,6.5f),new Vector3(.12f,.48f,5),"LabDoors");
        }
        var ladder=new GameObject("Access ladder").AddComponent<RungLadder>();
        ladder.transform.SetParent(root);ladder.transform.position=new Vector3(-26,0,3.8f);
        player.GetComponent<ScoutMotion>().ladder=ladder;
        for(int i=1;i<=10;i++)Block("Rung "+i,new Vector3(-26,.3f*i,3.8f),new Vector3(.96f,.055f,.07f),"LabSlats").transform.SetParent(ladder.transform);
        for(int i=0;i<12;i++)Block("Drop line",new Vector3(-31.5f+i,3.005f,8.81f),new Vector3(.67f,.008f,.22f),"LabGold",false);
        for(int i=0;i<5;i++)Block("Distance",new Vector3(-26,.005f,10+i*1.5f),new Vector3(10,.007f,.05f),"LabDoors",false);
        var source=Object.FindObjectsOfType<Rigidbody>().Single(b=>b.name=="Crate");
        foreach(var pos in new[]{new Vector3(-23,.02f,-4.6f),new Vector3(-29,.02f,-9.3f),new Vector3(-26,3.02f,7)}){
            var cargo=Object.Instantiate(source,pos,Quaternion.identity,root);
            cargo.name=pos.y>2?"Drop cargo":pos.x<-25?"Ramp cargo":"Stair cargo";
        }
    }
}
