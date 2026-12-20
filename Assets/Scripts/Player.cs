using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class Player : MonoBehaviour
{
    [SerializeField, Min(1)] private int initialSize = 5;
    [SerializeField, Min(0f)] private float moveSpeed = 5.6f;
    [Min(0f)] public float jumpStrength = 6.0f;
    [SerializeField, Min(0f), Tooltip("눈덩이 형태일 때 기본 점프력에 더하는 값입니다.")]
    private float snowballJumpBonus = 2f;
    [SerializeField] private BoxCollider arenaGround;
    [SerializeField] private Transform levelGround;
    [SerializeField] private Transform structureRoot;
    [SerializeField] private Material snowMaterial;
    [SerializeField] private Transform attackEffect;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip rollClip;
    [SerializeField, Range(0f, 1f)] private float rollVolume = 1f;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField, Range(0f, 1f)] private float jumpVolume = 1f;
    [SerializeField] private AudioClip landingClip;
    [SerializeField, Range(0f, 1f)] private float landingVolume = 1f;
    [SerializeField] private AudioClip treeBreakClip;
    [SerializeField, Range(0f, 1f)] private float treeBreakVolume = 1f;

    private const int ReferenceSize = 5;
    private const int TreeAndGiftContactSize = 20;
    private const int FootrestContactSize = 50;
    private const int JumpCost = 2;
    private const int AttackCost = 1;
    private const float AttackRange = 0.85f;
    private const float AttackDuration = 0.45f;
    private const float AttackEffectThreshold = 0.28f;

    public int Size { get; private set; }
    public bool IsDefeated { get; private set; }
    public bool IsSnowball { get; private set; }
    public float Radius => initialRadius * SizeScale;
    public bool IsInvulnerable => damageCooldown > 0f;
    public bool IsGrounded => jumpHeight <= 0f;
    public Vector3 Center
    {
        get => transform.TransformPoint(bodyCenter);
        private set => transform.position = value - transform.TransformVector(bodyCenter);
    }

    private float SizeScale => Mathf.Sqrt((0.27f + Size * 0.023f) / (0.27f + ReferenceSize * 0.023f));
    private float CurrentMoveSpeed => moveSpeed / Mathf.Sqrt(SizeScale);

    private float groundHeight;
    private bool groundedOnObstacle;
    private bool jumpCostPending;
    private float spawnHeightOffset;
    private float jumpHeight;
    private float verticalSpeed;
    private float damageCooldown;
    private float attackCooldown;
    private MeshRenderer bodyRenderer;
    private Material rockMaterial;
    private Vector3 bodyCenter;
    private Vector3 initialScale;
    private float initialRadius;
    private float positionedRadius;
    private MeshCollider[] levelSurfaces;
    private AudioSource rollAudio;
    private AudioSource effectsAudio;

    private void Awake()
    {
        if (rollClip != null)
        {
            rollAudio = gameObject.AddComponent<AudioSource>();
            rollAudio.playOnAwake = false;
            rollAudio.clip = rollClip;
            rollAudio.loop = true;
        }

        if (jumpClip != null || landingClip != null || treeBreakClip != null)
        {
            effectsAudio = gameObject.AddComponent<AudioSource>();
            effectsAudio.playOnAwake = false;
        }

        Size = initialSize;
        bodyRenderer = GetComponent<MeshRenderer>();
        rockMaterial = bodyRenderer.sharedMaterial;
        Bounds meshBounds = bodyRenderer.localBounds;
        bodyCenter = meshBounds.center;
        initialScale = transform.localScale;
        initialRadius = Mathf.Max(0.01f, transform.TransformVector(Vector3.up * meshBounds.extents.y).magnitude);
        Vector3 spawnCenter = Center + Vector3.up * (Radius - initialRadius);
        transform.localScale = initialScale * SizeScale;
        Center = spawnCenter;
        positionedRadius = Radius;
        groundHeight = Center.y - Radius;
        if (levelGround != null)
        {
            levelSurfaces = levelGround.GetComponentsInChildren<MeshCollider>();
            Physics.SyncTransforms();
            if (TryGetGround(Center, Center.y + 2f, 50f, out float surface))
                groundHeight = surface;
        }
        else if (arenaGround != null)
            groundHeight = arenaGround.bounds.max.y;

        spawnHeightOffset = Center.y - Radius - groundHeight;
        ClearAttackEffect();
    }

    public void Step(Vector2 direction, bool jump, float delta)
    {
        damageCooldown = Mathf.Max(0f, damageCooldown - delta);
        attackCooldown = Mathf.Max(0f, attackCooldown - delta);
        spawnHeightOffset = Mathf.MoveTowards(spawnHeightOffset, 0f, 5f * delta);
        UpdateJump(jump, delta);
        Move(direction, delta);
        if (IsGrounded && verticalSpeed < 0f)
        {
            if (jumpCostPending)
            {
                Size = Mathf.Max(1, Size - JumpCost);
                PlayEffect(landingClip, landingVolume);
            }
            jumpCostPending = false;
            verticalSpeed = 0f;
        }
        ShowAttackEffect(attackCooldown > AttackEffectThreshold);
    }

    private void UpdateJump(bool jump, float delta)
    {
        float currentJumpStrength = IsSnowball ? jumpStrength + snowballJumpBonus : jumpStrength;
        if (jump && IsGrounded && Size > JumpCost && currentJumpStrength > 0f)
        {
            verticalSpeed = currentJumpStrength;
            jumpCostPending = true;
            PlayEffect(jumpClip, jumpVolume);
        }

        if (IsGrounded && verticalSpeed <= 0f)
            return;

        verticalSpeed -= 16f * delta;
        jumpHeight = Mathf.Max(0f, jumpHeight + verticalSpeed * delta);
    }

    private void Move(Vector2 direction, float delta)
    {
        Vector3 previousCenter = Center;
        Vector3 position = previousCenter + new Vector3(direction.x, 0f, direction.y) * (CurrentMoveSpeed * delta);
        float nextGroundHeight = groundHeight;
        if (levelSurfaces != null)
        {
            float stepHeight = Mathf.Max(0.35f, jumpHeight);
            if (groundedOnObstacle)
            {
                if (IsGrounded && TryGetGround(position, groundHeight + stepHeight, 50f, out float lowerGround))
                    nextGroundHeight = lowerGround;
            }
            else if (TryPlaceOnLevel(ref position, groundHeight, stepHeight))
                nextGroundHeight = position.y;
            else
                position = previousCenter;
        }
        else if (arenaGround != null)
        {
            Bounds bounds = arenaGround.bounds;
            position.x = ClampToArena(position.x, bounds.min.x, bounds.max.x);
            position.z = ClampToArena(position.z, bounds.min.z, bounds.max.z);
        }

        float heightAboveGround = spawnHeightOffset + jumpHeight + Radius;
        position.y = nextGroundHeight + heightAboveGround;
        bool followingObstacle = groundedOnObstacle && IsGrounded && verticalSpeed == 0f;
        bool obstacleSupportsPosition = (followingObstacle || verticalSpeed < 0f) &&
            TryPlaceOnObstacle(ref position, previousCenter.y, followingObstacle);
        if (followingObstacle && !obstacleSupportsPosition && nextGroundHeight < groundHeight)
        {
            Vector3 obstacleHeightPosition = new(position.x, previousCenter.y, position.z);
            if (!IsBlockedByObstacle(previousCenter, obstacleHeightPosition, Radius))
            {
                jumpHeight = groundHeight - nextGroundHeight;
                groundedOnObstacle = false;
                position = obstacleHeightPosition;
            }
        }
        if (ResolvePlayerObstacle(previousCenter, position))
        {
            Vector3 verticalOnly = new(previousCenter.x, groundHeight + heightAboveGround, previousCenter.z);
            obstacleSupportsPosition = (followingObstacle || verticalSpeed < 0f) &&
                TryPlaceOnObstacle(ref verticalOnly, previousCenter.y, followingObstacle);
            position = ResolvePlayerObstacle(previousCenter, verticalOnly) ? previousCenter : verticalOnly;
            if (!obstacleSupportsPosition && followingObstacle)
                obstacleSupportsPosition = true;
        }
        else if (!obstacleSupportsPosition)
            groundHeight = nextGroundHeight;

        if (obstacleSupportsPosition)
        {
            groundHeight = position.y - Radius;
            jumpHeight = 0f;
            spawnHeightOffset = 0f;
        }
        groundedOnObstacle = obstacleSupportsPosition || (groundedOnObstacle && !IsGrounded);

        Vector3 travel = Vector3.ProjectOnPlane(position - previousCenter, Vector3.up);
        float distance = travel.magnitude;
        if (distance > 0f)
        {
            Vector3 axis = Vector3.Cross(Vector3.up, travel / distance);
            Quaternion roll = Quaternion.AngleAxis(distance / Radius * Mathf.Rad2Deg, axis);
            transform.rotation = (roll * transform.rotation).normalized;
        }

        Center = position;
        positionedRadius = Radius;
        if (rollAudio != null)
        {
            rollAudio.volume = rollVolume;
            if (IsGrounded && direction != Vector2.zero && distance > 0.0001f)
            {
                if (!rollAudio.isPlaying)
                    rollAudio.Play();
            }
            else
                StopRollingSound();
        }

        if (Size >= TreeAndGiftContactSize)
        {
            foreach (Collider contact in Physics.OverlapSphere(Center, Radius + 0.001f, Physics.DefaultRaycastLayers,
                         QueryTriggerInteraction.Ignore))
                TryRemoveStructure(contact);
        }
    }

    private bool ResolvePlayerObstacle(Vector3 from, Vector3 to)
    {
        while (TryCastAgainstObstacle(from, to, Radius, out RaycastHit hit))
        {
            if (!TryRemoveStructure(hit.collider))
                return true;
        }
        return false;
    }

    private bool TryRemoveStructure(Collider contact)
    {
        if (Size < TreeAndGiftContactSize)
            return false;

        for (Transform gift = contact.transform; gift != null; gift = gift.parent)
        {
            if (gift.name != "Gift3" && gift.name != "Gift 3")
                continue;

            gift.gameObject.SetActive(false);
            return true;
        }

        if (structureRoot == null)
            return false;

        Transform structure = contact.transform;
        while (structure != null && structure.parent != structureRoot)
            structure = structure.parent;
        if (structure == null)
            return false;

        bool isTree = structure.name.StartsWith("Tree Type", System.StringComparison.Ordinal);
        bool isFootrest = structure.name.Equals("footrest", System.StringComparison.OrdinalIgnoreCase) ||
            structure.name.StartsWith("footrest (", System.StringComparison.OrdinalIgnoreCase);
        if (!isTree && !(isFootrest && Size >= FootrestContactSize))
            return false;

        structure.gameObject.SetActive(false);
        if (isTree)
            PlayEffect(treeBreakClip, treeBreakVolume);
        return true;
    }

    private void PlayEffect(AudioClip clip, float volume)
    {
        if (effectsAudio != null && clip != null && volume > 0f)
            effectsAudio.PlayOneShot(clip, volume);
    }

    public bool IsBlockedByObstacle(Vector3 from, Vector3 to, float radius)
        => TryCastAgainstObstacle(from, to, radius, out _);

    private bool TryPlaceOnObstacle(ref Vector3 position, float previousCenterY, bool followingObstacle)
    {
        const float stepHeight = 0.35f;
        float startY = previousCenterY + (followingObstacle ? stepHeight : 0f);
        float endY = followingObstacle ? Mathf.Max(position.y, previousCenterY - stepHeight) : position.y;
        Vector3 from = new(position.x, startY, position.z);
        Vector3 to = new(position.x, endY, position.z);
        if (endY >= startY || !TryCastAgainstObstacle(from, to, Radius, out RaycastHit hit) || hit.normal.y < 0.5f)
            return false;

        position.y = startY - hit.distance + 0.01f;
        return true;
    }

    private bool TryCastAgainstObstacle(Vector3 from, Vector3 to, float radius, out RaycastHit closestHit)
    {
        closestHit = default;
        Vector3 displacement = to - from;
        float distance = displacement.magnitude;
        if (distance <= Mathf.Epsilon)
            return false;

        Vector3 direction = displacement / distance;
        float castRadius = Mathf.Max(radius - 0.01f, radius * 0.5f);
        float closestDistance = float.PositiveInfinity;
        foreach (RaycastHit hit in Physics.SphereCastAll(from, castRadius, direction, distance,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Collider collider = hit.collider;
            if (hit.distance >= closestDistance || collider == null || !collider.gameObject.activeInHierarchy ||
                collider == arenaGround || collider.transform.IsChildOf(transform))
                continue;
            if (collider is MeshCollider mesh && levelSurfaces != null && System.Array.IndexOf(levelSurfaces, mesh) >= 0)
                continue;

            closestDistance = hit.distance;
            closestHit = hit;
        }
        return closestHit.collider != null;
    }

    private bool TryGetGround(Vector3 position, float rayHeight, float distance, out float height)
    {
        height = float.NegativeInfinity;
        Ray ray = new(new Vector3(position.x, rayHeight, position.z), Vector3.down);
        foreach (MeshCollider surface in levelSurfaces)
        {
            if (surface.Raycast(ray, out RaycastHit hit, distance) && hit.normal.y >= 0.5f)
                height = Mathf.Max(height, hit.point.y);
        }
        return !float.IsNegativeInfinity(height);
    }

    public bool TryPlaceOnLevel(ref Vector3 position, float previousHeight, float stepHeight)
    {
        if (levelSurfaces == null)
            return true;

        if (!TryGetGround(position, previousHeight + stepHeight, 2f * stepHeight, out float height))
            return false;

        position.y = height;
        return true;
    }

    private float ClampToArena(float position, float min, float max)
    {
        float margin = Mathf.Min(Radius, (max - min) * 0.5f);
        return Mathf.Clamp(position, min + margin, max - margin);
    }

    public void Absorb(int growth, bool snowball)
    {
        Size += growth;
        IsSnowball |= snowball;
    }

    public void TryAttack(EnemyA[] enemies)
    {
        if (attackCooldown > 0f || Size <= AttackCost)
            return;

        attackCooldown = AttackDuration;
        float reach = Radius + AttackRange;
        if (attackEffect != null)
            attackEffect.localScale = new Vector3(reach * 2f, 0.025f, reach * 2f);

        ShowAttackEffect(true);
        foreach (EnemyA enemy in enemies)
            enemy.ReceiveAttack(Center, reach);

        Size -= AttackCost;
    }

    public void StopRollingSound()
    {
        if (rollAudio != null && rollAudio.isPlaying)
            rollAudio.Stop();
    }

    private void OnDisable() => StopRollingSound();

    public void ClearAttackEffect() => ShowAttackEffect(false);

    private void ShowAttackEffect(bool visible)
    {
        if (attackEffect == null)
            return;

        if (visible)
        {
            Vector3 center = Center;
            attackEffect.position = new Vector3(center.x, groundHeight + 0.025f, center.z);
        }
        attackEffect.gameObject.SetActive(visible);
    }

    public void TakeHit(int damage)
    {
        if (IsInvulnerable)
            return;

        if (Size == 1)
        {
            IsDefeated = true;
            return;
        }

        Size = Mathf.Max(1, Size - damage);
        damageCooldown = 2f;
    }

    public void RefreshAppearance()
    {
        bodyRenderer.enabled = !IsInvulnerable || Mathf.FloorToInt(damageCooldown * 12f) % 2 == 0;
        bodyRenderer.sharedMaterial = IsSnowball ? snowMaterial : rockMaterial;
        Vector3 center = Center;
        center.y += Radius - positionedRadius;
        positionedRadius = Radius;
        transform.localScale = initialScale * SizeScale;
        Center = center;
    }
}
