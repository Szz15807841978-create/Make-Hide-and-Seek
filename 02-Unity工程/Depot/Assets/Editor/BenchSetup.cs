using UnityEngine;
using UnityEditor;

public static class BenchSetup {
    const string folder="Assets/SurfaceLab/";
    static PhysicMaterial Surface(string name,float grip,float slide,float bounce){
        var path=folder+name+".physicMaterial";
        var m=AssetDatabase.LoadAssetAtPath<PhysicMaterial>(path);
        if(m)return m;
        m=new PhysicMaterial(name){staticFriction=grip,dynamicFriction=slide,bounciness=bounce,
            frictionCombine=PhysicMaterialCombine.Minimum,bounceCombine=PhysicMaterialCombine.Maximum};
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static Material ColorOf(string name,string hex){
        var path=folder+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat)return mat;
        mat=new Material(Shader.Find("Standard"));
        ColorUtility.TryParseHtmlString("#"+hex,out var color);mat.color=color;
        AssetDatabase.CreateAsset(mat,path);return mat;
    }
    static void Label(Transform parent,string words,Vector3 pos,float size){
        var t=new GameObject(words).AddComponent<TextMesh>();
        t.transform.SetParent(parent,false);t.transform.localPosition=pos;t.transform.localRotation=Quaternion.Euler(90,0,0);
        t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.GetComponent<MeshRenderer>().sharedMaterial=t.font.material;
        t.text=words;t.characterSize=size;t.fontSize=64;t.anchor=TextAnchor.MiddleCenter;
    }
    public static void Build(){
        if(GameObject.Find("Surface Lab"))return;
        if(!AssetDatabase.IsValidFolder("Assets/SurfaceLab"))AssetDatabase.CreateFolder("Assets","SurfaceLab");
        var lab=new GameObject("Surface Lab").AddComponent<MaterialBench>();
        lab.transform.position=new Vector3(-13,0,-5.6f);
        lab.panels=new Rigidbody[6];lab.reference=Surface("Reference",1,1,0);
        lab.probeColor=ColorOf("Probe","FFF2CB");
        string[] names={"Ice","Wood","Grip","Foam","Cork","Spring"};
        string[] colors={"429FC8","AE642E","244055","66528C","B8484C","E8821B"};
        float[] slide={.025f,.28f,.82f,.4f,.4f,.4f};
        float[] grip={.045f,.39f,.96f,.5f,.5f,.5f};
        float[] bounce={.06f,.06f,.06f,.02f,.42f,.86f};
        for(int i=0;i<6;i++){
            var name=names[i];
            var g=new GameObject(name+" panel");g.transform.SetParent(lab.transform,false);
            g.transform.localPosition=new Vector3((i-2.5f)*1.28f+(i<3?-.15f:.15f),.072f,0);
            var size=new Vector3(1.12f,.14f,3.5f);
            var box=g.AddComponent<BoxCollider>();box.size=size;
            box.sharedMaterial=Surface(name,grip[i],slide[i],bounce[i]);
            var view=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(view.GetComponent<Collider>());
            view.name="Finish";view.transform.SetParent(g.transform,false);view.transform.localScale=size;
            view.GetComponent<Renderer>().sharedMaterial=ColorOf(name,colors[i]);
            var rb=lab.panels[i]=g.AddComponent<Rigidbody>();rb.mass=8;rb.isKinematic=true;
            Label(g.transform,(i+1)+"  "+name.ToUpper(),new Vector3(0,.074f,-1.58f),.026f);
            Label(g.transform,(i<3?"F ":"B ")+(i<3?slide[i]:bounce[i]).ToString("0.000"),new Vector3(0,.074f,1.56f),.024f);
            for(int j=0;j<=10;j++){
                var tick=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(tick.GetComponent<Collider>());
                tick.name="Scale";tick.transform.SetParent(g.transform,false);
                tick.transform.localPosition=new Vector3(-.44f,.072f,-1.25f+j*.25f);
                tick.transform.localScale=new Vector3(j%2==0?.16f:.08f,.003f,.017f);
                tick.GetComponent<Renderer>().sharedMaterial=lab.probeColor;
            }
        }
        Label(lab.transform,"01   /   FRICTION",new Vector3(-2.06f,.015f,-2.12f),.048f);
        Label(lab.transform,"02   /   BOUNCE",new Vector3(2.06f,.015f,-2.12f),.048f);
    }
    // Preserve the original floor resistance as a product of both surfaces.
    public static void ConfigurePairs(){
        if(AssetDatabase.LoadAssetAtPath<PhysicMaterial>(folder+"WarehouseFloor.physicMaterial"))return;
        var ground=Surface("WarehouseFloor",.1f,.1f,0);
        foreach(var c in Object.FindObjectsOfType<BoxCollider>())
            if(c.name=="Concrete"&&c.transform.position.y<0)c.sharedMaterial=ground;
        void SetPair(PhysicMaterial m,float grip,float slide){
            if(!m)return;
            m.staticFriction=grip;m.dynamicFriction=slide;
            m.frictionCombine=PhysicMaterialCombine.Multiply;
            EditorUtility.SetDirty(m);
        }
        foreach(var id in AssetDatabase.FindAssets("t:PhysicMaterial",new[]{"Assets/SurfaceLab"})){
            var m=AssetDatabase.LoadAssetAtPath<PhysicMaterial>(AssetDatabase.GUIDToAssetPath(id));
            SetPair(m,m.staticFriction,m.dynamicFriction);
        }
        void Stock(string file,float grip,float slide){
            SetPair(AssetDatabase.LoadAssetAtPath<PhysicMaterial>("Assets/"+file+".physicMaterial"),grip,slide);
        }
        Stock("WarehouseSlide",.65f,.55f);
        Stock("SupportFeet",.88f,.78f);
        Stock("LidFinish",.16f,.14f);
        Stock("DeckGrip",1.65f,1.55f);
    }
    public static void Test(){
        var lab=Object.FindObjectOfType<MaterialBench>();
        foreach(bool drop in new[]{false,true}){
            lab.Run(drop);var values=new float[6];
            for(int j=0;j<55;j++){
                Physics.Simulate(.02f);
                for(int i=0;i<6;i++){
                    var rb=lab.probes[i];
                    if(drop&&j>28)values[i]=Mathf.Max(values[i],rb.position.y-.282f);
                    if(!drop)values[i]=Mathf.Max(values[i],rb.position.z-lab.panels[i].position.z+1.28f);
                }
            }
            Debug.Log("SURFACE "+drop+" "+string.Join(", ",values));
            if(drop?!(values[3]<values[4]&&values[4]<values[5]):!(values[0]>values[1]&&values[1]>values[2]))
                throw new System.Exception("Surface comparison");
        }
        lab.Clear();
    }
}


