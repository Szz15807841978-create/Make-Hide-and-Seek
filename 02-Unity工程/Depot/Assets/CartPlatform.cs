using UnityEngine;

// The deck carries loose bodies through surface friction. Keep them independent of the cart hierarchy.
public sealed class CartPlatform : MonoBehaviour {
    public BoxCollider deck;
    public const float DeckY=.273f;
    public Vector3 Landing => transform.TransformPoint(new Vector3(0,DeckY,.067f));
    readonly SupportedLoad cargo=new SupportedLoad();
    public bool Loaded {get{cargo.Measure(GetComponent<Rigidbody>());return cargo.Loaded;}}
    void Awake(){
        var rb=GetComponent<Rigidbody>();
        rb.constraints=RigidbodyConstraints.None;
        rb.centerOfMass=new Vector3(0,.155f,0);
        rb.angularDrag=3;
    }
}

