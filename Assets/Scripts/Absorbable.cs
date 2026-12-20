using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class Absorbable : MonoBehaviour
{
    [SerializeField, Min(1)] private int requiredSize = 5;
    [SerializeField, Min(0)] private int growth = 1;
    [SerializeField] private bool becomesSnowball;
    [SerializeField] private AudioClip absorbClip;
    [SerializeField, Range(0f, 1f)] private float absorbVolume = 1f;

    public int RequiredSize => requiredSize;

    private SphereCollider contactSphere;

    private void Awake() => contactSphere = GetComponent<SphereCollider>();

    public bool TryAbsorb(Player player)
    {
        if (!isActiveAndEnabled || player.Size < requiredSize)
            return false;

        Vector3 scale = transform.lossyScale;
        float largestScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        float reach = player.Radius + contactSphere.radius * largestScale;
        Vector3 center = transform.TransformPoint(contactSphere.center);
        if ((player.Center - center).sqrMagnitude > reach * reach)
            return false;

        player.Absorb(growth, becomesSnowball);
        if (absorbClip != null && absorbVolume > 0f)
        {
            // Keep the sound playing when the pickup disappears or a goal star loads the next scene.
            GameObject sound = new("Absorb Sound");
            DontDestroyOnLoad(sound);
            AudioSource source = sound.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = absorbClip;
            source.volume = absorbVolume;
            source.Play();
            Destroy(sound, absorbClip.length);
        }

        gameObject.SetActive(false);
        return true;
    }
}
