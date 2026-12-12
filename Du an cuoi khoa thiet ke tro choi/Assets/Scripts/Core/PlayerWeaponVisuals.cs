using UnityEngine;

public class PlayerWeaponVisuals : MonoBehaviour
{
    public static PlayerWeaponVisuals Instance { get; private set; }

    [Header("1. Sprite 3 Loại Súng Cầm Trên Tay")]
    [SerializeField] private Sprite basicGunSprite;         // Súng Cơ Bản
    [SerializeField] private Sprite machineGunSprite;       // Súng Liên Thanh
    [SerializeField] private Sprite infinityCannonSprite;   // Đại Bác Tối Thượng

    [Header("Kích thước KHẨU SÚNG cầm trên tay & Vị trí")]
    [SerializeField] private float basicGunWorldSize = 5.0f;
    [SerializeField] private float machineGunWorldSize = 0.72f;
    [SerializeField] private float infinityCannonWorldSize = 0.88f;
    [SerializeField] private Vector2 handOffset = new Vector2(0.5f, -0.33f);
    [SerializeField] private float aimRange = 16f;

    [Header("2. Sprite & Kích thước VIÊN ĐẠN bay ra")]
    [SerializeField] private Sprite basicBulletSprite;
    [SerializeField] private Sprite machineGunBulletSprite;
    [SerializeField] private Sprite infinityCannonBulletSprite;
    [SerializeField] private float basicBulletWorldSize = 0.65f;
    [SerializeField] private float machineGunBulletWorldSize = 0.90f;
    [SerializeField] private float infinityCannonBulletWorldSize = 1.25f;
    [Tooltip("Bật nếu ảnh đạn quay đầu sang TRÁI; tắt nếu đã quay đầu sang PHẢI")]
    [SerializeField] private bool flipSpecialBulletX = true;

    public Vector3 MuzzlePosition => muzzlePoint != null ? muzzlePoint.position : (playerTransform != null ? playerTransform.position : transform.position);
    public Vector2 AimDirection => currentAimDir;

    private TopDownPlayerLink link;           // cầu nối TopDownCharacter2D (hướng chạy, LookEvent, đẩy lùi)
    private bool usingExternalPivot;          // true = gắn súng vào ArmPivot của TopDownAimRotation

    private enum GunTier { Basic, MachineGun, InfinityCannon }
    private GunTier currentTier = GunTier.Basic;

    private Transform playerTransform;
    private Transform weaponPivot;
    private Transform muzzlePoint;
    private SpriteRenderer gunRenderer;

