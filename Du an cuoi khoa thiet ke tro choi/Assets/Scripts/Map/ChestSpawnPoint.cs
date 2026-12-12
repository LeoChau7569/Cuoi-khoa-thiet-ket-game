using UnityEngine;

/// <summary>
/// Điểm cố định để rương xuất hiện. Đặt (hoặc kéo) object này trong Scene view để đổi chỗ rương.
/// ChestSpawner sẽ chọn ngẫu nhiên 1 trong các điểm này. Không cần sprite.
/// </summary>
public class ChestSpawnPoint : MonoBehaviour
{
    [Tooltip("Điểm này được chọn nhiều hơn khi trọng số lớn hơn (1 = bình thường, 0 = tạm tắt điểm này).")]
    [Min(0f)] public float weight = 1f;

    private void OnDrawGizmos()
    {
        Gizmos.color = weight > 0f ? new Color(1f, 0.85f, 0.2f, 0.9f) : new Color(0.5f, 0.5f, 0.5f, 0.6f);
        Gizmos.DrawWireCube(transform.position, new Vector3(1.2f, 1f, 0.1f));
        Gizmos.DrawLine(transform.position + Vector3.left * 0.4f, transform.position + Vector3.right * 0.4f);
        Gizmos.DrawLine(transform.position + Vector3.up * 0.3f, transform.position + Vector3.down * 0.3f);
#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.9f, "Rương");
#endif
    }
}
