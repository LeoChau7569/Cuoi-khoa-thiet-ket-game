using UnityEngine;

/// <summary>Vị trí Player xuất hiện khi bắt đầu trận. Nếu scene không có, Player đứng ở giữa map.</summary>
public class PlayerSpawnPoint : MonoBehaviour
{
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, 0.6f);
        Gizmos.DrawLine(transform.position + Vector3.left * 0.8f, transform.position + Vector3.right * 0.8f);
        Gizmos.DrawLine(transform.position + Vector3.up * 0.8f, transform.position + Vector3.down * 0.8f);
#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 1f, "Player");
#endif
    }
}
