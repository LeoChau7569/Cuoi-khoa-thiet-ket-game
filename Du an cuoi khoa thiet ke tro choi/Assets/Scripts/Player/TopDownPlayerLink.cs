using System.Reflection;
using TopDownCharacter2D;
using TopDownCharacter2D.Controllers;
using UnityEngine;

/// <summary>
/// Cầu nối giữa hệ thống Survivor (auto-aim, quái, vũ khí) và các script TopDownCharacter2D trên Player.
/// Tự được thêm vào Player khi cần (qua TopDownPlayerLink.GetOrAdd) - không cần gắn tay.
///  - Lắng nghe OnMoveEvent để biết hướng đang di chuyển.
///  - PublishAim(): phát hướng ngắm tự động qua LookEvent để TopDownAimRotation / TopDownShooting / TopDownMelee nhận được.
///  - NotifyHit(): đẩy lùi Player bằng TopDownKnockBack khi bị quái đánh (có thời gian hồi riêng).
///  - ArmPivot: lấy trục cánh tay của TopDownAimRotation để súng gắn vào đó.
/// </summary>
public class TopDownPlayerLink : MonoBehaviour
{
    [Tooltip("Thời gian tối thiểu giữa 2 lần đẩy lùi (TopDownKnockBack gốc không tự giới hạn).")]
    [SerializeField] private float knockBackCooldown = 0.35f;

    [Tooltip("Vận tốc hất Player ra xa quái khi bị chạm (đơn vị/giây; với linearDamping 25 thì 26 đẩy khoảng 1 đơn vị).")]
    [SerializeField] private float playerKnockSpeed = 26f;

    private Rigidbody2D rb;
    private TopDownCharacterController controller;
    private TopDownKnockBack knockBack;
    private TopDownAimRotation aimRotation;
    private Transform armPivot;
    private float nextKnockTime;

    public Vector2 MoveDirection { get; private set; }
    public Vector2 LastMoveDirection { get; private set; } = Vector2.right;
    public Transform ArmPivot => armPivot;
    public TopDownCharacterController Controller => controller;

    public static TopDownPlayerLink GetOrAdd(Transform player)
    {
        if (player == null) return null;
        if (!player.TryGetComponent(out TopDownPlayerLink link))
            link = player.gameObject.AddComponent<TopDownPlayerLink>();
        return link;
    }

    private void Awake()
    {
        controller = GetComponent<TopDownCharacterController>();
        rb = GetComponent<Rigidbody2D>();
        knockBack = GetComponent<TopDownKnockBack>();
        aimRotation = GetComponentInChildren<TopDownAimRotation>();

        if (aimRotation != null)
        {
            // armPivot là trường private của TopDownAimRotation -> đọc bằng reflection để không phải sửa script gốc
            FieldInfo f = typeof(TopDownAimRotation).GetField("armPivot", BindingFlags.Instance | BindingFlags.NonPublic);
            if (f != null) armPivot = f.GetValue(aimRotation) as Transform;
        }
    }

    private void Start()
    {
        if (controller != null) controller.OnMoveEvent.AddListener(HandleMove);
    }

    private void OnDestroy()
    {
        if (controller != null) controller.OnMoveEvent.RemoveListener(HandleMove);
    }

    private void HandleMove(Vector2 dir)
    {
        MoveDirection = dir;
        if (dir.sqrMagnitude > 0.0001f) LastMoveDirection = dir.normalized;
    }

    /// <summary>Phát hướng ngắm cho mọi script lắng nghe LookEvent.</summary>
    public void PublishAim(Vector2 dir)
    {
        if (controller == null || dir.sqrMagnitude < 0.0001f) return;
        controller.LookEvent.Invoke(dir.normalized);
    }

    /// <summary>Gọi khi Player bị quái / đạn / boss đánh trúng.</summary>
    public void NotifyHit(Transform source)
    {
        if (source == null || Time.time < nextKnockTime) return;
        nextKnockTime = Time.time + knockBackCooldown;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb == null) return;
        Vector2 dir = (Vector2)transform.position - (Vector2)source.position;
        if (dir.sqrMagnitude < 0.0001f) dir = Random.insideUnitCircle;
        rb.linearVelocity += dir.normalized * playerKnockSpeed;
    }
}
