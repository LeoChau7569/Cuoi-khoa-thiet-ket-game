using UnityEngine;

public class TreasureChest : MonoBehaviour
{
    /// <summary>Danh sách rương đang nằm trên bản đồ (thay cho việc quét toàn bộ Transform).</summary>
    public static readonly System.Collections.Generic.List<TreasureChest> Active = new System.Collections.Generic.List<TreasureChest>(8);
    private void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    private void OnDisable() { Active.Remove(this); }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && ChestSystem.Instance != null)
        {
            CombatVFX.Instance?.Fireworks(transform.position);
            GameFeel.Flash(new Color(1f, 0.85f, 0.3f, 1f), 0.3f);
            ChestSystem.Instance.OpenChest();
            gameObject.SetActive(false);
        }
    }
}