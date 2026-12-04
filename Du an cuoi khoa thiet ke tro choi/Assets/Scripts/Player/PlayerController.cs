using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 6.2f;

    [Header("Map Boundaries")]
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private float borderPadding = 0.5f;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Vector2 minBounds;
    private Vector2 maxBounds;
    private bool hasBounds = false;
    public float MoveSpeed => moveSpeed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        CalculateMapBounds();
    }

    public void CalculateMapBounds()
    {
        if (groundTilemap == null)
        {
            GameObject mapObj = GameObject.Find("Ground_Tilemap");
            if (mapObj != null) groundTilemap = mapObj.GetComponent<Tilemap>();
        }

        if (groundTilemap != null)
        {
            groundTilemap.CompressBounds();
            if (groundTilemap.TryGetComponent(out TilemapRenderer tileRenderer))
            {
                Bounds bounds = tileRenderer.bounds;
                minBounds = new Vector2(bounds.min.x + borderPadding, bounds.min.y + borderPadding);
                maxBounds = new Vector2(bounds.max.x - borderPadding, bounds.max.y - borderPadding);
                hasBounds = true;
            }
        }
    }

    private void Update()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");
        moveInput = new Vector2(moveX, moveY).normalized;
    }

    private void FixedUpdate()
    {
        float moveMult = PlayerStats.Instance != null ? PlayerStats.Instance.moveSpeedMultiplier : 1f;
        rb.linearVelocity = moveInput * (moveSpeed * moveMult);
    }

    private void LateUpdate()
    {
        if (!hasBounds) return;

        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, minBounds.x, maxBounds.x);
        pos.y = Mathf.Clamp(pos.y, minBounds.y, maxBounds.y);
        transform.position = pos;
        if (ProceduralMapBuilder.HasWorldBounds)
        {
            Bounds b = ProceduralMapBuilder.WorldMapBounds;
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, b.min.x + 0.4f, b.max.x - 0.4f);
            p.y = Mathf.Clamp(p.y, b.min.y + 0.4f, b.max.y - 0.4f);
            transform.position = p;
        }
    }
}