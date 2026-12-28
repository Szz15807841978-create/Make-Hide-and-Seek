using UnityEngine;
using UnityEditor;
using System.Linq;
public static class TraversalSetup {
    public static void Fit(GameObject player){
        if(!player.GetComponent<ScoutClimb>())player.AddComponent<ScoutClimb>();
        var cart=GameObject.Find("Cart");
        if(cart&&!cart.GetComponent<CartPlatform>()){
            var platform=cart.AddComponent<CartPlatform>();
            var deck=cart.GetComponent<BoxCollider>();
            deck.center=new Vector3(0,.221f,0);
            deck.size=new Vector3(.7f,.104f,1.14f);
            platform.deck=deck;
            var material=new PhysicMaterial("DeckGrip"){staticFriction=1.1f,dynamicFriction=.95f,frictionCombine=PhysicMaterialCombine.Maximum,bounciness=0};
            const string path="Assets/DeckGrip.physicMaterial";
            if(!AssetDatabase.LoadAssetAtPath<PhysicMaterial>(path))AssetDatabase.CreateAsset(material,path);
            deck.sharedMaterial=AssetDatabase.LoadAssetAtPath<PhysicMaterial>(path);
            foreach(var r in cart.GetComponentsInChildren<MeshRenderer>()){
                if(r.name=="tea")continue;
                var shape=r.gameObject.AddComponent<BoxCollider>();
                var bounds=r.GetComponent<MeshFilter>().sharedMesh.bounds;
                shape.center=bounds.center;shape.size=bounds.size;
            }
            var rb=cart.GetComponent<Rigidbody>();

            rb.angularDrag=5;
        }
        if(cart)cart.GetComponent<Rigidbody>().constraints=RigidbodyConstraints.None;
        if(!GameObject.Find("Traversal Course")){
            var group=new GameObject("Traversal Course");
            var model=Object.FindObjectsOfType<Rigidbody>().Single(r=>r.name=="Crate");
            void Block(string name,float x,float z,float bottom,float w,float h,float d){
                var g=Object.Instantiate(model.gameObject,group.transform);
                g.name=name;Object.DestroyImmediate(g.GetComponent<Rigidbody>());
                var box=g.GetComponent<BoxCollider>();
                g.transform.localScale=new Vector3(w/box.size.x,h/box.size.y,d/box.size.z);
                g.transform.position=new Vector3(x,bottom+h*.5f,z)-g.transform.TransformVector(box.center);
            }
            Block("Tunnel left",-4.5f,2,0,.85f,.72f,2);
            Block("Tunnel right",-2.5f,2,0,.85f,.72f,2);
            Block("Tunnel roof",-3.5f,2,.72f,2.85f,.72f,2);
            Block("Run wall",0,6,0,3,2.48f,1.6f);
            Block("Landing",2.4f,6,0,1.8f,1.48f,1.6f);
            Block("Step",4,6,0,1.4f,.69f,1.6f);
            Block("Low passage",-4,5,1.54f,2.6f,.63f,1.6f);
            Block("Post",-5.05f,5,0,.5f,1.54f,1.6f);
            Block("Post right",-2.95f,5,0,.5f,1.54f,1.6f);
        }
        BuildCourse();
        PhysicsYard.Build();
        BenchSetup.Build();
        CoursePalette.Apply();
        HandLabSetup.Fit(player);
        HandLabSetup.AttachFrames();
        if(!GameObject.Find("Kick sample")){
            var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name="Kick sample";ball.transform.position=new Vector3(-1.6f,.23f,-2);
            ball.transform.localScale=Vector3.one*.42f;
            ball.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/LabGold.mat");
            var lightBody=ball.AddComponent<Rigidbody>();lightBody.mass=.65f;
            lightBody.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        }
        const string slidePath="Assets/WarehouseSlide.physicMaterial";
        var slide=AssetDatabase.LoadAssetAtPath<PhysicMaterial>(slidePath);
        if(!slide){
            slide=new PhysicMaterial("WarehouseSlide"){dynamicFriction=.055f,staticFriction=.065f,frictionCombine=PhysicMaterialCombine.Minimum};
            AssetDatabase.CreateAsset(slide,slidePath);
        }
        foreach(var item in Object.FindObjectsOfType<Rigidbody>()){
            if(item.name=="Hide chest")item.transform.Find("Floor").GetComponent<BoxCollider>().sharedMaterial=slide;
            if(item.name=="Crate"||item.name=="Tall Crate")item.GetComponent<BoxCollider>().sharedMaterial=slide;
            if(item.name=="Cart")foreach(var part in item.GetComponentsInChildren<BoxCollider>())
                if(item.transform.InverseTransformPoint(part.transform.TransformPoint(part.center)).y<.17f)part.sharedMaterial=slide;
        }
        if(!GameObject.Find("Training lanes")){
            foreach(var t in Object.FindObjectsOfType<Transform>().Where(t=>!t.parent&&
                (t.name=="Steel"||t.name=="Ochre"||(t.name=="Crate"&&!t.GetComponent<Rigidbody>()))).ToArray())
                Object.DestroyImmediate(t.gameObject);
            var lanes=new GameObject("Training lanes").transform;
            foreach(var b in Object.FindObjectsOfType<Rigidbody>()){
                if(b.name=="Crate"||b.name=="Cart"||b.name=="Tall Crate")b.transform.position+=Vector3.back*4;
                if(b.name=="Kick sample")b.transform.position=new Vector3(-2,.23f,-4);
            }
            player.transform.position=new Vector3(0,.04f,-6);
            foreach(Transform t in GameObject.Find("Traversal Course").transform)
                if(t.name.StartsWith("Crawl "))t.position+=new Vector3(11,0,21);
            void Stripe(float x,float z,float w,float d,string mat){
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name="Lane";g.transform.SetParent(lanes);
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.position=new Vector3(x,.003f,z);g.transform.localScale=new Vector3(w,.004f,d);
                g.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/"+mat+".mat");
            }
            foreach(int side in new[]{-1,1}){
                string mat=side>0?"LabDoors":"LabGold";
                Stripe(0,side*.13f,35.7f,.16f,mat);
                for(int j=0;j<2;j++)Stripe(-9+j*16,side*9,.08f,16,mat);
                for(int j=1;j<=16;j++)Stripe(7.3f,side*j,j%5==0?1:.48f,.07f,mat);
                var sign=new GameObject(side>0?"01  MOVEMENT":"02  INTERACTION");
                sign.transform.SetParent(lanes);
                sign.transform.position=new Vector3(0,3,side*17.82f);
                sign.transform.rotation=Quaternion.Euler(0,side>0?0:180,0);
                var text=sign.AddComponent<TextMesh>();text.text=sign.name;text.anchor=TextAnchor.MiddleCenter;
                text.fontSize=96;text.characterSize=.07f;text.color=side>0?Color.cyan:Color.yellow;
            }
        }
        foreach(var label in GameObject.Find("Training lanes").GetComponentsInChildren<TextMesh>()){
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;
            label.characterSize=.1f;
        }
        if(!GameObject.Find("Balance plank")){
            var source=Object.FindObjectsOfType<Rigidbody>().Single(r=>r.name=="Crate");
            float top=source.GetComponent<BoxCollider>().bounds.size.y;
            foreach(int s in new[]{-1,1}){
                var stand=Object.Instantiate(source,new Vector3(-6+s*1.8f,.012f,-6.5f),Quaternion.identity);
                stand.name=s<0?"Load stand A":"Load stand B";
            }
            var board=GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name="Balance plank";
            board.transform.localScale=new Vector3(5f,.12f,1.1f);
            board.transform.position=new Vector3(-6,top+.085f,-6.5f);
            var wood=new Material(Shader.Find("Standard"));
            wood.color=new Color(.73f,.45f,.20f);
            AssetDatabase.CreateAsset(wood,"Assets/PlankWood.mat");
            board.GetComponent<Renderer>().sharedMaterial=wood;
            var rb=board.AddComponent<Rigidbody>();rb.mass=8;rb.solverIterations=20;
        }
        GameObject.Find("Balance plank").transform.localScale=new Vector3(5f,.12f,1.1f);
        if(!GameObject.Find("Stack sample A")){
            var source=Object.FindObjectsOfType<Rigidbody>().Single(r=>r.name=="Crate");
            for(int i=0;i<2;i++){
                var sample=Object.Instantiate(source,new Vector3(4+1.5f*i,.025f,-7),Quaternion.identity);
                sample.name=i==0?"Stack sample A":"Stack sample B";
            }
        }
        BenchSetup.ConfigurePairs();
        FreightCourse.Build(player);
        BallSetup.Build();
        if(!GameObject.Find("Tall Crate")){
            var source=Object.FindObjectsOfType<Rigidbody>().Single(r=>r.name=="Crate");
            var tall=Object.Instantiate(source);
            tall.name="Tall Crate";tall.mass=28;
            tall.transform.localScale=new Vector3(1.08f,1.75f/.754f,1.42f);
            tall.transform.position=new Vector3(4.25f,.018f,1.6f);
        }
    }
    static void BuildCourse(){
        var course=GameObject.Find("Traversal Course").transform;
        if(course.Find("East bridge"))return;
        foreach(var b in Object.FindObjectsOfType<BoxCollider>()){
            if(b.name!="Concrete"||b.transform.parent)continue;
            var t=b.transform;var p=t.position;
            if(p.y<0)t.localScale=new Vector3(36,.2f,36);
            else{
                bool x=Mathf.Abs(p.x)>5;
                t.position=new Vector3(x?Mathf.Sign(p.x)*18:0,2,x?0:Mathf.Sign(p.z)*18);
                t.localScale=x?new Vector3(.2f,4,36):new Vector3(36,4,.2f);
            }
        }
        void Block(string name,float x,float z,float bottom,float w,float h,float d){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;
            g.transform.SetParent(course);g.transform.position=new Vector3(x,bottom+h*.5f,z);
            g.transform.localScale=new Vector3(w,h,d);
        }
        foreach(var old in course.GetComponentsInChildren<BoxCollider>()){
            var b=old.bounds;
            Block(old.name,b.center.x,b.center.z,b.min.y,b.size.x,b.size.y,b.size.z);
            Object.DestroyImmediate(old.gameObject);
        }
        Block("East bridge",12,0,1.85f,6,.22f,2.6f);
        Block("East pier A",9.4f,0,0,.8f,1.85f,2.6f);
        Block("East pier B",14.6f,0,0,.8f,1.85f,2.6f);
        Block("Thin ledge",12,6,1.3f,4,.12f,1.5f);
        Block("West run wall",-12,3,0,6,2.52f,2);
        Block("West return",-14,5.1f,0,2,1.64f,2.2f);
        Block("West step",-14,7,0,2,.83f,1.6f);
        Block("Crawl roof",0,-9,.77f,6,.24f,6);
        Block("Crawl west",-2.85f,-9,0,.3f,.77f,6);
        Block("Crawl corner",-.9f,-9,0,3.6f,.77f,.3f);
        Block("Crawl east",2.85f,-7.5f,0,.3f,.77f,3);
        for(int i=0;i<5;i++)Block("North terrace "+i,-6+3*i,13,0,3,.47f*(i+1),3);
    }
}

