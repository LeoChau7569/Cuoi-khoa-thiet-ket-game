using System.Collections;
using UnityEngine;

/// <summary>
/// Vùng nguy hiểm buộc người chơi phải di chuyển (game tự bắn nên đứng yên quá dễ):
/// từ ~1/4 trận trở đi, định kỳ có "MƯA SAO BĂNG" — các vòng đỏ cảnh báo rơi quanh và ngay dưới chân người chơi,
/// 1.2 giây sau nổ gây sát thương. Càng về cuối càng dày và đau.
/// </summary>
public class HazardDirector : MonoBehaviour
{
    private float timer = 30f;
    private GameObject playerObj;
    private GameObject PlayerObj => playerObj != null ? playerObj : (playerObj = GameObject.FindGameObjectWithTag("Player"));
    private int waves;

    private void Update()
    {
        if (Time.timeScale <= 0f || GameTimer.Instance == null || PlayerHealth.Instance == null) return;
        float p = GameTimer.Instance.Progress;
        if (p < 0.22f) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Mathf.Lerp(16f, 7f, (p - 0.22f) / 0.78f) + Random.Range(-1.5f, 1.5f);
        waves++;
        StartCoroutine(Shower(p, waves % 4 == 0));
    }

    private IEnumerator Shower(float p, bool big)
    {
        GameObject player = PlayerObj;
        if (player == null) yield break;
        if (big) GameFeel.MinorBanner("! MƯA SAO BĂNG — DI CHUYỂN !", new Color(1f, 0.45f, 0.3f));

        int count = Mathf.RoundToInt(Mathf.Lerp(3f, 8f, p)) + (big ? 5 : 0);
        float dmg = Mathf.Lerp(8f, 26f, p);
        float radius = Mathf.Lerp(1.3f, 1.8f, p);
        for (int i = 0; i < count; i++)
        {
            if (player == null) yield break;
            Vector2 c = player.transform.position;
            // đòn đầu tiên luôn nhắm ngay chân => đứng yên là trúng
            Vector2 at = i == 0 ? c : c + Random.insideUnitCircle * (big ? 6f : 4.5f);
            StartCoroutine(Strike(at, radius, dmg));
            yield return new WaitForSeconds(big ? 0.12f : 0.22f);
        }
    }

    private IEnumerator Strike(Vector2 at, float radius, float dmg)
    {
        const float warn = 1.2f;
        Telegraph.Circle(at, radius, warn, new Color(1f, 0.3f, 0.15f));
        yield return new WaitForSeconds(warn);
        CombatVFX.Instance?.Ring(at, new Color(1f, 0.6f, 0.2f), radius * 1.3f, 0.35f);
        CombatVFX.Instance?.PlayDeathBurst(at, new Color(1f, 0.45f, 0.1f));
        AudioManager.Instance?.PlaySkill("boom", 0.35f);
        GameObject player = PlayerObj;
        if (player != null && PlayerHealth.Instance != null &&
            Vector2.Distance(player.transform.position, at) <= radius * 0.9f)
        {
            PlayerHealth.Instance.TakeDamage(dmg);
            GameFeel.Shake(0.15f, 0.2f);
        }
    }
}
