using UnityEngine;

public class TreasureChest : MonoBehaviour
{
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