using UnityEngine;

// Slot 1 is the permanent tool slot. Loose props keep their original GameObject,
// collider, material, scale and mass while hidden in the other three slots.
public sealed class ScoutBackpack {
    public const int Capacity=4;
    readonly Rigidbody[] slots=new Rigidbody[Capacity];
    readonly float[] radii=new float[Capacity];
    readonly Vector3[] centers=new Vector3[Capacity];
    public bool Open {get;private set;}
    string note="";
    int pending=-1;
    public Rigidbody Item(int slot)=>slot>0&&slot<Capacity?slots[slot]:null;
    public float Mass {
        get {
            float total=0;
            for(int i=1;i<Capacity;i++)if(slots[i])total+=slots[i].mass;
            return total;
        }
    }
    public void Show(){Open=true;pending=-1;note="";}
    public void Close(){Open=false;pending=-1;}
    public void Notify(string text){note=text;}
    public int Choice(){
        int selected=pending;pending=-1;
        for(int i=0;i<Capacity;i++)
            if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))return i;
        return selected;
    }
    public bool Transfer(int slot,ScoutInteraction action,Vector3 forward){
        if(slot<=0||slot>=Capacity)return false;
        if(!slots[slot]){
            if(!action.TryStow(out var item,out var center,out float size)){
                note=action.Busy?"Only loose, unstacked small items fit.":"Pick up a small item with F twice first.";
                return false;
            }
            slots[slot]=item;centers[slot]=center;radii[slot]=size;
            return true;
        }
        if(action.Busy){note="Choose an empty slot or put down the carried item.";return false;}
        var player=action.transform;
        var start=player.position+Vector3.up*1.05f;
        var end=start+Vector3.ProjectOnPlane(forward,Vector3.up).normalized*.82f;
        float radius=radii[slot]+.012f;
        if(!Physics.Raycast(end,Vector3.down,out var floor,1.55f,~0,QueryTriggerInteraction.Ignore)||
            floor.normal.y<.94f||floor.collider.transform.IsChildOf(player)||floor.point.y>player.position.y+.45f){
            note="No level landing spot ahead.";return false;
        }
        var place=floor.point+Vector3.up*(radius+.035f);
        if(!Free(start,end)||!Free(end,place)){
            note="Path blocked. Turn toward open space.";return false;
        }
        var rb=slots[slot];
        rb.transform.position=place-rb.transform.rotation*centers[slot];
        rb.gameObject.SetActive(true);
        rb.position=rb.transform.position;
        rb.velocity=rb.angularVelocity=Vector3.zero;rb.WakeUp();
        slots[slot]=null;
        return true;
        bool Free(Vector3 a,Vector3 b){
            foreach(var c in Physics.OverlapCapsule(a,b,radius,~0,QueryTriggerInteraction.Ignore))
                if(!c.transform.IsChildOf(player))return false;
            return true;
        }
    }
    public void Draw(ScoutInteraction action,bool equipped){
        float w=Mathf.Min(570,Screen.width-24),h=264;
        var frame=new Rect((Screen.width-w)*.5f,(Screen.height-h)*.5f,w,h);
        var old=GUI.color;var background=GUI.backgroundColor;
        GUI.color=new Color(.02f,.045f,.06f,.94f);
        GUI.DrawTexture(frame,Texture2D.whiteTexture);
        GUI.color=new Color(.96f,.71f,.25f);
        GUI.DrawTexture(new Rect(frame.x,frame.y,w,3),Texture2D.whiteTexture);
        GUI.BeginGroup(frame);
        GUI.Label(new Rect(20,15,w-36,26),"BACKPACK     /     "+Mass.ToString("0.##")+" kg cargo");
        GUI.color=Color.white;
        GUI.Label(new Rect(20,43,w-36,24),action.OneHanded?"In hand    "+action.Target:"Select a slot with the mouse or keys 1 - 4");
        float width=(w-62)/4;
        for(int i=0;i<Capacity;i++){
            var rb=slots[i];
            string label=i==0?"Crowbar":rb?rb.name:"Empty";
            string verb=i==0?(equipped?"Stow tool":"Take in hand"):rb?rb.mass.ToString("0.##")+" kg  /  Place":action.OneHanded?"Store":"-";
            GUI.backgroundColor=i==0?new Color(1,.65f,.18f):rb?new Color(.22f,.78f,.72f):new Color(.46f,.55f,.6f);
            if(GUI.Button(new Rect(19+i*(width+8),79,width,96),(i+1)+"\n"+label+"\n"+verb))pending=i;
        }
        GUI.backgroundColor=background;
        GUI.color=note.Length>0?new Color(1,.75f,.38f):new Color(.75f,.9f,.9f);
        GUI.Label(new Rect(20,186,w-36,40),note.Length>0?note:"Slot 1   Tool       Slots 2 - 4   Store held item / place on ground");
        GUI.color=Color.white;
        if(GUI.Button(new Rect(w-134,221,114,28),"Tab / Esc   Close"))pending=-2;
        GUI.EndGroup();
        GUI.color=old;
    }
}
