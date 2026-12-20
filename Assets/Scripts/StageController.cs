using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class StageController : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private PlayerFollowCamera followCamera;
    [SerializeField] private Transform pickupRoot;
    [SerializeField, Tooltip("맵에 배치한 Goal Star 오브젝트를 모두 등록합니다.")]
    private Absorbable[] goalStars = Array.Empty<Absorbable>();
    [SerializeField, Min(1), Tooltip("클리어에 필요한 별 개수입니다. 등록한 별 개수 이내로 설정하세요.")]
    private int requiredStars = 1;
    [SerializeField] private Transform enemyRoot;
    [SerializeField] private StageHud hud;
    [SerializeField] private bool hasObjective = true;
    [SerializeField] private string nextScene;
    [SerializeField, Min(1f)] private float timeLimit = 90f;

    [Header("Background Music")]
    [SerializeField] private AudioClip backgroundMusicClip;
    [SerializeField, Range(0f, 1f)] private float backgroundMusicVolume = 1f;

    private Absorbable[] pickups;
    private EnemyA[] enemies;
    private int collectedStars;
    private float remaining;
    private bool started;
    private string result;
    private AudioSource backgroundMusicAudio;

#if UNITY_EDITOR
    private void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall -= RefreshObjectivePreview;
        UnityEditor.EditorApplication.delayCall += RefreshObjectivePreview;
    }

    private void RefreshObjectivePreview()
    {
        if (this != null && gameObject.scene.IsValid() && hud != null)
            hud.RefreshObjective(hasObjective, collectedStars, requiredStars);
    }
#endif

    private void Start()
    {
        pickups = pickupRoot != null ? pickupRoot.GetComponentsInChildren<Absorbable>() : Array.Empty<Absorbable>();
        pickups = Array.FindAll(pickups, pickup => Array.IndexOf(goalStars, pickup) < 0);
        Array.Sort(pickups, (first, second) => first.RequiredSize.CompareTo(second.RequiredSize));
        enemies = enemyRoot != null ? enemyRoot.GetComponentsInChildren<EnemyA>() : Array.Empty<EnemyA>();
        remaining = timeLimit;
        RefreshHud();

        if (backgroundMusicClip != null)
        {
            backgroundMusicAudio = gameObject.AddComponent<AudioSource>();
            backgroundMusicAudio.playOnAwake = false;
            backgroundMusicAudio.loop = true;
            backgroundMusicAudio.clip = backgroundMusicClip;
            backgroundMusicAudio.volume = backgroundMusicVolume;
            backgroundMusicAudio.Play();
        }
    }

    private void Update()
    {
        if (backgroundMusicAudio != null)
            backgroundMusicAudio.volume = backgroundMusicVolume;

        Keyboard keys = Keyboard.current;
        if (keys == null)
            return;

        if (keys.rKey.wasPressedThisFrame)
        {
            Restart();
            return;
        }

        if (result != null)
            return;

        Vector2 direction = new(
            Axis(keys.dKey.isPressed || keys.rightArrowKey.isPressed, keys.aKey.isPressed || keys.leftArrowKey.isPressed),
            Axis(keys.wKey.isPressed || keys.upArrowKey.isPressed, keys.sKey.isPressed || keys.downArrowKey.isPressed));
        bool jump = keys.spaceKey.wasPressedThisFrame;
        bool attack = keys.fKey.wasPressedThisFrame;
        started |= direction != Vector2.zero || jump || attack;
        if (!started)
            return;

        direction.Normalize();
        if (followCamera != null)
            direction = followCamera.ToWorldDirection(direction);

        RunFrame(direction, jump, attack, Time.deltaTime);
        RefreshHud();
    }

    private void RunFrame(Vector2 direction, bool jump, bool attack, float delta)
    {
        if (hasObjective)
        {
            remaining = Mathf.Max(0f, remaining - delta);
            if (remaining <= 0f)
            {
                Finish("시간 초과");
                return;
            }
        }

        player.Step(direction, jump, delta);
        foreach (Absorbable pickup in pickups)
            pickup.TryAbsorb(player);

        if (hasObjective && CollectGoalStars())
        {
            player.RefreshAppearance();
            Finish("스테이지 클리어!");
            if (!string.IsNullOrEmpty(nextScene))
                SceneManager.LoadSceneAsync(nextScene);
            return;
        }

        if (attack)
            player.TryAttack(enemies);
        foreach (EnemyA enemy in enemies)
        {
            enemy.Step(player, delta);
            if (player.IsDefeated)
            {
                player.RefreshAppearance();
                Finish("게임 오버");
                return;
            }
        }

        player.RefreshAppearance();
    }

    private bool CollectGoalStars()
    {
        foreach (Absorbable star in goalStars)
        {
            if (star == null || !star.TryAbsorb(player))
                continue;

            collectedStars++;
            if (collectedStars >= requiredStars)
                return true;
        }

        return false;
    }

    private void Finish(string message)
    {
        result = message;
        player.StopRollingSound();
        player.ClearAttackEffect();
    }

    private void RefreshHud()
    {
        if (hud != null)
            hud.Refresh(remaining, player, hasObjective, collectedStars, requiredStars, started, result);
    }

    private void Restart()
    {
        Scene scene = gameObject.scene;
#if UNITY_EDITOR
        if (scene.buildIndex < 0)
        {
            if (!string.IsNullOrEmpty(scene.path))
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneManager.LoadScene(scene.buildIndex);
    }

    private static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);
}