    private float recoilOffset = 0f;
    private Vector2 currentAimDir = Vector2.right;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        FindPlayerAndSetupGun();
    }

    private float GetCurrentGunWorldSize()
    {
        if (currentTier == GunTier.InfinityCannon) return infinityCannonWorldSize;
        if (currentTier == GunTier.MachineGun) return machineGunWorldSize;
        return basicGunWorldSize;
    }

    private void FindPlayerAndSetupGun()
    {
        GameObject playerObj = GameObject.FindWithTag("Player") ?? GameObject.Find("Player");
        playerTransform = playerObj != null ? playerObj.transform : transform;

        // Đảm bảo nhân vật luôn nổi lên trên hiệu ứng đạn
        SpriteRenderer playerSr = playerTransform.GetComponentInChildren<SpriteRenderer>();
        if (playerSr != null) playerSr.sortingOrder = 14;

        link = TopDownPlayerLink.GetOrAdd(playerTransform);
        Transform adoptedPivot = link != null ? link.ArmPivot : null;

        Transform oldPivot = playerTransform.Find("Player_GunPivot");
        if (oldPivot != null) Destroy(oldPivot.gameObject);

        if (adoptedPivot != null)
        {
            // Player có TopDownAimRotation + cánh tay: dùng chính trục cánh tay đó làm trục súng
            weaponPivot = adoptedPivot;
            usingExternalPivot = true;
        }
        else
        {
            GameObject pivotObj = new GameObject("Player_GunPivot");
            pivotObj.transform.SetParent(playerTransform, false);
            pivotObj.transform.localPosition = handOffset;
            weaponPivot = pivotObj.transform;
        }

        GameObject gunObj = new GameObject("HeldGun_Sprite");
        gunObj.transform.SetParent(weaponPivot, false);
        gunObj.transform.localPosition = new Vector3(0.08f, 0f, 0f);

        gunRenderer = gunObj.AddComponent<SpriteRenderer>();
        gunRenderer.sortingOrder = 15;
        ApplyNormalizedSprite(gunRenderer, basicGunSprite, basicGunWorldSize);

        GameObject muzzleObj = new GameObject("Muzzle_Point");
        muzzleObj.transform.SetParent(weaponPivot, false);
        muzzleObj.transform.localPosition = new Vector3(0.32f, 0.02f, 0f);
        muzzlePoint = muzzleObj.transform;
    }

    private void Update()
    {
        if (playerTransform == null || gunRenderer == null) return;

        UpdateEquippedGunSprite();
        UpdateGunAimAndRecoil();
    }

    private void ApplyNormalizedSprite(SpriteRenderer sr, Sprite sprite, float desiredWorldSize)
    {
        if (sr == null || sprite == null) return;
        sr.sprite = sprite;

        float maxBound = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
        if (maxBound > 0.001f)
        {
            float parentScale = Mathf.Max(0.01f, Mathf.Abs(playerTransform.lossyScale.x));
            float finalScale = (desiredWorldSize / maxBound) / parentScale;
            sr.transform.localScale = Vector3.one * finalScale;
        }
    }

    private void UpdateEquippedGunSprite()
    {
        // Nhân vật không dùng súng (kiếm chém / chỉ vũ khí đặc biệt) thì ẩn khẩu súng trên người
        if (gunRenderer != null)
        {
            bool showGun = CharacterCatalog.UsesStandardWeaponCards;
            if (gunRenderer.enabled != showGun) gunRenderer.enabled = showGun;
        }
        if (WeaponManager.Instance == null || WeaponManager.Instance.equippedWeapons == null) return;

        GunTier detectedTier = GunTier.Basic;
        Sprite targetSprite = basicGunSprite;

        foreach (var w in WeaponManager.Instance.equippedWeapons)
        {
            if (w.data == null) continue;
            string raw = $"{w.data.name} {w.data.weaponName}".ToLowerInvariant();

            if (raw.Contains("vô cực") || raw.Contains("đại pháo") || raw.Contains("đại bác") || raw.Contains("daibac") || raw.Contains("infinity") || raw.Contains("cannon") || raw.Contains("vodich"))
            {
                detectedTier = GunTier.InfinityCannon;
                if (infinityCannonSprite != null) targetSprite = infinityCannonSprite;
                break;
            }
            if (raw.Contains("liên thanh") || raw.Contains("lienthanh") || raw.Contains("machine") || raw.Contains("smg"))
            {
                detectedTier = GunTier.MachineGun;
                if (machineGunSprite != null) targetSprite = machineGunSprite;
            }
        }

        currentTier = detectedTier;
        if (targetSprite != null && gunRenderer != null && gunRenderer.sprite != targetSprite)
            ApplyNormalizedSprite(gunRenderer, targetSprite, GetCurrentGunWorldSize());
    }

    private void UpdateGunAimAndRecoil()
    {
        Transform nearestEnemy = FindNearestEnemy();
        if (nearestEnemy != null)
        {
            currentAimDir = ((Vector2)nearestEnemy.position - (Vector2)playerTransform.position).normalized;
        }
        else
        {
            // Không có quái: quay theo hướng đang chạy (lấy từ TopDownCharacterController, không dùng Input cũ)
            Vector2 mv = link != null ? link.MoveDirection : Vector2.zero;
            if (mv.sqrMagnitude > 0.0001f)
                currentAimDir = mv.normalized;
        }

        float angle = Mathf.Atan2(currentAimDir.y, currentAimDir.x) * Mathf.Rad2Deg;
        // Phát hướng ngắm cho TopDownAimRotation / TopDownShooting / TopDownMelee (qua LookEvent)
        if (link != null) link.PublishAim(currentAimDir);

        // Nếu dùng trục cánh tay của TopDownAimRotation thì nó tự xoay, ta không xoay nữa
        if (!usingExternalPivot) weaponPivot.rotation = Quaternion.Euler(0f, 0f, angle);

        bool facingLeft = currentAimDir.x < -0.05f;
        gunRenderer.flipY = facingLeft;

        float pScale = Mathf.Max(0.01f, Mathf.Abs(playerTransform.lossyScale.x));
        if (!usingExternalPivot)
            weaponPivot.localPosition = new Vector2((facingLeft ? -handOffset.x : handOffset.x) / pScale, handOffset.y / pScale);

        recoilOffset = Mathf.Lerp(recoilOffset, 0f, Time.deltaTime * 22f);
        float gunLocalX = (0.08f - recoilOffset) / pScale;
        gunRenderer.transform.localPosition = new Vector3(gunLocalX, 0f, 0f);

        float actualSpriteLength = gunRenderer.sprite != null
            ? gunRenderer.sprite.bounds.size.x * Mathf.Abs(gunRenderer.transform.localScale.x)
            : 0.45f;

        float barrelTipOffset = currentTier == GunTier.Basic
            ? 0.28f / pScale
            : gunLocalX + (actualSpriteLength * 0.48f);

        muzzlePoint.localPosition = new Vector3(barrelTipOffset, (facingLeft ? -0.02f : 0.02f) / pScale, 0f);
    }

    public void ApplyBulletVisual(GameObject bulletObj)
    {
        if (bulletObj == null) return;

        UpdateEquippedGunSprite();

        // Đạn Đại Bác chỉ to hơn Liên Thanh đúng 50% (x1.5) để gọn đẹp, không che màn hình
        float desiredSize = currentTier == GunTier.InfinityCannon ? (machineGunBulletWorldSize * 1.5f)
                          : currentTier == GunTier.MachineGun ? machineGunBulletWorldSize
                          : basicBulletWorldSize;

        SpriteRenderer sr = bulletObj.GetComponentInChildren<SpriteRenderer>(true);
        if (sr != null)
        {
            Sprite bSprite = GetCurrentBulletSprite();
            if (bSprite != null)
                sr.sprite = bSprite;

            sr.flipX = (currentTier != GunTier.Basic) && flipSpecialBulletX;
            sr.color = Color.white;
            sr.sortingOrder = 9; // Nằm DƯỚI Player (14) và Súng (15)

            if (sr.sprite != null)
            {
                float maxB = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
                if (maxB > 0.001f)
                {
                    Vector3 normalizedScale = Vector3.one * (desiredSize / maxB);
                    bulletObj.transform.localScale = normalizedScale;

                    if (bulletObj.TryGetComponent(out Bullet bullet))
                        bullet.SyncBaseScaleFromVisual(normalizedScale);
                }
            }
        }
    }

    public void OnWeaponFired(Vector2 fireDir)
    {
        currentAimDir = fireDir;
        recoilOffset = currentTier == GunTier.InfinityCannon ? 0.05f : 0.025f;
    }

    public Sprite GetCurrentBulletSprite()
    {
        if (currentTier == GunTier.InfinityCannon && infinityCannonBulletSprite != null) return infinityCannonBulletSprite;
        if (currentTier == GunTier.MachineGun && machineGunBulletSprite != null) return machineGunBulletSprite;
        return basicBulletSprite;
    }

    private Transform FindNearestEnemy()
    {
        if (playerTransform == null) return null;

        var list = EnemySwarmManager.ActiveEnemies;
        Transform best = null;
        float minDistSq = aimRange * aimRange;
        Vector2 origin = playerTransform.position;

        for (int i = 0; i < list.Count; i++)
        {
            EnemyController e = list[i];
            if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;

            float dSq = ((Vector2)e.transform.position - origin).sqrMagnitude;
            if (dSq < minDistSq)
            {
                minDistSq = dSq;
                best = e.transform;
            }
        }
        return best;
    }
}