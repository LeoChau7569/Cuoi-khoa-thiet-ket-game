using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Vẽ nhân vật Player từ 2 lớp sprite (thân + đầu) theo nhân vật đã chọn ở Main Menu
/// (PlayerProgressStore.SelectedCharacterIndex). Gắn lên Player (builder tự thêm).
/// Không đụng tới SpriteRenderer gốc của prefab: chỉ tắt nó và vẽ các lớp con thay thế.
/// </summary>
public class CharacterSkin : MonoBehaviour
{
    [Serializable]
    public class Skin
    {
        public string skinName = "Nhân vật";
        public Sprite body;
        public Sprite head;
        public Color tint = Color.white;
        [Tooltip("Chiều cao nhân vật ngoài thế giới (đơn vị Unity). Chỉ dùng khi prefab không có sẵn lớp Sprite/Body.")]
        public float worldHeight = 1.7f;

        [Header("Căn chỉnh riêng cho nhân vật này (prefab có sẵn Sprite/Body + Sprite/Head)")]
        [Tooltip("Dời cả người (thân + đầu) so với vị trí gốc của prefab. Đơn vị Unity, ví dụ y = -0.1 là hạ xuống.")]
        public Vector2 offset = Vector2.zero;
        [Tooltip("Phóng to / thu nhỏ cả người. 1 = giữ nguyên.")]
        public float scale = 1f;
        [Tooltip("Dời riêng cái đầu so với thân (để khớp cổ). Đơn vị Unity.")]
        public Vector2 headOffset = Vector2.zero;
    }

    [SerializeField] private Skin[] skins = new Skin[2];
    [Tooltip("Tự ghép đầu + thân của nhân vật 2, 3... theo đúng vị trí trong ảnh gốc, lấy nhân vật đầu tiên (hero) làm chuẩn. Tắt đi nếu bạn muốn tự căn bằng Offset / Head Offset.")]
    [SerializeField] private bool autoAlignToFirstSkin = true;
    [Tooltip("Hạ thêm đầu của các nhân vật không phải skin đầu tiên (đơn vị world, âm = hạ xuống). Chỉnh số này nếu đầu vẫn cao/thấp.")]
    [SerializeField] private float autoHeadExtraDrop = 0f; // art pixel mới vẽ cùng khung với hero nên không cần hạ đầu
    [SerializeField] private float bobAmount = 0.018f;   // nhún nhẹ: hoạt ảnh bước chân lo phần chính
    [SerializeField] private float bobSpeed = 14f;

    private Transform root;                 // object được lật / nhún khi di chuyển
    private SpriteRenderer bodyRenderer;
    private SpriteRenderer headRenderer;
    private TopDownPlayerLink link;
    private Vector3 baseScale = Vector3.one;
    private Vector3 prefabRootPos;       // vị trí gốc của lớp Sprite (trước khi áp căn chỉnh riêng)
    private Vector3 prefabRootScale = Vector3.one;
    private Vector3 prefabHeadPos;
    private Vector3 prefabBodyPos;
    private Vector2 bodyAutoDelta;       // độ lệch tự tính (đơn vị Unity) của thân so với hero
    private Vector2 headAutoDelta;
    private Vector2 headManual;
    private bool lastFlip;
    private float xSign = 1f;

    /// <summary>Cao độ thế giới của đỉnh đầu nhân vật (dùng cho thanh máu).</summary>
    public float HeadTopWorldY
    {
        get
        {
            float y = transform.position.y;
            if (bodyRenderer != null && bodyRenderer.enabled && bodyRenderer.sprite != null) y = Mathf.Max(y, bodyRenderer.bounds.max.y);
            if (headRenderer != null && headRenderer.enabled && headRenderer.sprite != null) y = Mathf.Max(y, headRenderer.bounds.max.y);
            return y;
        }
    }
    private float phase;
    private bool reuseMode;

    // ── Hoạt ảnh khung hình (đi bộ 4 khung, thở 2 khung, chớp mắt) ──
    private Sprite[] walkFrames, idleFrames;
    private Sprite headOpen, headBlink;
    private float animTime, blinkTimer = 2.5f, blinkLeft;
    private int lastWalkFrame = -1;
    private float liftUnit;              // 1 "pixel" của ảnh nhân vật theo đơn vị local của lớp đầu
    private Vector3 headRestPos;
    private const float WalkFps = 8f;
    private readonly System.Collections.Generic.List<SpriteRenderer> legacy = new System.Collections.Generic.List<SpriteRenderer>();

