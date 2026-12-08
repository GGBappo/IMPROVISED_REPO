using UnityEngine;

public class PingPongDeadZone : MonoBehaviour
{
    public void OnTriggerEnter(Collider other)
    {
        DraggableBall ball = other.GetComponentInParent<DraggableBall>();
        if (ball == null)
        {
            return;
        }

        ball.RegisterMissedShot();
    }
}
