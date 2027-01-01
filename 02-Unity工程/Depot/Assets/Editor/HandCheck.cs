using UnityEngine;
using System.Linq;
public static class HandCheck {
    static void Require(bool value,string label){if(!value)throw new System.Exception("Hands: "+label);}
    public static void Test(Transform player){
        var cc=player.GetComponent<CharacterController>();
        var h=player.GetComponent<ScoutHands>();
        var camera=Camera.main;
        void Stand(float x){
            cc.enabled=false;player.position=new Vector3(x,.025f,x<-12?-12.59f:-12.93f);player.rotation=Quaternion.Euler(0,180,0);cc.enabled=true;
            camera.transform.SetPositionAndRotation(player.position+Vector3.up*1.55f,player.rotation);
            h.Enter();Physics.SyncTransforms();
            Require(cc.enabled,"movement");
        }
        void Pin(float x,float y){
            var ray=new Ray(new Vector3(x,y,-12.45f),Vector3.back);
            Require(h.Pin(ray),"pin "+x);
        }
        var roller=GameObject.Find("Roller curtain").GetComponent<HandDoor>();
        void Sim(int n){
            for(int i=0;i<n;i++){roller.Guide();h.ForceStep();Physics.Simulate(.02f);}
        }
        var fridge=GameObject.Find("Fridge Door").GetComponent<Rigidbody>();
        Stand(-14);
        Require(!Physics.GetIgnoreCollision(cc,fridge.GetComponent<BoxCollider>()),"hands keep body collision");
        InteractionCheck.Inspect(player,"HandLab");
        Pin(-14.22f,1.15f);Require(h.Right(0),"right first");Pin(-13.62f,1.15f);
        var skin=player.GetComponentInChildren<SkinnedMeshRenderer>();
        var original=skin.sharedMesh;
        skin.sharedMesh=player.GetComponent<ScoutMotion>().firstPersonMesh;
        h.Pose();InteractionCheck.Inspect(player,"Hands");skin.sharedMesh=original;
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position=new Vector3(-14.16f,1,-12.74f);wall.transform.localScale=new Vector3(.33f,2,.14f);
        Physics.SyncTransforms();
        h.Pull(0,Vector2.down);Sim(50);h.Pose();
        float stopped=Quaternion.Angle(fridge.rotation,Quaternion.identity);
        Debug.Log("HAND blocked "+stopped);
        Require(stopped>5&&stopped<62,"obstruction");
        wall.SetActive(false);
        // Follow the door out of its sweep. Standing in the path now blocks it.
        for(int k=0;k<60&&h.Count>0;k++){
            var stand=h.Point(0)+fridge.rotation*Vector3.forward*.52f;
            cc.Move(Vector3.ClampMagnitude(Vector3.ProjectOnPlane(stand-player.position,Vector3.up),.036f));
            h.Pull(0,Vector2.down);Sim(1);
        }
        float opened=Quaternion.Angle(fridge.rotation,Quaternion.identity);
        Debug.Log("HAND free "+opened);
        Require(opened>stopped+20,"opens after clearance");
        var exitAt=player.position;
        h.Clear();Require(h.Count==0,"clear");h.Exit();Require(cc.enabled&&player.position==exitAt,"restore in place");
        var cabinet=fridge.GetComponent<HingeJoint>().connectedBody;
        var drive=player.GetComponent<ScoutInteraction>();
        var side=cabinet.rotation*Vector3.right;
        cc.enabled=false;player.position=cabinet.position+side*.95f+Vector3.up*.03f;
        player.rotation=Quaternion.LookRotation(-side);cc.enabled=true;Physics.SyncTransforms();
        drive.Cycle(-side);
        Require(drive.Target.StartsWith("Locker"),"cabinet contact "+drive.Target);
        var originalPos=cabinet.position;
        for(int j=0;j<42;j++){cc.Move(drive.Travel(Vector3.forward,.02f)+Vector3.down*.035f);drive.Drive();Sim(1);}
        Debug.Log("CABINET push "+Vector3.Dot(originalPos-cabinet.position,side));
        Require(Vector3.Dot(originalPos-cabinet.position,side)>.08f,"cabinet movement");
        drive.Release();
        var leaf=GameObject.Find("East leaf").GetComponent<Rigidbody>();
        var frame=leaf.GetComponent<HingeJoint>().connectedBody;
        Require(frame&&leaf.useGravity&&!frame.GetComponent<FixedJoint>(),"frame hinge");
        // Compare the same assembly, same axis and zero initial velocity.
        float Trial(bool spacer,bool loaded){
            var root=Object.Instantiate(frame,new Vector3(10,.01f,-9),Quaternion.identity);
            foreach(var hinge in Object.FindObjectsOfType<HingeJoint>().Where(j=>j.connectedBody==frame).ToArray()){
                var copy=Object.Instantiate(hinge,root.position+hinge.transform.position-frame.position,Quaternion.identity);
                copy.connectedBody=root;
                copy.transform.SetParent(root.transform,true);
            }
            var block=Object.Instantiate(GameObject.Find("Tall Crate").GetComponent<Rigidbody>(),new Vector3(7,.02f,-9),Quaternion.identity);
            block.gameObject.SetActive(spacer);
            if(!loaded)root.gameObject.SetActive(false);
            cc.enabled=false;
            Physics.SyncTransforms();
            
            float edge=10-1.26f;
            var shape=block.GetComponent<BoxCollider>();
            if(spacer)block.position+=Vector3.right*(edge-shape.bounds.max.x-.002f);
            Sim(20);
            float x=spacer?shape.bounds.min.x:edge;
            player.position=new Vector3(x-.53f,.03f,-9);player.rotation=Quaternion.LookRotation(Vector3.right);
            cc.enabled=true;Physics.SyncTransforms();
            var a=player.GetComponent<ScoutInteraction>();
            a.Cycle(Vector3.right);
            Require(a.State==ScoutInteraction.Mode.Grip,"chain selection "+a.Status);
            float startX=loaded?root.position.x:block.position.x;
            for(int k=0;k<(loaded?300:45);k++){
                cc.Move(a.Travel(Vector3.forward,.02f)+Vector3.down*.035f);
                a.Drive();Sim(1);
            }
            Require(a.State==ScoutInteraction.Mode.Grip,"maintain grip");
            float moved=(loaded?root.position.x:block.position.x)-startX;
            Debug.Log("CHAIN "+a.Target+" loaded "+loaded+" dx "+moved);
            a.Release();root.gameObject.SetActive(false);block.gameObject.SetActive(false);
            return moved;
        }
        float direct=Trial(false,true),chain=Trial(true,true),solo=Trial(true,false);
        Require(Mathf.Abs(direct)<.02f&&Mathf.Abs(chain)<.02f&&solo>chain+.15f,"passive force chain");
        var start=leaf.position;var rot=leaf.rotation;
        Stand(-10.35f);h.Exit();
        for(int i=0;i<28;i++){cc.Move(Vector3.back*.055f);player.GetComponent<ScoutMotion>().ApplyPush();Sim(1);}
        Debug.Log("HAND bump "+Quaternion.Angle(rot,leaf.rotation));
        Require(Quaternion.Angle(rot,leaf.rotation)>5,"body push");
        Stand(-10.35f);
        leaf.position=start;leaf.rotation=rot;leaf.velocity=leaf.angularVelocity=Vector3.zero;
        Sim(4);h.Exit();
        foreach(int s in new[]{-1,1}){
            Stand(-10+s*.35f);
            Pin(-10+s*.2f,1.14f);Require(h.Right(0)==(s>0),"auto hand");Pin(-10+s*.83f,1.14f);
            h.Pull(0,s<0?Vector2.down:Vector2.up);Sim(28);
            var door=GameObject.Find(s<0?"East leaf":"West leaf").GetComponent<Rigidbody>();
            Debug.Log("HAND pair "+door.position);
            Require((door.position.z+13.5f)*-s>.16f,"double swing");h.Exit();
        }
        var grip=player.GetComponent<ScoutInteraction>();
        Stand(-10);h.Exit();
        Require(grip.Find(Vector3.back)!=frame,"empty frame");
        Stand(-6);
        Pin(-6.25f,0.82f);Pin(-5.72f,.82f);
        h.Pull(0,Vector2.up);Sim(34);
        var curtain=GameObject.Find("Roller curtain").GetComponent<Rigidbody>();
        float height=curtain.position.y;
        Debug.Log("HAND roller "+height);
        Require(height>.55f,"up");
        h.Pull(0,Vector2.down);Sim(48);
        Require(curtain.position.y<height-.4f,"down");
        h.Exit();
        Require(cc.enabled&&player.GetComponentsInChildren<BoxCollider>().All(b=>b.enabled),"colliders restored");
        void DoorSteps(Vector3 input,int count){
            var rig=player.GetComponent<ScoutPose>().Rig;
            for(int i=0;i<count;i++){
                rig.Reset();
                cc.Move(grip.Travel(input,.02f)+Vector3.down*.035f);
                grip.Animate(rig,0,.02f);grip.Drive();Sim(1);
            }
        }
        grip.Cycle(Vector3.back);
        Require(grip.State==ScoutInteraction.Mode.Door,"F shutter");
        DoorSteps(Vector3.forward,120);
        var raised=curtain.position.y;
        Require(raised>1.35f&&grip.GrippingDoor,"raise shutter");
        grip.Cycle(Vector3.back);
        Require(!grip.Busy,"second F releases shutter");
        grip.Cycle(Vector3.back);
        Require(grip.GrippingDoor,"re-grip high shutter");
        DoorSteps(Vector3.back,150);
        Require(curtain.position.y<.1f,"lower shutter");
        grip.CancelCarry();
        Require(!grip.Busy,"release shutter");
        var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.transform.localScale=Vector3.one*.75f;box.transform.position=new Vector3(-8,.375f,-13.8f);
        var loose=box.AddComponent<Rigidbody>();loose.mass=1.5f;
        Stand(-8);Sim(5);
        Pin(-8.18f,.69f);Pin(-7.82f,.69f);h.Pull(0,Vector2.up,true);
        Sim(10);
        Debug.Log("HAND loose speed "+loose.velocity.magnitude);
        Require(loose.velocity.magnitude<2&&loose.position.z<-13.81f,"limited push");
        for(int i=0;i<55&&h.Active;i++){h.Move(Vector3.forward,.02f);Sim(1);}
        Require(!h.Active&&h.Count==0,"walk away");
        loose.position=new Vector3(-8,.375f,-13.8f);loose.rotation=Quaternion.identity;
        loose.velocity=loose.angularVelocity=Vector3.zero;
        cc.enabled=false;player.position=loose.position+Vector3.up*.405f;cc.enabled=true;
        h.Enter();Physics.SyncTransforms();Sim(5);
        Require(ScoutContact.Floor(player,out _)==loose,"foot support");
        Require(h.Pin(new Ray(player.position+new Vector3(-.15f,1,-.24f),Vector3.down)),"pin floor");
        var under=loose.position;
        h.Pull(0,Vector2.right);Sim(20);
        Require(Vector3.Distance(under,loose.position)<.01f,"self propulsion");h.Exit();
        Stand(-8);h.Exit();
        // Isolate residual hand force from floor contacts and gravity.
        loose.position+=Vector3.up*3;loose.useGravity=false;
        loose.velocity=loose.angularVelocity=Vector3.zero;
        Sim(5);Require(loose.velocity.magnitude<.001f&&loose.angularVelocity.magnitude<.001f,"no remote force");
        // Suspend a tilted frame above the floor so the leaf can swing under gravity.
        
        frame.isKinematic=true;
        var tilt=Quaternion.Euler(62,0,0);
        var origin=frame.position;
        frame.position=origin+Vector3.up*4;
        frame.rotation=tilt;
        foreach(var joint in Object.FindObjectsOfType<HingeJoint>().Where(j=>j.connectedBody==frame)){
            var part=joint.GetComponent<Rigidbody>();
            part.position=frame.position+tilt*(part.position-origin);
            part.rotation=tilt*part.rotation;
            part.velocity=part.angularVelocity=Vector3.zero;
        }
        leaf.position=frame.position+tilt*(start-origin);leaf.rotation=tilt*rot;
        leaf.WakeUp();Sim(32);
        float swing=Quaternion.Angle(leaf.rotation,tilt*rot);
        Debug.Log("HAND gravity swing "+swing);
        Require(swing>8,"tilted hinge gravity");
        var flat=Quaternion.Euler(90,0,0);
        frame.rotation=flat;frame.position=new Vector3(-10,1,-14);
        var pin=leaf.GetComponent<HingeJoint>();
        leaf.rotation=flat;
        leaf.position=frame.position+flat*(pin.connectedAnchor-pin.anchor);
        leaf.velocity=leaf.angularVelocity=Vector3.zero;
        var near=leaf.position+Vector3.right*.32f;
        cc.enabled=false;player.position=new Vector3(near.x,.025f,near.z+.55f);cc.enabled=true;
        h.Enter();Physics.SyncTransforms();
        leaf.transform.SetPositionAndRotation(leaf.position,flat);Physics.SyncTransforms();
        Require(h.Pin(new Ray(near+Vector3.up,Vector3.down)),"flat door");
        h.Pull(0,Vector2.up);Sim(9);
        Require(leaf.position.y>near.y+.025f,"lift flat leaf");
        h.Exit();
        var lid=GameObject.Find("Loose lid").GetComponent<Rigidbody>();
        var chest=GameObject.Find("Hide chest").GetComponent<Rigidbody>();
        Debug.Log("HAND chest "+chest.position+" lid "+lid.position);
        cc.enabled=false;player.position=new Vector3(-2,.025f,-14.54f);cc.enabled=true;
        Physics.SyncTransforms();
        Require(player.GetComponent<ScoutInteraction>().Find(Vector3.back)==chest,"compound grip");
        var climb=player.GetComponent<ScoutClimb>();
        void ClimbChest(){
            var rig=player.GetComponent<ScoutPose>().Rig;rig.Reset();
            Require(!climb.Request(Vector3.back,true,true,false,true,.02f),"jump first");
            cc.Move(Vector3.up*.53f);Physics.SyncTransforms();
            Require(climb.Request(Vector3.back,true,true,false,false,.02f),"chest catch "+lid.position);
            for(int i=0;i<120&&climb.Active;i++){rig.Reset();climb.Step(rig,.02f);Sim(1);}
            Debug.Log("HAND mantle "+player.position+" "+climb.Progress);
            Require(climb.Progress>=1,"mantle complete");
            if(lid.position.y<1){
                for(int i=0;i<36;i++){cc.Move(Vector3.down*.065f);Sim(1);}
                Require(player.position.y<.24f&&player.position.y>.07f,"land inside");
            }
            cc.enabled=false;player.position=new Vector3(-2,.025f,-14.54f);cc.enabled=true;Physics.SyncTransforms();
        }
        ClimbChest();
        h.Enter();Physics.SyncTransforms();
        Require(h.Pin(new Ray(new Vector3(-2,lid.position.y,-14.3f),Vector3.back)),"lid pin");
        float before=h.Point(0).y;
        h.Pull(0,Vector2.up);Sim(10);
        Debug.Log("HAND lift "+(h.Point(0).y-before));
        Require(h.Point(0).y>before+.08f&&chest.position.y<.05f,"independent lid");
        h.Exit();
        // Slide the cover sideways while following the contact with the player.
        Sim(80);
        h.Enter();
        var aim=lid.transform.TransformPoint(new Vector3(-.18f,0,.91f));
        Require(h.Pin(new Ray(aim+Vector3.forward*.45f,Vector3.back)),"regrip lid");
        for(int i=0;i<125&&h.Active;i++){
            h.Pull(0,Vector2.right);
            h.Move(Vector3.left,.02f);Sim(1);
        }
        h.Exit();Sim(90);
        Debug.Log("HAND cover off "+lid.position);
        Require(lid.position.y<1&&Vector3.Distance(lid.position,chest.position)>1.3f,"cover removed");
        cc.enabled=false;player.position=new Vector3(-2,.025f,-14.54f);cc.enabled=true;Physics.SyncTransforms();
        ClimbChest();
        var loco=player.GetComponent<ScoutLocomotion>();
        cc.enabled=false;player.position=chest.position+Vector3.up*.125f;
        player.rotation=Quaternion.Euler(0,90,0);cc.enabled=true;
        Physics.SyncTransforms();
        Require(loco.Change(1),"inside crouch");loco.Change(1,true);
        Require(loco.Change(2),"inside prone");loco.Change(0,true);
        Stand(-6);h.Exit();
        cc.enabled=false;player.position=new Vector3(-6,.025f,-12.24f);cc.enabled=true;
        Physics.SyncTransforms();
        foreach(int stance in new[]{1,2,0}){
            Require(loco.Change(stance),"stance "+stance);
            if(!h.Active)h.Enter();
            for(int j=0;j<45;j++){h.Move(Vector3.zero,.02f);h.Pose();Sim(1);}
            Require(h.Active&&!loco.Transition,"low movement");
            h.Exit();h.Enter();
            if(stance==2){
                Require(h.Pin(new Ray(new Vector3(-6.18f,.41f,-12),Vector3.back)),"prone reach");
                float y=curtain.position.y;h.Pull(0,Vector2.up);Sim(12);
                Require(curtain.position.y>y+.04f,"single hand prone");
                h.Clear();
            }
        }
        h.Exit();
        cc.enabled=false;player.position=new Vector3(-2,.025f,-14.44f);cc.enabled=true;Physics.SyncTransforms();
        var action=player.GetComponent<ScoutInteraction>();
        action.Cycle(Vector3.back);Require(action.State==ScoutInteraction.Mode.Grip,"chest selected");
        var initial=chest.position;
        for(int i=0;i<40;i++){cc.Move(action.Travel(Vector3.forward,.02f)+Vector3.down*.03f);action.Drive();Sim(1);}
        action.Release();
        Require(initial.z-chest.position.z>.15f,"chest push");
        var motion=player.GetComponent<ScoutMotion>();
        var ball=GameObject.Find("Kick sample").GetComponent<Rigidbody>();
        cc.enabled=false;player.position=new Vector3(-6,.03f,-7);cc.enabled=true;
        ball.position=new Vector3(-6,.21f,-7.74f);ball.rotation=Quaternion.Euler(35,28,17);
        ball.velocity=ball.angularVelocity=Vector3.zero;Physics.SyncTransforms();Sim(4);
        grip.Cycle(Vector3.back);grip.Cycle(Vector3.back);
        Require(grip.State==ScoutInteraction.Mode.Carry,"sphere lift "+grip.Status);
        for(int j=0;j<60;j++){var rig=player.GetComponent<ScoutPose>().Rig;rig.Reset();grip.Animate(rig,0,.02f);Sim(1);}
        Require(!grip.Lifting&&grip.OneHanded&&ball.position.y<1.5f,"sphere in one hand");
        var heldShape=ball.GetComponent<SphereCollider>();
        Require(Physics.GetIgnoreCollision(cc,heldShape),"own ball cannot block carrier");
        // Place a lip over the outside of the player's right shoulder and step
        // down. Only the ball's old offset would cross it.
        var lip=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var basePos=player.position;
        lip.transform.position=basePos+player.right*.78f+Vector3.up*.9f;
        lip.transform.localScale=new Vector3(1,1,2);
        lip.SetActive(false);
        var handRig=player.GetComponent<ScoutPose>().Rig;
        cc.Move(Vector3.up*1.4f);handRig.Reset();grip.Animate(handRig,0,.02f);
        lip.SetActive(true);Physics.SyncTransforms();
        for(int i=0;i<14;i++){
            cc.Move(Vector3.down*.1f);handRig.Reset();grip.Animate(handRig,0,.02f);
            Physics.SyncTransforms();
            Require(grip.OneHanded&&!grip.Lifting&&grip.Status.Length==0,"keep ball while descending");
            Require(!Physics.ComputePenetration(heldShape,ball.position,ball.rotation,lip.GetComponent<BoxCollider>(),
                lip.transform.position,lip.transform.rotation,out _,out _),"clear wall while descending");
        }
        Require(Mathf.Abs(ball.position.y-player.position.y-1.16f)<.04f,"ball follows fall");
        Require(grip.Travel(-player.right,.02f).sqrMagnitude>0,"move away without dropping");
        lip.SetActive(false);Object.Destroy(lip);
        for(int i=0;i<12;i++){handRig.Reset();grip.Animate(handRig,0,.02f);}
        grip.CancelCarry();
        Require(!grip.Busy&&!ball.isKinematic,"return ball");
        Require(!Physics.GetIgnoreCollision(cc,heldShape),"return restores player collision");
        ball.position=player.position+player.right*2+Vector3.up*.21f;
        // Keep the test isolated from the tilted test frame and its leaves.
        var testLeaf=GameObject.CreatePrimitive(PrimitiveType.Cube);
        testLeaf.transform.position=player.position+new Vector3(.26f,1.1f,-.85f);
        testLeaf.GetComponent<BoxCollider>().size=new Vector3(1,2,.07f);
        var testBody=testLeaf.AddComponent<Rigidbody>();
        testBody.mass=9;testBody.useGravity=false;
        var hinge=testLeaf.AddComponent<HingeJoint>();hinge.axis=Vector3.up;hinge.anchor=Vector3.right*.5f;
        testLeaf.AddComponent<HandDoor>();Physics.SyncTransforms();
        grip.Cycle(Vector3.back);
        Require(grip.GrippingDoor&&!grip.OneHanded&&!grip.CanHop,"empty-handed F grip on hinge");
        DoorSteps(Vector3.back,22);
        Require(Quaternion.Angle(testBody.rotation,Quaternion.identity)>8&&grip.GrippingDoor,"pull hinge");
        grip.CancelCarry();
        Require(!grip.Busy&&!grip.GrippingDoor,"release hinge");
        testLeaf.SetActive(false);Object.Destroy(testLeaf);
        Debug.Log("QUICK DOOR PASS");
        Debug.Log("CONTACT PASS");
        float Kick(float speed){
            cc.enabled=false;player.position=new Vector3(-8,.03f,-11);cc.enabled=true;
            ball.position=new Vector3(-8,.21f,-11.55f);ball.velocity=ball.angularVelocity=Vector3.zero;
            Physics.SyncTransforms();
            for(int i=0;i<6;i++){motion.MoveBody(Vector3.back*speed*.02f,.02f);motion.ApplyPush();Sim(1);}
            Debug.Log("KPOS "+player.position+" "+ball.position+" "+ball.velocity);
            return -ball.velocity.z;
        }
        var walk=Kick(2.45f);var run=Kick(6.6f);
        Debug.Log("KICK "+walk+" "+run);
        Require(walk>0&&run>walk,"kick speed");
        loco.Change(1,true);
        lid.rotation=Quaternion.identity;lid.position=player.position+Vector3.up*1.55f;
        lid.velocity=lid.angularVelocity=Vector3.zero;Physics.SyncTransforms();
        Require(!loco.Change(0),"lid overhead");
        for(int i=0;i<30;i++){loco.PressUp(.02f);Sim(1);}
        Debug.Log("HEAD "+lid.position+" stance "+loco.stance);
        Require(loco.stance==0,"raise lid");
        loco.Change(0,true);
        var cart=GameObject.Find("Cart").GetComponent<Rigidbody>();
        var crate=Object.FindObjectsOfType<Rigidbody>().Single(b=>b.name=="Crate");
        foreach(var platform in new[]{cart,crate}){
            foreach(int sign in new[]{1,-1}){
                cc.enabled=false;
                platform.rotation=Quaternion.Euler(0,180,0);
                platform.position=new Vector3(platform==cart?6:10,.02f,-17.10f);
                platform.velocity=platform.angularVelocity=Vector3.zero;
                Physics.SyncTransforms();Sim(24);
                var deck=platform.GetComponent<BoxCollider>().bounds;
                player.rotation=Quaternion.Euler(0,180,0);
                player.position=new Vector3(deck.center.x,deck.max.y+.03f,deck.center.z);
                cc.enabled=true;Physics.SyncTransforms();
                camera.transform.SetPositionAndRotation(player.position+Vector3.up*1.55f,player.rotation);
                h.Enter();motion.FollowSupport(true);
                Require(ScoutContact.Floor(player,out _)==platform,"ride "+platform.name);
                var from=platform.position;var rider=player.position;
                Require(h.Pin(new Ray(rider+Vector3.up*1.25f,Vector3.back)),"pin wall "+platform.name);
                h.Pull(0,Vector2.up*sign);
                for(int j=0;j<19;j++){motion.ApplyWeight();Sim(1);h.Move(Vector3.zero,.02f);}
                float distance=platform.position.z-from.z;
                Debug.Log("RIDE "+platform.name+" "+sign+" "+distance+" rider "+(player.position.z-rider.z));
                Require(distance*sign>.018f&&Mathf.Abs(player.position.z-rider.z-distance)<.04f,"wall reaction "+platform.name);
                h.Exit();
            }
        }
        Debug.Log("HANDS PASS");
    }
}