    private void Awake()
    {
        Apply();
    }

    /// <summary>
    /// Nếu prefab đã có sẵn Sprite/Body + Sprite/Head (như Player 1) thì chỉ đổi sprite của 2 lớp đó.
    /// Nếu không có thì tự tạo Skin_Body + Skin_Head và tắt mọi SpriteRenderer cũ của Player.
    /// Luôn chỉ có MỘT nhân vật được vẽ.
    /// </summary>
    public void Apply()
    {
        if (skins == null || skins.Length == 0) return;
        int wanted = PlayerProgressStore.SelectedCharacterIndex;
        if (!PlayerProgressStore.IsCharacterUnlocked(wanted)) wanted = 0;
        // Nhân vật không có skin riêng trong mảng: dùng hình Pháp Sư (skin 0) phủ màu theo CharacterCatalog (placeholder)
        int idx = Mathf.Min(wanted, skins.Length - 1);
        Skin s = skins[idx];
        if (wanted >= skins.Length && skins[0] != null)
        {
            Skin b0 = skins[0];
            CharacterCatalog.Info ci = CharacterCatalog.Get(wanted);
            Sprite ownBody = CharacterArt.Body(wanted);
            Sprite ownHead = CharacterArt.Head(wanted);
            bool hasOwn = ownBody != null;
            s = new Skin { skinName = ci.name,
                           body = hasOwn ? ownBody : b0.body,
                           head = hasOwn && ownHead != null ? ownHead : b0.head,
                           tint = hasOwn ? Color.white : ci.tint,       // có ảnh riêng thì không phủ màu
                           worldHeight = b0.worldHeight,
                           offset = b0.offset + ci.spriteOffset,
                           scale = b0.scale * ci.spriteScale,
                           headOffset = b0.headOffset + ci.headOffset };
            idx = 0; // căn theo skin chuẩn, không cộng thêm độ hạ đầu của nhân vật khác
        }
        if (s == null || s.body == null) return;

        if (root == null)
        {
            Transform sp = transform.Find("Sprite");
            SpriteRenderer b = sp != null && sp.Find("Body") != null ? sp.Find("Body").GetComponent<SpriteRenderer>() : null;
            SpriteRenderer h = sp != null && sp.Find("Head") != null ? sp.Find("Head").GetComponent<SpriteRenderer>() : null;

            if (b != null)
            {
                reuseMode = true;
                root = sp;
                bodyRenderer = b;
                headRenderer = h;
                baseScale = new Vector3(Mathf.Abs(sp.localScale.x), sp.localScale.y, sp.localScale.z);
                prefabRootPos = sp.localPosition;
                prefabRootScale = baseScale;
                if (h != null) prefabHeadPos = h.transform.localPosition;
                prefabBodyPos = b.transform.localPosition;
            }
            else
            {
                reuseMode = false;
                var go = new GameObject("Skin_Root");
                go.transform.SetParent(transform, false);
                root = go.transform;
                bodyRenderer = NewLayer("Skin_Body", 20);
                headRenderer = NewLayer("Skin_Head", 21);
            }

            // Tắt mọi SpriteRenderer khác của nhân vật cũ (trừ lớp đang dùng, thanh máu, súng, vũ khí)
            legacy.Clear();
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr == bodyRenderer || sr == headRenderer) continue;
                if (sr.transform.IsChildOf(root) && root != transform) continue;
                if (sr.gameObject.name.StartsWith("Skin_")) continue;
                if (sr.GetComponentInParent<TopDownAimRotationMarker>() != null) continue;
                bool isRootSprite = sr.transform == transform;
                bool isOldBodyHead = (sr.gameObject.name == "Body" || sr.gameObject.name == "Head");
                if (isRootSprite || isOldBodyHead) legacy.Add(sr);
            }
        }

        bodyRenderer.sprite = s.body; bodyRenderer.color = s.tint; bodyRenderer.enabled = true;
        BuildAnimFrames(CharacterCatalog.Get(wanted).artId, s.body, s.head);
        if (headRenderer != null)
        {
            headRenderer.sprite = s.head; headRenderer.color = s.tint;
            headRenderer.enabled = s.head != null;
        }

        if (reuseMode)
        {
            // Mỗi nhân vật có căn chỉnh riêng nên chỉnh rogue không làm lệch hero
            float sc = s.scale > 0.01f ? s.scale : 1f;
            root.localPosition = prefabRootPos + new Vector3(s.offset.x, s.offset.y, 0f);
            baseScale = new Vector3(prefabRootScale.x * sc, prefabRootScale.y * sc, prefabRootScale.z);
            headManual = s.headOffset;
            ComputeAutoAlign(idx, s);
            ApplyPartPositions(lastFlip);
        }
        else
        {
            float spriteH = s.body.rect.height / s.body.pixelsPerUnit;
            float k = spriteH > 0.01f ? s.worldHeight / spriteH : 1f;
            baseScale = Vector3.one * k;
            root.localScale = baseScale;
            // Đưa chân nhân vật xuống gần tâm Player (thân nằm nửa dưới ảnh)
            root.localPosition = new Vector3(0f, s.worldHeight * 0.12f, 0f);
        }

        DisableLegacy();
        if (headRenderer != null) headRestPos = headRenderer.transform.localPosition;
    }

    /// <summary>
    /// Nạp các khung hoạt ảnh vẽ cùng khung 256x256 với ảnh thân/đầu gốc (Resources/PixelArt/CharAnim/&lt;artId&gt;_walk0..3,
    /// _idle0..1, _blink) rồi cắt đúng vùng + pivot của sprite gốc, nên khớp tuyệt đối với căn chỉnh hiện có.
    /// Thiếu ảnh thì nhân vật vẫn chạy như cũ (chỉ nhún).
    /// </summary>
    private void BuildAnimFrames(string artId, Sprite body, Sprite head)
    {
        walkFrames = null; idleFrames = null; headOpen = head; headBlink = null;
        if (string.IsNullOrEmpty(artId) || body == null) return;
        Sprite[] w = new Sprite[4];
        for (int i = 0; i < 4; i++) { w[i] = Cut("CharAnim/" + artId + "_walk" + i, body); if (w[i] == null) return; }
        walkFrames = w;
        Sprite i0 = Cut("CharAnim/" + artId + "_idle0", body), i1 = Cut("CharAnim/" + artId + "_idle1", body);
        if (i0 != null && i1 != null) idleFrames = new[] { i0, i1 };
        if (head != null) headBlink = Cut("CharAnim/" + artId + "_blink", head);
        // 1 pixel lưới vẽ = 4 pixel ảnh
        liftUnit = body.pixelsPerUnit > 0f ? 4f / body.pixelsPerUnit : 0f;
        if (headRenderer != null) liftUnit *= headRenderer.transform.localScale.y;
    }

    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> texCache = new System.Collections.Generic.Dictionary<string, Texture2D>();

    private static Sprite Cut(string path, Sprite like)
    {
        if (!texCache.TryGetValue(path, out Texture2D tex))
        {
            tex = Resources.Load<Texture2D>("PixelArt/" + path);
            texCache[path] = tex;
        }
        if (tex == null || like == null) return null;
        Rect r = like.rect;
        if (r.xMax > tex.width || r.yMax > tex.height) return null;
        Vector2 pv = new Vector2(like.pivot.x / r.width, like.pivot.y / r.height);
        Sprite sp = Sprite.Create(tex, r, pv, like.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        sp.name = path;
        return sp;
    }

    /// <summary>Điểm (theo pixel trên ảnh gốc) mà sprite đang "ghim" vào object của nó.</summary>
    private static Vector2 SheetPivot(Sprite sp)
    {
        return sp.rect.position + sp.pivot;
    }

    /// <summary>
    /// Thân và đầu của mỗi nhân vật được cắt từ cùng một khung ảnh gốc (256x256) nhưng có pivot khác nhau,
    /// nên cùng một vị trí trong prefab sẽ làm đầu lơ lửng. Ở đây tính độ lệch pivot so với hero rồi bù lại.
    /// </summary>
    private void ComputeAutoAlign(int idx, Skin s)
    {
        bodyAutoDelta = Vector2.zero;
        headAutoDelta = Vector2.zero;
        if (!autoAlignToFirstSkin || idx == 0 || skins == null || skins.Length == 0) return;

        Skin r = skins[0];
        if (r == null || r.body == null) return;

        Vector3 bs = bodyRenderer.transform.localScale;
        bodyAutoDelta = (SheetPivot(s.body) - SheetPivot(r.body)) / s.body.pixelsPerUnit;
        bodyAutoDelta = new Vector2(bodyAutoDelta.x * bs.x, bodyAutoDelta.y * bs.y);

        if (headRenderer != null && s.head != null && r.head != null)
        {
            Vector3 hs = headRenderer.transform.localScale;
            headAutoDelta = (SheetPivot(s.head) - SheetPivot(r.head)) / s.head.pixelsPerUnit;
            headAutoDelta = new Vector2(headAutoDelta.x * hs.x, headAutoDelta.y * hs.y + autoHeadExtraDrop);
        }
    }

    /// <summary>Đặt vị trí thân + đầu. Khi lật mặt thì phần lệch ngang phải đảo dấu (sprite lật quanh pivot của chính nó).</summary>
    private void ApplyPartPositions(bool flip)
    {
        if (!reuseMode) return;
        float sg = flip ? -1f : 1f;
        if (bodyRenderer != null)
            bodyRenderer.transform.localPosition = prefabBodyPos + new Vector3(bodyAutoDelta.x * sg, bodyAutoDelta.y, 0f);
        if (headRenderer != null)
        {
            headRestPos = prefabHeadPos
                + new Vector3((headAutoDelta.x + headManual.x) * sg, headAutoDelta.y + headManual.y, 0f);
            headRenderer.transform.localPosition = headRestPos;
        }
    }

    private void DisableLegacy()
    {
        for (int i = 0; i < legacy.Count; i++)
            if (legacy[i] != null) legacy[i].enabled = false;
    }

    private SpriteRenderer NewLayer(string name, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = order;
        return sr;
    }

    private void Update()
    {
        if (root == null) return;
        if (link == null) link = GetComponent<TopDownPlayerLink>();

        Vector2 dir = link != null ? link.MoveDirection : Vector2.zero;
        bool moving = dir.sqrMagnitude > 0.01f;
        if (Mathf.Abs(dir.x) > 0.05f) xSign = dir.x < 0f ? -1f : 1f;

        phase += Time.deltaTime * (moving ? bobSpeed : 3f);
        float k = moving ? bobAmount : bobAmount * 0.25f;
        float sy = baseScale.y * (1f + Mathf.Sin(phase) * k);
        // Lật bằng flipX (KHÔNG dùng scale âm) để camera / thanh máu / súng con của Player không bị lật theo
        root.localScale = new Vector3(baseScale.x, sy, baseScale.z);
        bool flip = xSign < 0f;
        if (flip != lastFlip) { lastFlip = flip; ApplyPartPositions(flip); }
        if (bodyRenderer != null) bodyRenderer.flipX = flip;
        if (headRenderer != null) headRenderer.flipX = flip;
        TickFrameAnimation(moving, dir);
    }

    private void TickFrameAnimation(bool moving, Vector2 dir)
    {
        if (bodyRenderer == null || walkFrames == null) return;
        int lift = 0;
        if (moving)
        {
            animTime += Time.deltaTime * WalkFps;
            int f = (int)animTime % 4;
            bodyRenderer.sprite = walkFrames[f];
            lift = (f == 1 || f == 3) ? 1 : 0;
            // bụi chân ở khung đặt chân xuống
            if (f != lastWalkFrame && (f == 0 || f == 2))
                CombatVFX.Instance?.Dust(transform.position + new Vector3(0f, -0.05f, 0f), xSign);
            lastWalkFrame = f;
        }
        else
        {
            lastWalkFrame = -1;
            animTime += Time.deltaTime * 1.6f;      // thở chậm
            if (idleFrames != null)
            {
                int f = (int)animTime % 2;
                bodyRenderer.sprite = idleFrames[f];
                lift = f;
            }
        }

        if (headRenderer == null) return;
        headRenderer.transform.localPosition = headRestPos + new Vector3(0f, lift * liftUnit, 0f);

        // chớp mắt ngẫu nhiên mỗi 2.5–4.5 giây
        if (headBlink != null && headOpen != null)
        {
            if (blinkLeft > 0f)
            {
                blinkLeft -= Time.deltaTime;
                if (blinkLeft <= 0f) headRenderer.sprite = headOpen;
            }
            else
            {
                blinkTimer -= Time.deltaTime;
                if (blinkTimer <= 0f)
                {
                    blinkTimer = Random.Range(2.5f, 4.5f);
                    blinkLeft = 0.13f;
                    headRenderer.sprite = headBlink;
                }
            }
        }
    }

    private void LateUpdate()
    {
        // Một số script khác có thể bật lại sprite cũ: giữ chúng tắt để chỉ thấy 1 nhân vật
        DisableLegacy();
    }
}

/// <summary>Đánh dấu đối tượng KHÔNG bị CharacterSkin tắt sprite (ví dụ cánh tay / súng).</summary>
public class TopDownAimRotationMarker : MonoBehaviour { }
