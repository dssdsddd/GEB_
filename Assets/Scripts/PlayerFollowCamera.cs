using UnityEngine;

[RequireComponent(typeof(Camera))]
public class PlayerFollowCamera : MonoBehaviour
{
    [SerializeField] private Player target;
    [SerializeField] private Vector3 offset = new(0f, 3.24f, -8.1f);
    [SerializeField] private Vector3 viewAngles = new(17f, 0f, 0f);

    private Quaternion heading = Quaternion.identity;

    private void Awake()
    {
        if (target != null)
            heading = Quaternion.Euler(0f, target.transform.eulerAngles.y, 0f);
    }

    public Vector2 ToWorldDirection(Vector2 input)
    {
        Vector3 direction = heading * new Vector3(input.x, 0f, input.y);
        return new Vector2(direction.x, direction.z);
    }

    private void LateUpdate()
    {
        if (target != null)
            transform.SetPositionAndRotation(target.Center + heading * offset, heading * Quaternion.Euler(viewAngles));
    }
}
