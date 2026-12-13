using UnityEngine;
using UnityEngine.Tilemaps;

public class CameraFollow : MonoBehaviour
{
    [Header("Mục tiêu & Tốc độ bám")]
    [SerializeField] private Transform target;
    [SerializeField] private float smoothSpeed = 12f;
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    private Camera cam;
    private Vector3 smoothedPos;
    private bool hasSmoothed;
    private Bounds visualGrassBounds;
    private bool hasBounds = false;

    private void Start()
    {
        cam = GetComponent<Camera>();
        if (cam != null)
        {
            // Đổi màu nền mặc định của Camera từ xanh dương sang màu xanh rêu đồng bộ bãi cỏ
            cam.backgroundColor = new Color(0.36f, 0.44f, 0.14f, 1f);
            // Nhìn xa hơn một chút (6 -> 7) để thấy quái/đòn đánh đến sớm, dễ né như Vampire Survivors
            if (cam.orthographic && cam.orthographicSize < 7f) cam.orthographicSize = 7f;
        }

        if (target == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) target = p.transform;
        }
        DetachFromTarget();
        RefreshMapBounds();
    }

    /// <summary>Camera bị đặt làm con của Player (hoặc con của lớp Sprite bị lật) sẽ rung/lật theo. Tách ra khỏi Player.</summary>
    private void DetachFromTarget()
    {
        if (target == null) return;
        if (transform.IsChildOf(target) && transform != target)
        {
            Vector3 pos = transform.position;
            transform.SetParent(target.parent, true);
            transform.position = pos;
            transform.localScale = Vector3.one;
            transform.rotation = Quaternion.identity;
        }
    }

    private void RefreshMapBounds()
    {
        GameObject mapObj = GameObject.Find("Ground_Tilemap");
        if (mapObj != null && mapObj.TryGetComponent(out Tilemap tilemap))
        {
            tilemap.CompressBounds();
            if (tilemap.TryGetComponent(out TilemapRenderer tr))
            {
                visualGrassBounds = tr.bounds;
                hasBounds = true;
            }
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) target = p.transform;
            if (target == null) return;
            DetachFromTarget();
        }
        if (!hasBounds) RefreshMapBounds();

        Vector3 desiredPos = target.position + offset;

        if (hasBounds && cam != null)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            // Khóa mép khung hình Camera nằm gọn bên trong mép cỏ -> tuyệt đối không lộ viền xanh
            float minX = visualGrassBounds.min.x + halfWidth;
            float maxX = visualGrassBounds.max.x - halfWidth;
            float minY = visualGrassBounds.min.y + halfHeight;
            float maxY = visualGrassBounds.max.y - halfHeight;

            desiredPos.x = (minX <= maxX) ? Mathf.Clamp(desiredPos.x, minX, maxX) : visualGrassBounds.center.x;
            desiredPos.y = (minY <= maxY) ? Mathf.Clamp(desiredPos.y, minY, maxY) : visualGrassBounds.center.y;
        }

        if (!hasSmoothed) { smoothedPos = transform.position; hasSmoothed = true; }
        // Lerp không phụ thuộc FPS (mượt như nhau ở 30 hay 144 FPS)
        float k = 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime);
        smoothedPos = Vector3.Lerp(smoothedPos, desiredPos, k);
        transform.position = smoothedPos + GameFeel.ShakeOffset;
    }
}