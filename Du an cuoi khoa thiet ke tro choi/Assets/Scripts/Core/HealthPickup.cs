using UnityEngine;

public class HealthPickup : MonoBehaviour
{
    /// <summary>Danh sách bình máu đang nằm trên đất (thay cho việc quét toàn bộ scene).</summary>
    public static readonly System.Collections.Generic.List<HealthPickup> Active = new System.Collections.Generic.List<HealthPickup>(32);
    private void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    private void OnDisable() { Active.Remove(this); }

    [SerializeField] private float healAmount = 20f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && PlayerHealth.Instance != null)
        {
            PlayerHealth.Instance.Heal(healAmount);
            AudioManager.Instance?.PlayPickupHealth();
            gameObject.SetActive(false);
        }
    }
}