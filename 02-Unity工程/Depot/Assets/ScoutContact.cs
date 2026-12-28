using UnityEngine;

// Shared contact budget. Forces are in newtons, speeds in m/s.
public static class ScoutContact {
    public const float Strength=210f;
    public const float PushStrength=115f;
    public static Vector3 Effort(Vector3 force){
        var horizontal=Vector3.ProjectOnPlane(force,Vector3.up);
        return Vector3.ClampMagnitude(Vector3.ClampMagnitude(horizontal,PushStrength)+Vector3.up*force.y,Strength);
    }
    public static Rigidbody Floor(Transform player,out Vector3 point){
        return Floor(player,out point,out _);
    }
    public static Rigidbody Floor(Transform player,out Vector3 point,out bool rolling){
        rolling=false;
        point=player.position;
        if(!Physics.SphereCast(point+Vector3.up*.26f,.17f,Vector3.down,out var hit,.19f,~0,QueryTriggerInteraction.Ignore))return null;
        rolling=hit.collider is SphereCollider;
        point=hit.point;
        return hit.rigidbody;
    }
    public static Vector3 Limit(Rigidbody body,Vector3 at,Vector3 force,float maxSpeed,float budget){
        if(!body||body.isKinematic)return Vector3.zero;
        float speed=Vector3.Dot(body.GetPointVelocity(at),force.normalized);
        float available=body.mass*Mathf.Max(0,maxSpeed-speed)/Time.fixedDeltaTime;
        return Vector3.ClampMagnitude(force,Mathf.Min(available,budget));
    }
    public static bool VerticalDrag(Rigidbody rb){
        if(!rb||!rb.TryGetComponent<HingeJoint>(out var hinge))return true;
        var axis=rb.rotation*hinge.axis.normalized;
        return Mathf.Abs(axis.y)<.65f;
    }
}
