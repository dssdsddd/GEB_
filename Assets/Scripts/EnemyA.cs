using UnityEngine;

public class EnemyA : MonoBehaviour
{
    private const float StepHeight = 0.35f;
    private const float SpawnGroundSearch = 1.5f;
    private static readonly float[] DetourAngles = { 30f, 60f, 90f, 120f };

    [SerializeField, Min(0f)] private float sightRange = 6.5f;
    [SerializeField, Min(0f)] private float speed = 3.4f;
    [SerializeField, Min(0.01f)] private float radius = 0.48f;
    [SerializeField, Min(1)] private int contactDamage = 1;

    private bool alerted;
    private bool placedOnGround;
    private float detourSide = 1f;
    private Vector3 Center => transform.position + Vector3.up * radius;

    public void Step(Player player, float delta)
    {
        if (!isActiveAndEnabled)
            return;

        Vector3 position = transform.position;
        Vector3 destination = player.Center;
        destination.y = position.y;
        Vector3 offset = destination - position;
        alerted |= offset.sqrMagnitude <= sightRange * sightRange;
        if (!alerted)
            return;

        if (!placedOnGround && player.TryPlaceOnLevel(ref position, position.y, SpawnGroundSearch))
        {
            transform.position = position;
            placedOnGround = true;
        }

        Vector3 movement = Vector3.ClampMagnitude(offset, speed * delta);
        if (movement.sqrMagnitude > 0f && TryChase(player, position, movement, out Vector3 nextPosition))
        {
            transform.position = nextPosition;
            Vector3 facing = Vector3.ProjectOnPlane(position - nextPosition, Vector3.up);
            if (facing.sqrMagnitude > 0f)
                transform.rotation = Quaternion.LookRotation(facing);
        }
        if (InReach(player.Center, player.Radius))
            player.TakeHit(contactDamage);
    }

    private bool TryChase(Player player, Vector3 position, Vector3 movement, out Vector3 nextPosition)
    {
        if (TryMove(player, position, movement, out nextPosition))
            return true;

        float side = detourSide;
        for (int attempt = 0; attempt < 2; attempt++, side = -side)
        {
            foreach (float angle in DetourAngles)
            {
                Vector3 alternate = Quaternion.AngleAxis(side * angle, Vector3.up) * movement;
                if (!TryMove(player, position, alternate, out nextPosition))
                    continue;

                detourSide = side;
                return true;
            }
        }
        return false;
    }

    private bool TryMove(Player player, Vector3 position, Vector3 movement, out Vector3 nextPosition)
    {
        nextPosition = position + movement;
        Vector3 centerOffset = Vector3.up * radius;
        return player.TryPlaceOnLevel(ref nextPosition, position.y, StepHeight) &&
            !player.IsBlockedByObstacle(position + centerOffset, nextPosition + centerOffset, radius);
    }

    public void ReceiveAttack(Vector3 center, float reach)
    {
        if (isActiveAndEnabled && InReach(center, reach))
            gameObject.SetActive(false);
    }

    private bool InReach(Vector3 point, float reach)
    {
        float distance = reach + radius;
        return (Center - point).sqrMagnitude <= distance * distance;
    }
}
