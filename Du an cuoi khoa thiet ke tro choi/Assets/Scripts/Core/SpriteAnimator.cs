using System;
using UnityEngine;

[Serializable]
public class MapMonsterAnimSet
{
    public string mapName;

    [Header("Quái Thường / Elite")]
    public Sprite[] idleFrames;
    public Sprite[] moveFrames;
    public Sprite[] attackFrames;
    public Sprite[] defeatFrames;

    [Header("Boss Cuối Riêng Của Map (Bỏ trống sẽ dùng bộ trên)")]
    public Sprite[] bossIdleFrames;
    public Sprite[] bossMoveFrames;
    public Sprite[] bossCastSkillFrames;
    public Sprite[] bossDefeatFrames;
}

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteAnimator : MonoBehaviour
{
    [Header("Cấu hình bộ Animation cho 5 Map (0 -> 4)")]
    [SerializeField] private MapMonsterAnimSet[] mapThemes = new MapMonsterAnimSet[5];

    [Header("Bộ Frame Mặc Định Dự Phòng (Nếu Map chưa gán)")]
    [SerializeField] private Sprite[] fallbackIdleFrames;
    [SerializeField] private Sprite[] fallbackMoveFrames;
    [SerializeField] private Sprite[] fallbackAttackFrames;
    [SerializeField] private Sprite[] fallbackDefeatFrames;

    [Header("Cấu hình FPS & Di chuyển")]
    [SerializeField] private float frameRate = 8f;
    [SerializeField] private bool autoDetectMovement = true;

    private SpriteRenderer spriteRenderer;
    private Vector3 lastPosition;
    private Vector2 lastMoveDir = Vector2.right;
    private float timer;
    private int currentFrame;
    private bool isMoving;

    private Sprite[] activeIdle;
    private Sprite[] activeMove;
    private Sprite[] activeAttack;
    private Sprite[] activeDefeat;

    private bool isPlayingOneShot = false;
    private Sprite[] oneShotFrames;
    private bool lockOnLastFrame = false;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        lastPosition = transform.position;
    }

    private void OnEnable()
    {
        lastPosition = transform.position;
        currentFrame = 0;
        timer = 0f;
        isPlayingOneShot = false;
        lockOnLastFrame = false;
        ApplyThemeForCurrentMap(false);
    }

    /// <summary>
    /// Nạp đúng bộ Sprite Animation theo Map đang chọn (0..4) và vai trò (Thường/Elite vs Boss).
    /// </summary>
    public void ApplyThemeForCurrentMap(bool isBoss)
    {
        activeIdle = fallbackIdleFrames;
        activeMove = fallbackMoveFrames;
        activeAttack = fallbackAttackFrames;
        activeDefeat = fallbackDefeatFrames;

        if (mapThemes != null && mapThemes.Length > 0)
        {
            int mapIdx = Mathf.Clamp(PlayerProgressStore.SelectedMapIndex, 0, mapThemes.Length - 1);
            MapMonsterAnimSet theme = mapThemes[mapIdx];
            if (theme != null)
            {
                if (isBoss)
                {
                    activeIdle = GetValidArray(theme.bossIdleFrames, theme.idleFrames, fallbackIdleFrames);
                    activeMove = GetValidArray(theme.bossMoveFrames, theme.moveFrames, fallbackMoveFrames);
                    activeAttack = GetValidArray(theme.bossCastSkillFrames, theme.attackFrames, fallbackAttackFrames);
                    activeDefeat = GetValidArray(theme.bossDefeatFrames, theme.defeatFrames, fallbackDefeatFrames);
                }
                else
                {
                    activeIdle = GetValidArray(theme.idleFrames, fallbackIdleFrames);
                    activeMove = GetValidArray(theme.moveFrames, fallbackMoveFrames);
                    activeAttack = GetValidArray(theme.attackFrames, fallbackAttackFrames);
                    activeDefeat = GetValidArray(theme.defeatFrames, fallbackDefeatFrames);
                }
            }
        }

        isPlayingOneShot = false;
        lockOnLastFrame = false;
        currentFrame = 0;
        timer = 0f;

        Sprite[] startSet = GetValidArray(activeMove, activeIdle);
        if (spriteRenderer != null && startSet != null && startSet.Length > 0 && startSet[0] != null)
            spriteRenderer.sprite = startSet[0];
    }

    public void PlayAttackOnce()
    {
        Sprite[] atk = GetValidArray(activeAttack);
        if (atk == null || atk.Length == 0) return;

        oneShotFrames = atk;
        isPlayingOneShot = true;
        lockOnLastFrame = false;
        currentFrame = 0;
        timer = 0f;
    }

    public void PlayDefeatOnce()
    {
        Sprite[] def = GetValidArray(activeDefeat);
        if (def == null || def.Length == 0) return;

        oneShotFrames = def;
        isPlayingOneShot = true;
        lockOnLastFrame = true;
        currentFrame = 0;
        timer = 0f;
    }

    private void Update()
    {
        if (autoDetectMovement)
        {
            Vector3 delta = transform.position - lastPosition;
            isMoving = delta.sqrMagnitude > 0.00001f;
            if (isMoving)
                lastMoveDir = ((Vector2)delta).normalized;
            lastPosition = transform.position;
        }

        if (spriteRenderer != null && Mathf.Abs(lastMoveDir.x) > 0.01f)
        {
            spriteRenderer.flipY = false;
            spriteRenderer.flipX = lastMoveDir.x < 0f;
        }

        Sprite[] frames = isPlayingOneShot
            ? oneShotFrames
            : (isMoving ? GetValidArray(activeMove, activeIdle) : GetValidArray(activeIdle, activeMove));

        if (frames == null || frames.Length == 0) return;

        timer += Time.deltaTime;
        float frameDuration = 1f / Mathf.Max(1f, frameRate);

        if (timer >= frameDuration)
        {
            timer -= frameDuration;

            if (isPlayingOneShot)
            {
                if (currentFrame + 1 >= frames.Length)
                {
                    if (lockOnLastFrame)
                        currentFrame = frames.Length - 1;
                    else
                    {
                        isPlayingOneShot = false;
                        currentFrame = 0;
                    }
                }
                else
                {
                    currentFrame++;
                }
            }
            else
            {
                currentFrame = (currentFrame + 1) % frames.Length;
            }

            if (spriteRenderer != null && frames[currentFrame] != null)
                spriteRenderer.sprite = frames[currentFrame];
        }
    }

    public void SetDirectionAndMoving(Vector2 dir, bool moving)
    {
        autoDetectMovement = false;
        isMoving = moving;
        if (dir.sqrMagnitude > 0.001f) lastMoveDir = dir.normalized;
    }

    private Sprite[] GetValidArray(params Sprite[][] candidates)
    {
        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i] != null && candidates[i].Length > 0)
                return candidates[i];
        }
        return null;
    }
}