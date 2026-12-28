using UnityEditor;
using UnityEngine;
using System.Linq;
public static class HandLabSetup {
    static Material Paint(string key,string color){
        string path="Assets/"+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        m=new Material(Shader.Find("Standard"));
        ColorUtility.TryParseHtmlString("#"+color,out var c);m.color=c;
        m.SetFloat("_Glossiness",.24f);
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static GameObject Part(Transform parent,string name,Vector3 center,Vector3 size,Material m,bool solid=true){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=center;g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=m;
        if(!solid)Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static GameObject Node(Transform p,string name,Vector3 at){
        var g=new GameObject(name);g.transform.SetParent(p,false);g.transform.localPosition=at;return g;
    }
    static void Swing(GameObject g,float pivot,float min,float max){
        var rb=g.AddComponent<Rigidbody>();rb.mass=10;rb.useGravity=true;rb.angularDrag=5;
        rb.interpolation=RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        var h=g.AddComponent<HingeJoint>();h.axis=Vector3.up;
        h.anchor=Vector3.right*pivot+Vector3.forward*(min==0?.032f:0);h.autoConfigureConnectedAnchor=false;
        h.connectedAnchor=g.transform.TransformPoint(h.anchor);
        h.limits=new JointLimits{min=min,max=max,bounciness=0,contactDistance=1};h.useLimits=true;
        g.AddComponent<HandDoor>();
    }
    public static void AttachFrames(){
        var lab=GameObject.Find("Hand Lab").transform;
        if(!lab.Find("Hide chest")){
            var shell=Node(lab,"Hide chest",new Vector3(-2,.01f,-9));
            var paint=Paint("LabDoors","168E94");var trim=Paint("LabGold","F9B635");
            Part(shell.transform,"Floor",new Vector3(0,.05f,0),new Vector3(2.46f,.1f,1.72f),paint);
            foreach(int side in new[]{-1,1}){
                Part(shell.transform,"End",new Vector3(side*1.18f,.87f,0),new Vector3(.1f,1.54f,1.72f),paint);
                Part(shell.transform,"Wall",new Vector3(0,.87f,side*.81f),new Vector3(2.26f,1.54f,.1f),paint);
            }
            var box=shell.AddComponent<Rigidbody>();box.mass=42;
            var lid=Node(lab,"Loose lid",new Vector3(-2,1.715f,-9));
            Part(lid.transform,"Board",Vector3.zero,new Vector3(2.56f,.11f,1.82f),trim);
            foreach(int side in new[]{-1,1})
                Part(lid.transform,"Grip",new Vector3(0,.105f,side*.79f),new Vector3(.56f,.10f,.10f),paint);
            var cover=lid.AddComponent<Rigidbody>();cover.mass=4.5f;
            cover.interpolation=RigidbodyInterpolation.Interpolate;
            cover.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        }
        lab.Find("Hide chest").position=new Vector3(-2,.01f,-15.8f);
        lab.Find("Loose lid").position=new Vector3(-2,1.715f,-15.8f);
        const string lidPath="Assets/LidFinish.physicMaterial";
        var finish=AssetDatabase.LoadAssetAtPath<PhysicMaterial>(lidPath);
        if(!finish){
            finish=new PhysicMaterial("LidFinish"){staticFriction=.13f,dynamicFriction=.105f,frictionCombine=PhysicMaterialCombine.Minimum};
            AssetDatabase.CreateAsset(finish,lidPath);
        }
        lab.Find("Loose lid/Board").GetComponent<BoxCollider>().sharedMaterial=finish;
        const string basePath="Assets/SupportFeet.physicMaterial";
        var feet=AssetDatabase.LoadAssetAtPath<PhysicMaterial>(basePath);
        if(!feet){
            feet=new PhysicMaterial("SupportFeet"){staticFriction=.088f,dynamicFriction=.078f,frictionCombine=PhysicMaterialCombine.Minimum};
            AssetDatabase.CreateAsset(feet,basePath);
        }
        foreach(var joint in lab.GetComponentsInChildren<HingeJoint>()){
            var leaf=joint.GetComponent<Rigidbody>();
            leaf.useGravity=true;
            var parent=joint.name=="Fridge Door"?lab.Find("Locker"):lab.Find("Double doorway");
            var support=parent.GetComponent<Rigidbody>();
            if(!support){
                support=parent.gameObject.AddComponent<Rigidbody>();
                support.mass=parent.name=="Locker"?48:68;
                support.solverIterations=24;
                
                
            }
            var mount=parent.GetComponent<FixedJoint>();
            if(mount)Object.DestroyImmediate(mount);
            if(parent.name=="Double doorway"&&!parent.Find("Foot A")){
                foreach(int side in new[]{-1,1})
                    Part(parent,side<0?"Foot A":"Foot B",new Vector3(side*1.19f,.035f,0),new Vector3(.18f,.07f,1.04f),Paint("LabFrame","24364B"));
            }
            foreach(var c in parent.GetComponentsInChildren<BoxCollider>())
                if(c.attachedRigidbody==support)c.sharedMaterial=feet;
            joint.transform.SetParent(lab,true);
            joint.connectedBody=support;
            joint.autoConfigureConnectedAnchor=false;
            joint.connectedAnchor=parent.InverseTransformPoint(joint.transform.TransformPoint(joint.anchor));
        }
    }
    public static void Fit(GameObject player){
        if(!player.GetComponent<ScoutHands>())player.AddComponent<ScoutHands>();
        if(GameObject.Find("Hand Lab")){
            var group=GameObject.Find("Hand Lab").transform;
            group.position=new Vector3(0,0,-4.5f);
            foreach(var joint in group.GetComponentsInChildren<HingeJoint>())joint.connectedAnchor=joint.transform.TransformPoint(joint.anchor);

            foreach(var item in group.GetComponentsInChildren<HandDoor>())if(item.shutter)item.bottom=item.transform.position;
            var hinge=GameObject.Find("Fridge Door").GetComponent<HingeJoint>();
            hinge.anchor=new Vector3(.336f,0,.032f);
            hinge.connectedAnchor=hinge.transform.TransformPoint(hinge.anchor);
            return;
        }
        var lab=new GameObject("Hand Lab").transform;
        lab.position=new Vector3(0,0,-4.5f);
        var frame=Paint("LabFrame","24364B");var gold=Paint("LabGold","F9B635");
        var white=Paint("LabLiner","DCE5E3");var aqua=Paint("LabDoors","168E94");
        var gray=Paint("LabSlats","66869F");
        var fridge=GameObject.Find("Locker").transform;
        fridge.SetParent(lab,true);fridge.SetPositionAndRotation(new Vector3(-14,0,-13.5f),Quaternion.identity);
        Object.DestroyImmediate(fridge.GetComponent<BoxCollider>());
        var door=Node(fridge,"Fridge Door",new Vector3(0,1,.356f));
        foreach(var r in fridge.GetComponentsInChildren<MeshRenderer>()){
            if(r.name=="Door"||r.name=="Grip"||r.name.StartsWith("Vent"))r.transform.SetParent(door.transform,true);
            else r.enabled=false;
        }
        door.AddComponent<BoxCollider>().size=new Vector3(.668f,1.84f,.054f);
        var handle=door.transform.Find("Grip");
        if(handle)handle.gameObject.AddComponent<BoxCollider>();
        foreach(int side in new[]{-1,1}){
            Part(fridge,"Upright",new Vector3(side*.377f,1,0),new Vector3(.069f,2,.65f),gold);
            Part(fridge,"Cap",new Vector3(0,1+side*.968f,0),new Vector3(.7f,.064f,.65f),gold);
        }
        Part(fridge,"Back",new Vector3(0,1,-.308f),new Vector3(.7f,1.89f,.035f),white);
        for(int i=1;i<4;i++)Part(fridge,"Shelf",new Vector3(0,.47f*i,0),new Vector3(.68f,.028f,.56f),white);
        Swing(door,.336f,0,117);
        var pair=Node(lab,"Double doorway",new Vector3(-10,0,-9)).transform;
        var gate=Node(lab,"Shutter bay",new Vector3(-6,0,-9)).transform;
        foreach(int s in new[]{-1,1}){
            Part(pair,"Post",new Vector3(s*1.19f,1.27f,0),new Vector3(.14f,2.54f,.26f),frame);
            var leaf=Node(pair,s<0?"East leaf":"West leaf",new Vector3(s*.561f,1.25f,0));
            Part(leaf.transform,"Panel",Vector3.zero,new Vector3(1.084f,2.41f,.077f),aqua);
            foreach(int face in new[]{-1,1}){
                Part(leaf.transform,"Pull",new Vector3(-s*.404f,-.11f,.073f*face),new Vector3(.057f,.54f,.066f),gold);
                Part(leaf.transform,"Inlay",new Vector3(0,.48f,.04f*face),new Vector3(.79f,.54f,.006f),frame,false);
            }
            Swing(leaf,s*.55f,-103,103);
            Part(gate,"Rail",new Vector3(s*1.32f,1.35f,0),new Vector3(.15f,2.7f,.23f),frame);
        }
        Part(pair,"Lintel",new Vector3(0,2.57f,0),new Vector3(2.52f,.16f,.26f),frame);
        Part(gate,"Hood",new Vector3(0,2.68f,0),new Vector3(2.82f,.3f,.4f),frame);
        var curtain=Node(gate,"Roller curtain",Vector3.up*.008f);
        var shape=curtain.AddComponent<BoxCollider>();shape.size=new Vector3(2.46f,2.52f,.085f);shape.center=Vector3.up*1.26f;
        var slats=new Transform[18];
        for(int i=0;i<18;i++)slats[i]=Part(curtain.transform,"Slat",Vector3.up*(i*.14f+.07f),new Vector3(2.46f,.134f,.085f),i==0?gold:gray,false).transform;
        var rb=curtain.AddComponent<Rigidbody>();rb.useGravity=false;rb.mass=9;rb.drag=4;
        rb.constraints=RigidbodyConstraints.FreezeRotation|RigidbodyConstraints.FreezePositionX|RigidbodyConstraints.FreezePositionZ;
        rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        var panel=curtain.AddComponent<HandDoor>();panel.shutter=true;panel.slats=slats;panel.bottom=curtain.transform.position;
    }
}
