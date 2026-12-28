using UnityEngine;
using System.Linq;
public static class InteractionCheck {
    static void Check(bool ok,string title){if(!ok)throw new System.Exception("Interaction check failed: "+title);}
    public static void Inspect(Transform root,string key){
        if(!System.Environment.GetCommandLineArgs().Contains("-poseScreens"))return;
        // All steps execute in one editor tick. Bake each snapshot to avoid a cached skinning frame.
        var skin=root.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh=new Mesh();skin.BakeMesh(mesh);
        var clone=new GameObject("Snapshot",typeof(MeshFilter),typeof(MeshRenderer));
        clone.transform.SetParent(skin.transform,false);
        clone.GetComponent<MeshFilter>().sharedMesh=mesh;
        clone.GetComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;
        skin.enabled=false;
        Debug.Log("SHOT "+key+" floor "+mesh.vertices.Min(v=>skin.transform.TransformPoint(v).y)+" highest "+mesh.vertices.Max(v=>skin.transform.TransformPoint(v).y));
        var cam=Camera.main;
        var rt=RenderTexture.GetTemporary(640,480,24);
        var previous=RenderTexture.active;
        var image=new Texture2D(640,480,TextureFormat.RGB24,false);
        cam.transform.position=root.position+new Vector3(root.position.x>3||key=="LoadedCart"?-3.25f:3.25f,1.68f,-.85f);
        cam.transform.LookAt(root.position+new Vector3(0,1.36f,.4f));
        if(key=="HandLab"){
            cam.transform.position=new Vector3(-10,2.2f,-6.4f);
            cam.transform.LookAt(new Vector3(-10,1.28f,-13.5f));
        }
        if(key=="Hands"){
            cam.transform.position=new Vector3(-14,1.55f,-12.59f);
            cam.transform.LookAt(new Vector3(-14,1.2f,-13.2f));
        }
        cam.targetTexture=rt;cam.Render();
        RenderTexture.active=rt;
        image.ReadPixels(new Rect(0,0,640,480),0,0);image.Apply();
        System.IO.File.WriteAllBytes("Logs/"+key+".png",image.EncodeToPNG());
        RenderTexture.active=previous;cam.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);Object.Destroy(image);
        skin.enabled=true;clone.SetActive(false);Object.Destroy(clone);Object.Destroy(mesh);
    }
    public static void Test(ScoutPose pose){
        var player=pose.transform;
        var cc=pose.GetComponent<CharacterController>();
        var motion=pose.GetComponent<ScoutMotion>();
        var act=pose.GetComponent<ScoutInteraction>();
        var rig=pose.Rig;
        var skin=pose.GetComponentInChildren<SkinnedMeshRenderer>();
        motion.ToggleView();
        Check(motion.FirstPerson&&skin.sharedMesh&&skin.sharedMesh==motion.firstPersonMesh,"FP mesh");
        motion.ToggleView();
        Check(!motion.FirstPerson&&skin.sharedMesh!=motion.firstPersonMesh,"TP mesh");
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position=player.position+Vector3.up+Vector3.back*2;
        Physics.SyncTransforms();
        float clearance=motion.Clearance(player.position+Vector3.up,Vector3.back,4);
        Check(clearance>1&&clearance<1.5f,"camera wall");
        wall.SetActive(false);
        pose.Begin();pose.selected=7;pose.ToggleIK();
        Vector3 before=rig[7].position;
        pose.MoveIK(Vector3.up*.12f+Vector3.forward*.18f);
        Check(Vector3.Distance(before,rig[7].position)>.1f,"hand IK");
        pose.ToggleIK();
        pose.Edit(Vector3.zero,Vector3.zero,-1);
        pose.selected=12;
        var neutral=rig[12].localRotation;
        pose.Edit(Vector3.zero,Vector3.left*60);
        Check(Quaternion.Angle(neutral,rig[12].localRotation)<8,"knee limit");
        pose.End(true);
        void Place(Vector3 at){
            cc.enabled=false;player.position=at;player.rotation=Quaternion.identity;cc.enabled=true;
            Physics.SyncTransforms();
        }
        void Step(Vector3 input,int count,float side=0){
            for(int i=0;i<count;i++){
                rig.Reset();
                cc.Move(act.Travel(input,.02f,side)+Vector3.down*.035f);
                act.Animate(rig,0,.02f);act.Drive();
                Physics.SyncTransforms();Physics.Simulate(.02f);
            }
        }
        void Settle(int n){Physics.SyncTransforms();for(int i=0;i<n;i++)Physics.Simulate(.02f);}
        var crate=Object.FindObjectsOfType<Rigidbody>().Single(b=>b.name=="Crate");
        var cart=GameObject.Find("Cart").GetComponent<Rigidbody>();
        var tall=GameObject.Find("Tall Crate").GetComponent<Rigidbody>();
        var deck=cart.GetComponent<CartPlatform>();
        Check(cart.GetComponentsInChildren<Collider>().Length==12,"cart geometry");
        Settle(24);
        var climb=player.GetComponent<ScoutClimb>();
        foreach(var target in new[]{crate.gameObject,tall.gameObject,GameObject.Find("East bridge")}){
            var b=target.GetComponent<BoxCollider>().bounds;
            Place(new Vector3(b.center.x,.025f,b.min.z-.54f));
            rig.Reset();
            if(target==crate.gameObject)Check(!climb.Begin(Vector3.forward,false,.1f,true),"no airborne foot step");
            Check(climb.Begin(Vector3.forward),"climb detection "+target.name);
            bool shot=false,gripped=false;
            bool stepping=target==crate.gameObject;
            Check((climb.Style==ScoutClimb.Kind.StepUp)==stepping,"waist classification");
            float maxKnee=0;
            var left=rig[12].localRotation;var right=rig[15].localRotation;
            for(int i=0;i<110&&climb.Active;i++){
                rig.Reset();climb.Step(rig,.02f);Settle(1);
                maxKnee=Mathf.Max(maxKnee,Quaternion.Angle(left,rig[12].localRotation),Quaternion.Angle(right,rig[15].localRotation));
                left=rig[12].localRotation;right=rig[15].localRotation;
                gripped|=climb.HandsOnLedge;
                if(stepping&&climb.Progress>.58f&&climb.Progress<.605f)Inspect(player,"StepPlant");
                if(!shot&&climb.Progress>(stepping?.46f:.39f)){Inspect(player,climb.Style+"Climb");shot=true;}
            }
            Debug.Log("KNEE peak per 20ms "+maxKnee+" hands "+gripped);
            Check(gripped!=stepping&&maxKnee<12,"hand use / knee speed");
            Debug.Log("TRIAL climb "+target.name+" "+climb.Style+" "+player.position+" progress "+climb.Progress);
            Check(climb.Progress>=1&&Mathf.Abs(player.position.y-b.max.y)<.08f,"landing "+target.name);
        }
        // Measure rear-view horizontal displacement for both input signs.
        var home=crate.position;var homeRotation=crate.rotation;
        foreach(int drive in new[]{-1,1})foreach(int key in new[]{-1,1}){
            crate.position=home;crate.rotation=homeRotation;
            crate.velocity=crate.angularVelocity=Vector3.zero;
            Place(new Vector3(home.x,.025f,home.z-1));
            Settle(3);
            act.Cycle(Vector3.forward);
            Debug.Log("GRIP "+act.Target+" "+act.Status+" start "+player.position+" prop "+crate.position);
            Check(act.State==ScoutInteraction.Mode.Grip&&act.Target.StartsWith("Crate"),"grip after reset");
            Step(Vector3.zero,20);
            var from=player.position;var facing=player.right;
            Step(new Vector3(key*.707f,0,drive*.707f),42);
            float rear=Vector3.Dot(player.position-from,facing);
            float course=Vector3.Dot(crate.position-home,facing);
            Debug.Log("STEER "+drive+" "+key+" rear "+rear+" course "+course);
            Check(key*(drive<0?rear:course)>.06f,"rear view steering");
            act.Release();
        }
        crate.position=home;crate.rotation=homeRotation;
        crate.velocity=crate.angularVelocity=Vector3.zero;
        Settle(3);
        foreach(var rb in new[]{tall,crate,cart}){
            var box=rb.GetComponent<BoxCollider>();
            var c=box.bounds;
            Place(new Vector3(c.center.x,.025f,c.min.z-.66f));
            var initial=rb.rotation;
            act.Cycle(Vector3.forward);
            Check(act.State==ScoutInteraction.Mode.Grip,"select "+rb.name);
            Step(Vector3.zero,22);
            float z=rb.position.z;
            Step(Vector3.forward,31);
            var foot=player.InverseTransformPoint(rig[13].position);
            Step(Vector3.forward,11);
            float stride=Vector3.Distance(foot,player.InverseTransformPoint(rig[13].position));
            Inspect(player,rb.name+"Push");
            Debug.Log("TRIAL "+rb.name+" push "+(rb.position.z-z)+" gait "+stride+" hand "+rig[7].position+" yaw "+rb.rotation.eulerAngles.y);
            Check(stride>.025f&&rb.position.z>z+.26f&&Quaternion.Angle(rb.rotation,initial)<2,"straight push "+rb.name);
            z=rb.position.z;
            Step(Vector3.back,55);
            Inspect(player,rb.name+"Pull");
            Debug.Log("TRIAL pull "+(rb.position.z-z)+" look "+Vector3.Angle(rig[4].forward,player.forward));
            Check(rb.position.z<z-.32f&&act.Pulling,"reverse");
            Step(Vector3.zero,24);
            var mass=rb.mass;
            rb.mass=40;act.Cycle(Vector3.forward);rb.mass=mass;
            Check(act.State==ScoutInteraction.Mode.Grip,"overweight");
            if(rb==tall){
                act.Cycle(Vector3.forward);Check(act.State==ScoutInteraction.Mode.Grip,"oversize");
                Step(new Vector3(.7f,0,.7f),45);
                Debug.Log("TRIAL turn "+Quaternion.Angle(rb.rotation,initial));
                Check(Quaternion.Angle(rb.rotation,initial)>8,"turn");act.Release();continue;
            }
            wall.transform.position=player.position+Vector3.up*2.2f;
            wall.SetActive(true);Physics.SyncTransforms();
            act.Cycle(Vector3.forward);
            Check(act.State==ScoutInteraction.Mode.Grip,"blocked lift");
            wall.SetActive(false);
            act.Cycle(Vector3.forward);
            Check(act.State==ScoutInteraction.Mode.Carry,"lift "+act.Status);
            Step(Vector3.zero,60);
            Inspect(player,rb.name+"Carry");
            Check(!act.Lifting,"overhead");
            if(rb==cart){
                wall.transform.position=player.position+Vector3.forward*1.1f+Vector3.up*2;
                wall.SetActive(true);Physics.SyncTransforms();
            }
            act.Cycle(Vector3.forward);
            Check(!act.Busy&&!rb.isKinematic,"always drop");
            wall.SetActive(false);
            Settle(65);
        }
        Place(new Vector3(0,.025f,-1.2f));
        crate.position=new Vector3(0,.02f,0);cart.position=new Vector3(2,.02f,0);
        crate.rotation=cart.rotation=Quaternion.identity;
        cart.velocity=crate.velocity=cart.angularVelocity=crate.angularVelocity=Vector3.zero;
        Settle(35);
        act.Cycle(Vector3.forward);Step(Vector3.zero,20);act.Cycle(Vector3.forward);
        Step(Vector3.zero,60);Check(act.State==ScoutInteraction.Mode.Carry,"cargo lift");
        // Walk a lateral route under load, then face the cart from the handle end.
        player.rotation=Quaternion.LookRotation(Vector3.right);
        Step(Vector3.right,62);
        player.rotation=Quaternion.identity;
        Step(Vector3.forward,3);
        Step(Vector3.zero,3);
        Check(Mathf.Abs(player.position.x-2)<.08f,"walk while carrying");
        Debug.Log("TRIAL walked to "+player.position+" cargo "+crate.position);
        var priorRotation=crate.rotation;
        var priorX=crate.position.x;
        act.Cycle(Vector3.forward);
        Check(Quaternion.Angle(priorRotation,crate.rotation)<.01f&&Mathf.Abs(priorX-crate.position.x)<.001f,"no deck snap");
        Settle(95);
        Check(Mathf.Abs(crate.position.y-.273f)<.08f,"flat cargo landing");
        Debug.Log("TRIAL load "+crate.position+" deck "+deck.Landing);
        Check(deck.Loaded,"land on deck");
        cc.Move(Vector3.back*.28f);
        cc.Move(Vector3.forward*.25f);
        Physics.SyncTransforms();
        act.Cycle(Vector3.forward);Check(act.Target.StartsWith("Cart"),"loaded cart selectable "+act.Target);
        Step(Vector3.zero,25);
        float startZ=cart.position.z;
        Step(Vector3.forward,80);
        Step(new Vector3(.6f,0,.8f),45);
        Inspect(player,"LoadedCart");
        Debug.Log("TRIAL transported "+(cart.position.z-startZ)+" cargo local "+cart.transform.InverseTransformPoint(crate.position)+" yaw "+cart.rotation.eulerAngles.y);
        Check(cart.position.z-startZ>.9f&&deck.Loaded&&Mathf.Abs(cart.transform.InverseTransformPoint(crate.position).x)<.24f,"loaded transport");
        Step(Vector3.zero,30);
        Step(new Vector3(-.5f,0,-.85f),48);
        Step(Vector3.zero,20);
        Check(deck.Loaded&&Mathf.Abs(cart.transform.InverseTransformPoint(crate.position).x)<.24f,"loaded reverse turn");
        act.Cycle(Vector3.forward);
        Check(act.State==ScoutInteraction.Mode.Grip,"loaded cart must stay grounded");
        act.Release();
        Settle(80);
        Debug.Log("CART loaded tilt "+Vector3.Angle(cart.rotation*Vector3.up,Vector3.up));
        Check(Vector3.Angle(cart.rotation*Vector3.up,Vector3.up)<2,"loaded cart level");
        var locomotion=player.GetComponent<ScoutLocomotion>();
        Check(locomotion.tracks.Length==9,"motion tracks");
        foreach(var track in locomotion.tracks)
            Check(Enumerable.Range(0,17).Any(j=>Quaternion.Angle(track.keys[j],track.keys[17*15+j])>.1f),"motion variation");
        Place(new Vector3(-3.5f,.025f,-1.6f));
        foreach(var label in new[]{"Walk","Run","Jump","Sneak","Prone"}){
            if(label=="Sneak")Check(locomotion.Change(1),"crouch");
            if(label=="Prone")Check(locomotion.Change(2),"prone");
            for(int j=0;j<40;j++){rig.Reset();locomotion.Play(rig,label=="Jump",label=="Run",1,.02f);}
            Inspect(player,label);
        }
        for(int j=0;j<30;j++){rig.Reset();locomotion.Play(rig,false,false,1,.02f,-1);}
        Inspect(player,"CrawlBack");
        foreach(int sign in new[]{1,-1}){
            float high=0;
            var baked=new Mesh();
            for(int k=0;k<150;k++){
                rig.Reset();locomotion.Play(rig,false,false,1,.02f,sign);
                skin.BakeMesh(baked);
                high=Mathf.Max(high,baked.vertices.Max(v=>skin.transform.TransformPoint(v).y));
            }
            Object.Destroy(baked);
            Debug.Log("CRAWL peak "+high);
            Check(high<.71f,"crawl height");
        }
        for(int j=0;j<210;j++)cc.Move(locomotion.Crawl(Vector3.forward*.017f,Quaternion.identity)+Vector3.down*.025f);
        Check(player.position.z>1.8f&&!locomotion.Change(0),"tunnel clearance");
        for(int j=0;j<165;j++)cc.Move(locomotion.Crawl(Vector3.back*.017f,Quaternion.identity)+Vector3.down*.025f);
        for(int k=0;k<48;k++)locomotion.Crawl(Vector3.zero,Quaternion.Euler(0,90,0));
        Check(Vector3.Dot(player.forward,Vector3.right)>.99f,"prone right turn");
        for(int k=0;k<48;k++)locomotion.Crawl(Vector3.zero,Quaternion.identity);
        Check(Vector3.Dot(player.forward,Vector3.forward)>.99f,"prone left turn");
        Check(locomotion.Change(0),"clear exit");
        for(int j=0;j<65;j++){rig.Reset();locomotion.Play(rig,false,false,0,.02f);if(j==30)Inspect(player,"Rise");}
        Check(!locomotion.Low,"rise complete");
        rig.Reset();Place(new Vector3(0,.025f,4));
        Check(!climb.Begin(Vector3.forward)&&climb.Begin(Vector3.forward,true),"sprint detection");
        for(int j=0;j<100&&climb.Active;j++){rig.Reset();climb.Step(rig,.02f);Settle(1);}
        Check(player.position.y>2.46f,"running climb");
        foreach(int sign in new[]{-1,1}){
            rig.Reset();Place(new Vector3(12,.025f,sign*1.89f));
            Check(climb.Begin(Vector3.back*sign),"open bridge");
            for(int k=0;k<110&&climb.Active;k++){rig.Reset();climb.Step(rig,.02f);Settle(1);}
            Check(player.position.y>2,"bridge landing");
        }
        rig.Reset();Place(new Vector3(-12,.025f,-.18f));
        Check(!climb.Request(Vector3.forward,true,true,true,true,.02f),"start outside reach");
        for(int k=1;k<=12&&!climb.Active;k++){
            cc.Move(new Vector3(0,.095f-.0068f*k,.096f));
            Check(!climb.Request(Vector3.forward,true,false,true,false,.02f),"no automatic air catch");
            if(k==10)climb.Request(Vector3.forward,true,true,true,false,.02f);
        }
        Check(climb.Active&&climb.Style==ScoutClimb.Kind.Running,"airborne catch");
        for(int k=0;k<100&&climb.Active;k++){rig.Reset();climb.Step(rig,.02f);Settle(1);}
        Check(player.position.y>2.5f,"airborne landing");
        Debug.Log("MOTION PASS");
        foreach(var face in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left,Vector3.up,Vector3.down}){
            Place(new Vector3(0,.025f,-4.12f));
            crate.rotation=Quaternion.FromToRotation(face,Vector3.back);
            crate.position=new Vector3(0,.7f,-3);
            crate.velocity=crate.angularVelocity=Vector3.zero;
            Settle(40);
            var bounds=crate.GetComponent<BoxCollider>().bounds;
            Place(new Vector3(bounds.center.x,.025f,bounds.min.z-.68f));
            act.Cycle(Vector3.forward);
            Check(act.State==ScoutInteraction.Mode.Grip,"grip "+face);
            Step(Vector3.zero,20);float z0=crate.position.z;
            Step(new Vector3(.35f,0,.85f),30);float z1=crate.position.z;
            Step(new Vector3(-.35f,0,-.85f),45);
            Check(z1>z0+.2f&&crate.position.z<z1-.15f,"move "+face);
            Step(Vector3.zero,25);
            var lateralStart=crate.position;
            var rightAxis=player.right;
            Step(Vector3.zero,22,1);
            Check(Vector3.Dot(crate.position-lateralStart,rightAxis)>.1f,"side right");
            Step(Vector3.zero,42,-1);
            Check(Vector3.Dot(crate.position-lateralStart,rightAxis)<-.05f,"side left");
            Step(Vector3.zero,25);var pickup=crate.position;act.Cycle(Vector3.forward);
            Check(act.State==ScoutInteraction.Mode.Carry,"carry "+face+act.Status);
            Step(Vector3.zero,60);Check(!act.Lifting,"finish lift");
            act.Prepare();act.Aim(1,true,Vector3.forward);
            if(face==Vector3.forward){
                act.CancelCarry();
                Check(!act.Busy&&Vector3.Distance(crate.position,pickup)<.035f,"return");
            }else{
                act.Aim(.02f,false,Vector3.forward);
                Check(crate.velocity.z>6&&crate.angularVelocity.magnitude>.1f,"throw");
            }
            Debug.Log("FACE PASS "+face);
        }
        cart.rotation=Quaternion.Euler(-16,40,0);cart.position=new Vector3(3,.21f,-3);Settle(140);
        Debug.Log("CART tilt "+Vector3.Angle(cart.rotation*Vector3.up,Vector3.up));
        Check(Vector3.Angle(cart.rotation*Vector3.up,Vector3.up)<2,"recover tilt");
        HandCheck.Test(player);
        var aBox=GameObject.Find("Stack sample A").GetComponent<Rigidbody>();
        var bBox=GameObject.Find("Stack sample B").GetComponent<Rigidbody>();
        void Put(Rigidbody item,float x,float y,float z){
            item.velocity=item.angularVelocity=Vector3.zero;item.rotation=Quaternion.identity;
            item.position=new Vector3(x,y+.012f,z);item.WakeUp();
        }
        float size=crate.GetComponent<BoxCollider>().size.y*crate.transform.lossyScale.y;
        Place(new Vector3(4,.03f,-10));
        var measured=new SupportedLoad();
        Put(crate,4,0,-9);Put(aBox,5,0,-9);Put(bBox,4,3,-9);Physics.SyncTransforms();
        var c1=crate.GetComponent<BoxCollider>().bounds;var c2=aBox.GetComponent<BoxCollider>().bounds;
        aBox.position+=Vector3.right*(c1.max.x-c2.min.x-.001f);Physics.SyncTransforms();
        measured.Measure(crate);Check(measured.Mass==6,"exclude side and suspended objects");
        Put(crate,4,0,-9);Put(aBox,4,size,-9);Put(bBox,4,size*2,-9);Settle(65);
        act.Cycle(Vector3.forward);Step(Vector3.zero,20);act.Cycle(Vector3.forward);
        Debug.Log("LOAD stack "+act.Target+" "+act.Status);
        Check(act.State==ScoutInteraction.Mode.Grip&&Mathf.Abs(act.TotalMass-18)<.01f,"stack limit");
        Put(bBox,6,0,-9);Step(Vector3.zero,5);
        Check(act.TotalMass==12,"unload top");
        act.Cycle(Vector3.forward);Step(Vector3.zero,265);
        Debug.Log("LOAD overhead "+act.Target+" "+act.Status+" top "+aBox.position);
        Check(act.State==ScoutInteraction.Mode.Carry&&!act.Lifting&&act.TotalMass==12&&aBox.position.y>2.5f,"carry stack");
        act.Release();Put(crate,4,0,-11);
        float priorTravel=99;
        for(int count=0;count<=2;count++){
            Place(new Vector3(9,.03f,-10.1f));
            Put(cart,9,0,-9);
            Put(aBox,count>=1?9:12,count>=1?CartPlatform.DeckY:0,-9);
            Put(bBox,count>=2?9:13,count>=2?CartPlatform.DeckY+size:0,-9);
            Settle(50);act.Cycle(Vector3.forward);Step(Vector3.zero,18);
            Check(act.TotalMass==cart.mass+count*6,"payload "+count);
            float start=cart.position.z;Step(Vector3.forward,40);
            float traveled=cart.position.z-start;
            Debug.Log("LOAD cart "+act.Target+" distance "+traveled);
            Check(traveled>0&&traveled<priorTravel&&act.TotalMass==cart.mass+count*6,"cargo drag "+count);
            if(count==2){
                Put(aBox,12,0,-9);Put(bBox,13,0,-9);
                Step(Vector3.zero,3);
                Check(act.TotalMass==cart.mass,"unload while gripping");
            }
            priorTravel=traveled;act.Release();
        }
        var plank=GameObject.Find("Balance plank").GetComponent<Rigidbody>();
        var leftStand=GameObject.Find("Load stand A").GetComponent<Rigidbody>();
        var rightStand=GameObject.Find("Load stand B").GetComponent<Rigidbody>();
        void ReadBalance(float x,float expected){
            measured.Measure(leftStand);float left=measured.Mass-leftStand.mass;
            measured.Measure(rightStand);float right=measured.Mass-rightStand.mass;
            Debug.Log("BALANCE "+x+" "+left+" / "+right+" total "+(left+right));
            Check(Mathf.Abs(left+right-expected)<.15f,"load conservation");
            Check(Mathf.Abs(right-expected*.5f-x*motion.playerMass/3.6f)<1.25f,"moment balance");
        }
        ReadBalance(0,8);
        Place(plank.position+new Vector3(-1.44f,.09f,0));
        for(int k=0;k<=144;k++){
            cc.Move(new Vector3(k==0?0:.02f,-.035f,0));
            motion.ApplyWeight();Settle(1);
            if(k%36==0)ReadBalance(player.position.x-plank.position.x,63);
        }
        Place(new Vector3(1,.03f,-7));Settle(5);ReadBalance(0,8);
        var see=GameObject.Find("Seesaw").GetComponent<Rigidbody>();
        Place(see.position+new Vector3(2.1f,.15f,0));
        for(int i=0;i<45;i++){cc.Move(Vector3.down*.07f);motion.ApplyWeight();Settle(1);}
        Debug.Log("YARD tilt "+see.transform.right.y);
        Check(see.transform.right.y<-.14f&&see.transform.right.y>-.27f,"seesaw limit");
        Place(see.transform.TransformPoint(new Vector3(-2.1f,.17f,0)));
        for(int i=0;i<55;i++){cc.Move(Vector3.down*.07f);motion.ApplyWeight();Settle(1);}
        Check(see.transform.right.y>.14f,"seesaw reversal");
        var yoga=GameObject.Find("Yoga Ball").GetComponent<Rigidbody>();
        var initialBall=yoga.position;yoga.position+=Vector3.up*1.4f;
        yoga.AddForce(Vector3.left*5,ForceMode.Impulse);
        float bounce=0;
        for(int i=0;i<65;i++){Settle(1);bounce=Mathf.Max(bounce,yoga.velocity.y);}
        Debug.Log("YARD bounce "+bounce);
        Check(bounce>1&&initialBall.x-yoga.position.x>.5f,"ball rebound");
        var spinner=GameObject.Find("Giant Top").GetComponent<Rigidbody>();
        Debug.Log("YARD upright "+spinner.transform.up.y);
        Check(spinner.transform.up.y>.97f,"top starts upright");
        spinner.GetComponent<SpinStarter>().Spin();Settle(25);
        Debug.Log("YARD spin "+spinner.angularVelocity.magnitude);
        Check(spinner.angularVelocity.magnitude>3,"spin starter");
        spinner.angularVelocity=Vector3.zero;
        spinner.AddForceAtPosition(Vector3.right*15,spinner.position+Vector3.up*1.7f,ForceMode.Impulse);
        Settle(70);Check(spinner.transform.up.y<.85f,"top can tip");
        Debug.Log("YARD PASS");
        BenchSetup.Test();
        var panels=Object.FindObjectOfType<MaterialBench>().panels;
        float[] results=new float[6];
        for(int i=0;i<6;i++){
            var p=panels[i].position;
            Place(new Vector3(p.x,.17f,p.z-1.56f));
            Put(crate,p.x,p.y+.07f+(i>=3?1.5f:0),p.z-(i<3?.42f:0));
            crate.rotation=Quaternion.Euler(0,90,0);
            if(i<3){
                Settle(24);act.Cycle(Vector3.forward);
                Check(act.State==ScoutInteraction.Mode.Grip,"real crate grip");
                Step(Vector3.zero,14);float begin=crate.position.z;
                Step(Vector3.forward,48);results[i]=crate.position.z-begin;
                act.Release();
            }else{
                Settle(28);
                for(int k=0;k<36;k++){
                    Settle(1);results[i]=Mathf.Max(results[i],crate.worldCenterOfMass.y-p.y-.07f-size*.5f);
                }
            }
        }
        Debug.Log("REAL crate "+string.Join(", ",results));
        Check(results[0]>results[1]+.1f&&results[1]>results[2]+.1f,"ordinary grip friction");
        Check(results[3]<results[4]&&results[4]<results[5],"ordinary crate bounce");
        for(int i=0;i<3;i++){
            var p=panels[i].position;
            Place(new Vector3(p.x,.17f,p.z-.39f));
            Put(crate,p.x,p.y+.07f,p.z+.76f);
            crate.rotation=Quaternion.Euler(0,90,0);
            Settle(24);act.Cycle(Vector3.forward);
            Check(act.State==ScoutInteraction.Mode.Grip,"pull grip");
            Step(Vector3.zero,14);float begin=crate.position.z;
            Step(Vector3.back,48);results[i]=begin-crate.position.z;
            act.Release();
        }
        Debug.Log("REAL pull "+results[0]+" "+results[1]+" "+results[2]);
        Check(results[0]>results[1]+.1f&&results[1]>results[2]+.1f,"ordinary pull friction");
        var ladder=motion.ladder;
        Place(new Vector3(-26,.03f,3.25f));
        foreach(int dir in new[]{1,-1}){
            Check(ladder.Mount(cc),"mount "+dir);
            for(int k=0;k<240&&ladder.Active;k++){rig.Reset();ladder.Step(cc,rig,dir,.02f);Settle(1);}
            Debug.Log("FREIGHT ladder "+player.position);
            Check(!ladder.Active&&(dir>0?player.position.y>3&&player.position.z>4:player.position.y<.12f),"ladder "+dir);
        }
        var stairs=GameObject.Find("Stair cargo").GetComponent<Rigidbody>();
        Place(stairs.position+Vector3.back*1.02f);act.Cycle(Vector3.forward);Step(Vector3.zero,18);act.Cycle(Vector3.forward);
        Step(Vector3.zero,60);float peakRise=0;
        for(int k=0;k<350&&player.position.z<5;k++){Step(Vector3.forward,1);peakRise=Mathf.Max(peakRise,act.StepRise);}
        Debug.Log("FREIGHT stairs "+player.position+" "+peakRise+" "+act.Status);
        Check(player.position.y>3&&act.State==ScoutInteraction.Mode.Carry&&peakRise>.1f,"loaded stairs");
        Step(Vector3.forward,116);act.Release();Settle(85);
        Debug.Log("FREIGHT drop "+stairs.position);
        Check(stairs.position.z>9&&stairs.position.y<1,"deck drop");
        var slope=GameObject.Find("Ramp cargo").GetComponent<Rigidbody>();
        Place(slope.position+Vector3.back*1.02f);act.Cycle(Vector3.forward);Step(Vector3.zero,18);
        for(int k=0;k<740&&slope.position.z<5.5f&&act.Busy;k++)Step(Vector3.forward,1);
        Debug.Log("FREIGHT ramp "+slope.position+" "+player.position);
        Check(slope.position.y>2.95f&&slope.position.z>4.2f,"push up ramp");act.Release();
        var small=GameObject.Find("Kick sample").GetComponent<Rigidbody>();
        Put(small,-21,.21f,-11);Settle(40);
        Place(small.position+Vector3.up*.24f);
        var footStart=player.position;var ballStart=small.position;
        for(int k=0;k<150;k++){motion.FollowSupport();motion.MoveBody(Vector3.down*.04f,.02f);motion.ApplyWeight();motion.ApplyPush();Settle(1);}
        Debug.Log("FREIGHT ball "+small.position+" rider "+player.position);
        Check(Vector3.Distance(small.position,ballStart)<.05f&&Vector3.Distance(player.position,footStart)<.1f,"idle ball");
        small.velocity=Vector3.right*2;
        for(int k=0;k<36;k++){motion.FollowSupport();motion.MoveBody(Vector3.down*.05f,.02f);motion.ApplyWeight();Settle(1);}
        Debug.Log("FREIGHT after roll "+small.position+" player "+player.position+" vel "+small.velocity);
        Check(Mathf.Abs(player.position.x-footStart.x)<.28f&&player.position.y<.1f,"roll off");
        BallSetup.Test();
        Debug.Log("INTERACTION PASS");
    }
}

