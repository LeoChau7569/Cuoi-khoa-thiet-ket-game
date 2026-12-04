using System;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public class CharacterVisualEntry
{
    public string characterName;
    [Tooltip("Kéo file p1_Controller, p2_Controller... sinh từ GridAnimationBaker vào đây")]
    public RuntimeAnimatorController animatorController;
    [Tooltip("Chiều cao thực tế ngoài thế giới (mặc định 2.2f cho ảnh 4x4)")]
    public float targetWorldHeight = 2.2f;
}

[RequireComponent(typeof(Animator))]
public class CharacterVisualSelector : MonoBehaviour
{
    [Header("4 Nhân Vật (0: p1, 1: p2, 2: p3, 3: p4)")]
    [SerializeField] private CharacterVisualEntry[] characterVisuals = new CharacterVisualEntry[4];

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb2d;
    private Vector3 lastPosition;
    private Vector2 lastMoveDir = Vector2.down;
    private float activeTargetHeight = 2.2f;
    private float stopGraceTimer = 0f;

    private int hashDown;
    private int hashRight;
    private int hashLeft;
    private int hashUp;
    private int currentPlayingHash;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        rb2d = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();

        if (TryGetComponent(out SpriteAnimator legacyAnim))
            legacyAnim.enabled = false;

        lastPosition = transform.position;
        ApplySelectedCharacterVisual();
    }

    public void ApplySelectedCharacterVisual()
    {
        if (characterVisuals == null || characterVisuals.Length == 0) return;

        int charIdx = Mathf.Clamp(PlayerProgressStore.SelectedCharacterIndex, 0, characterVisuals.Length - 1);
        if (!PlayerProgressStore.IsCharacterUnlocked(charIdx))
            charIdx = 0;

        CharacterVisualEntry entry = characterVisuals[charIdx];
        if (entry == null) return;

        activeTargetHeight = entry.targetWorldHeight > 0.1f ? entry.targetWorldHeight : 2.2f;

        if (animator != null && entry.animatorController != null)
        {
            animator.enabled = true;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.runtimeAnimatorController = entry.animatorController;
            ResolveDirectionHashes(entry.animatorController);
            animator.Rebind();
            animator.Update(0f);

            currentPlayingHash = hashDown;
            if (currentPlayingHash != 0)
            {
                animator.Play(currentPlayingHash, 0, 0f);
                animator.speed = 0f;
            }
        }

        NormalizeWorldScale();
    }

    private void ResolveDirectionHashes(RuntimeAnimatorController ctrl)
    {
        hashDown = hashRight = hashLeft = hashUp = 0;
        if (ctrl == null) return;

        AnimationClip[] clips = ctrl.animationClips;
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] == null) continue;
            string n = clips[i].name;
            string lower = n.ToLowerInvariant();
            int h = Animator.StringToHash(n);

            if (lower.Contains("down")) hashDown = h;
            else if (lower.Contains("right")) hashRight = h;
            else if (lower.Contains("left")) hashLeft = h;
            else if (lower.Contains("up")) hashUp = h;
        }

        if (hashDown == 0 && clips.Length > 0 && clips[0] != null)
            hashDown = Animator.StringToHash(clips[0].name);
        if (hashRight == 0) hashRight = hashDown;
        if (hashLeft == 0) hashLeft = hashRight;
        if (hashUp == 0) hashUp = hashDown;
    }

    private Vector2 ReadMoveInput()
    {
        Vector2 input = Vector2.zero;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
        }
        return input;
    }

    private void LateUpdate()
    {
        if (animator == null || !animator.enabled || animator.runtimeAnimatorController == null) return;

        // Khóa flipX = false vì 4 hướng đã có clip riêng (Move_Down, Move_Right, Move_Left, Move_Up)
        if (spriteRenderer != null)
            spriteRenderer.flipX = false;

        Vector2 rawInput = ReadMoveInput();
        Vector2 vel = rb2d != null ? rb2d.linearVelocity : Vector2.zero;
        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;

        bool hasMovementSignal = rawInput.sqrMagnitude > 0.01f
            || vel.sqrMagnitude > 0.05f
            || delta.sqrMagnitude > 0.00001f;

        if (hasMovementSignal)
        {
            stopGraceTimer = 0.08f;
            Vector2 dir = rawInput.sqrMagnitude > 0.01f
                ? rawInput.normalized
                : (vel.sqrMagnitude > 0.05f ? vel.normalized : ((Vector2)delta).normalized);
            if (dir.sqrMagnitude > 0.001f)
                lastMoveDir = dir;
        }
        else
        {
            stopGraceTimer -= Time.deltaTime;
        }

        bool isMoving = stopGraceTimer > 0f;

        int targetHash = ResolveTargetHash(lastMoveDir);
        if (targetHash != 0 && targetHash != currentPlayingHash)
        {
            currentPlayingHash = targetHash;
            animator.Play(currentPlayingHash, 0, 0f);
        }

        if (isMoving)
        {
            animator.speed = 1f;
            // Dự phòng nếu clip .anim chưa bật Loop Time: tự lặp lại khi chạy hết 1 chu kỳ
            AnimatorStateInfo st = animator.GetCurrentAnimatorStateInfo(0);
            if (st.normalizedTime >= 0.99f && currentPlayingHash != 0)
                animator.Play(currentPlayingHash, 0, 0f);
        }
        else
        {
            if (animator.speed > 0f && currentPlayingHash != 0)
            {
                animator.Play(currentPlayingHash, 0, 0f);
                animator.speed = 0f;
            }
        }

        NormalizeWorldScale();
    }

    private int ResolveTargetHash(Vector2 dir)
    {
        if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y) * 0.85f)
            return dir.x >= 0f ? hashRight : hashLeft;
        return dir.y > 0f ? hashUp : hashDown;
    }

    private void NormalizeWorldScale()
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null) return;
        float spriteH = spriteRenderer.sprite.rect.height / spriteRenderer.sprite.pixelsPerUnit;
        if (spriteH > 0.001f)
        {
            float s = activeTargetHeight / spriteH;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}