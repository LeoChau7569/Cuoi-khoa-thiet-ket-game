using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hình quái pixel art có hoạt ảnh (Assets/Resources/PixelArt/Enemies/&lt;id&gt;_&lt;n&gt;.png).
/// Mỗi map có quái thường / tinh anh / boss riêng; 3 loại quái đặc biệt dùng chung mọi map.
/// Chỉ đổi hình, không đụng tới chỉ số hay cách quái hoạt động.
/// </summary>
public static class PixelEnemyArt
{
    private const string Root = "PixelArt/Enemies/";

    // [map] = (thường, tinh anh, boss)
    private static readonly string[][] MapRoles =
    {
        new[] { "bat", "skeleton_knight", "lich" },            // Map 1: Hầm Ngục Cổ
        new[] { "magma_slime", "magma_golem", "magma_demon" }, // Map 2: Hang Dung Nham
    };

    private static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

    public static Sprite[] Frames(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (cache.TryGetValue(id, out Sprite[] f)) return f;
        List<Sprite> list = new List<Sprite>();
        for (int i = 0; i < 16; i++)
        {
            Sprite s = Resources.Load<Sprite>(Root + id + "_" + i);
            if (s == null) break;
            list.Add(s);
        }
        f = list.Count > 0 ? list.ToArray() : null;
        cache[id] = f;
        return f;
    }

    public static string RoleId(bool isElite, bool isBoss)
    {
        int map = Mathf.Max(0, PlayerProgressStore.SelectedMapIndex) % MapRoles.Length;
        return MapRoles[map][isBoss ? 2 : (isElite ? 1 : 0)];
    }

    /// <summary>Gán hình cho quái thường / tinh anh / boss theo map đang chơi.</summary>
    public static bool ApplyRole(SpriteRenderer sr, bool isElite, bool isBoss)
    {
        string id = RoleId(isElite, isBoss);
        // Quái thường đa dạng dần theo thời gian (hình từ gói Ninja Adventure, CC0): Tre Ma từ phút 1, Hồn Lửa từ phút 2
        if (!isElite && !isBoss)
        {
            float t = GameTimer.Instance != null ? GameTimer.Instance.ElapsedTime : 0f;
            float r = Random.value;
            if (t >= 120f && r < 0.22f && Frames("spirit") != null) id = "spirit";
            else if (t >= 60f && r < 0.45f && Frames("bamboo") != null) id = "bamboo";
        }
        return Apply(sr, id, isBoss ? id + "_cast" : null, isBoss ? 6f : 8f);
    }

    /// <summary>Gán hình cho quái đặc biệt: tank / speedster / floater.</summary>
    public static bool ApplyKind(SpriteRenderer sr, string kindId)
    {
        float fps = kindId == "speedster" ? 12f : (kindId == "tank" ? 5f : (kindId == "bomber" ? 9f : 7f));
        // Quái phun độc có 2 dạng: Cóc (tự vẽ) hoặc Bạch Tuộc (Ninja Adventure)
        if (kindId == "spitter" && Random.value < 0.5f && Frames("squid") != null) return Apply(sr, "squid", null, 8f);
        return Apply(sr, kindId, kindId == "spitter" ? "spitter_cast" : null, fps);
    }

    /// <summary>Gán bộ hình bất kỳ theo id (dùng cho trùm giữa trận...).</summary>
    public static bool ApplyId(SpriteRenderer sr, string id, string castId, float fps)
    {
        return Apply(sr, id, castId, fps);
    }

    private static bool Apply(SpriteRenderer sr, string id, string castId, float fps)
    {
        if (sr == null) return false;
        Sprite[] frames = Frames(id);
        if (frames == null) return false;

        PixelFrameAnimator anim = sr.GetComponent<PixelFrameAnimator>();
        if (anim == null) anim = sr.gameObject.AddComponent<PixelFrameAnimator>();
        anim.Play(frames, castId != null ? Frames(castId) : null, fps);
        return true;
    }

    public static void PlayCast(Component enemy)
    {
        if (enemy == null) return;
        PixelFrameAnimator anim = enemy.GetComponentInChildren<PixelFrameAnimator>();
        if (anim != null && anim.enabled) anim.PlayCastOnce();
    }
}

/// <summary>Chạy vòng các frame pixel art (giữ nguyên flipX do EnemyController điều khiển).</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PixelFrameAnimator : MonoBehaviour
{
    private SpriteRenderer sr;
    private Sprite[] loop;
    private Sprite[] cast;
    private float fps = 8f;
    private float timer;
    private int frame;
    private bool casting;

    public void Play(Sprite[] frames, Sprite[] castFrames, float framesPerSecond)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        loop = frames;
        cast = castFrames;
        fps = Mathf.Max(1f, framesPerSecond);
        casting = false;
        frame = Random.Range(0, frames.Length); // lệch pha để bầy quái không vỗ cánh đồng loạt
        timer = Random.value / fps;
        enabled = true;
        if (sr != null) sr.sprite = loop[frame];
    }

    public void PlayCastOnce()
    {
        if (cast == null || cast.Length == 0) return;
        casting = true;
        frame = 0;
        timer = 0f;
        if (sr != null) sr.sprite = cast[0];
    }

    private void Update()
    {
        Sprite[] set = casting ? cast : loop;
        if (set == null || set.Length == 0 || sr == null) return;
        timer += Time.deltaTime;
        float step = 1f / fps;
        if (timer < step) return;
        timer -= step;
        frame++;
        if (frame >= set.Length)
        {
            frame = 0;
            if (casting)
            {
                casting = false;
                set = loop;
            }
        }
        sr.sprite = set[frame];
    }
}
