using System.Collections.Generic;
using UnityEngine;

// ═════════════════════════════════════════════════════════════
//  Lớp nền cho mọi vũ khí đặc biệt
// ═════════════════════════════════════════════════════════════

public abstract class SpecialBehavior
{
    protected SpecialWeaponManager mgr;
    protected SpecialWeaponData data;
    protected int level;

    public void Init(SpecialWeaponManager m, SpecialWeaponData d, int lv)
    {
        mgr = m; data = d; level = lv;
        OnInit();
    }

    public void SetLevel(int lv)
    {
        level = lv;
        OnLevelChanged();
    }

    protected virtual void OnInit() { }
    protected virtual void OnLevelChanged() { }
    public abstract void Tick(float dt);
    public virtual void Dispose() { }

    protected float Cooldown => data.CooldownAtLevel(level) / (mgr.CooldownScale * (mgr.IsEvolved(data) ? 1.25f : 1f));

    /// <summary>Phát tiếng riêng của vũ khí này khi ra đòn (mỗi loại một tiếng, xem SkillSfx).</summary>
    protected void Sfx(float gain = 0.42f) => AudioManager.Instance?.PlaySkill(SkillSfx.KeyFor(data.kind), gain * (mgr.IsEvolved(data) ? 1.2f : 1f));

    private float ambientT;
    /// <summary>Tiếng nền định kỳ cho vũ khí chạy liên tục (khiên, hào quang, vệt lửa, tia quay).</summary>
    protected void Ambient(float dt, float every, float gain)
    {
        ambientT -= dt;
        if (ambientT > 0f) return;
        ambientT = every;
        Sfx(gain);
    }

    /// <summary>Nguyên tố hiện tại của vũ khí này (gốc hoặc do Cộng Hưởng).</summary>
    protected SpecialElement Element => mgr.ElementFor(data.kind);

    /// <summary>Màu hiển thị: đổi theo nguyên tố khi được tẩm.</summary>
    protected Color VisualColor()
    {
        SpecialElement el = Element;
        return el == SpecialElement.None ? data.color : Color.Lerp(data.color, SpecialFx.ElementColor(el), 0.6f);
    }
}

// ═════════════════════════════════════════════════════════════
//  1. KHIÊN XOAY
// ═════════════════════════════════════════════════════════════

public class OrbitShieldBehavior : SpecialBehavior
{
    private readonly List<Transform> orbs = new List<Transform>();
    private readonly HitGate gate = new HitGate();
    private static readonly List<EnemyController> buf = new List<EnemyController>(32);
    private float angle;

    protected override void OnInit() { Rebuild(); }
    protected override void OnLevelChanged() { Rebuild(); }

    private void Rebuild()
    {
        int count = mgr.ScaledCount(data, level);
        while (orbs.Count < count)
            orbs.Add(SpecialFx.Spawn(data, "OrbitShield", 0.7f, 20).transform);
    }

    public override void Tick(float dt)
    {
        Ambient(dt, 1.6f, 0.16f);
        Vector2 center = mgr.PlayerPos;
        float radius = mgr.ScaledRadius(data, level);
        Rebuild(); // số khiên có thể tăng do thẻ chỉ số (+Đạn)
        angle += data.baseSpeed * (1f + 0.05f * (level - 1)) * mgr.MomentumScale * dt;
        float dmg = mgr.ScaledDamage(data, level);
        SpecialElement el = Element;
        Color tint = VisualColor();

        for (int i = 0; i < orbs.Count; i++)
        {
            float a = (angle + 360f * i / orbs.Count) * Mathf.Deg2Rad;
            Vector2 pos = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            orbs[i].position = new Vector3(pos.x, pos.y, 0f);
            orbs[i].Rotate(0f, 0f, 360f * dt);
            if (data.visualPrefab == null && orbs[i].TryGetComponent(out SpriteRenderer sr)) sr.color = tint;

            int n = EnemySwarmManager.QueryEnemiesInRadius(pos, 0.45f, buf);
            for (int j = 0; j < n; j++)
            {
                EnemyController e = buf[j];
                if (e == null || e.IsDead) continue;
                if (!gate.TryHit(e, 0.45f)) continue;

                mgr.Hit(e, dmg, el);

                if (!e.IsDead && !e.IsEliteOrBoss)
                {
                    Vector2 away = (Vector2)e.transform.position - center;
                    if (away.sqrMagnitude > 0.0001f)
                        e.ApplySeparationOffset(away.normalized * 0.35f);
                }
            }
        }
    }

    public override void Dispose()
    {
        for (int i = 0; i < orbs.Count; i++)
            if (orbs[i] != null) Object.Destroy(orbs[i].gameObject);
        orbs.Clear();
    }
}

// ═════════════════════════════════════════════════════════════
//  2. BOOMERANG
// ═════════════════════════════════════════════════════════════

public class BoomerangBehavior : SpecialBehavior
{
    private class Proj
    {
        public Transform tf;
        public Vector2 dir;
        public float traveled;
        public bool returning;
    }

    private readonly List<Proj> active = new List<Proj>();
    private readonly HitGate gate = new HitGate();
    private static readonly List<EnemyController> buf = new List<EnemyController>(32);
    private float timer = 0.3f;

    public override void Tick(float dt)
    {
        timer -= dt;
        if (timer <= 0f)
        {
            if (TryLaunch()) { timer = Cooldown; Sfx(); }
            else timer = 0.2f;
        }

        Vector2 playerPos = mgr.PlayerPos;
        float speed = data.baseSpeed;
        float range = mgr.ScaledRadius(data, level);
        float dmg = mgr.ScaledDamage(data, level);
        SpecialElement el = Element;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Proj p = active[i];
            Vector2 pos = p.tf.position;

            if (!p.returning)
            {
                pos += p.dir * (speed * dt);
                p.traveled += speed * dt;
                if (p.traveled >= range) p.returning = true;
            }
            else
            {
                Vector2 to = playerPos - pos;
                if (to.magnitude < 0.5f)
                {
                    Object.Destroy(p.tf.gameObject);
                    active.RemoveAt(i);
                    continue;
                }
                pos += to.normalized * (speed * 1.15f * dt);
            }

            p.tf.position = new Vector3(pos.x, pos.y, 0f);
            p.tf.Rotate(0f, 0f, 720f * dt);

            int n = EnemySwarmManager.QueryEnemiesInRadius(pos, 0.5f, buf);
            for (int j = 0; j < n; j++)
            {
                EnemyController e = buf[j];
                if (e == null || e.IsDead) continue;
                if (gate.TryHit(e, 0.3f)) mgr.Hit(e, dmg, el);
            }
        }
    }

    private bool TryLaunch()
    {
        Vector2 origin = mgr.PlayerPos;
        Transform target = EnemySwarmManager.FindNearestEnemyFast(origin, 14f);
        if (target == null) return false;

        Vector2 baseDir = ((Vector2)target.position - origin);
        baseDir = baseDir.sqrMagnitude > 0.0001f ? baseDir.normalized : Vector2.right;

        int count = mgr.ScaledCount(data, level);
        Color tint = VisualColor();
        for (int i = 0; i < count; i++)
        {
            float off = (i - (count - 1) * 0.5f) * 18f;
            Vector2 dir = (Quaternion.Euler(0f, 0f, off) * baseDir);

            GameObject go = SpecialFx.Spawn(data, "Boomerang", 0.9f, 21);
            if (data.visualPrefab == null)
            {
                go.transform.localScale = new Vector3(0.9f, 0.28f, 1f); // elip xoay = lưỡi dao
                if (go.TryGetComponent(out SpriteRenderer sr)) sr.color = tint;
            }
            go.transform.position = new Vector3(origin.x, origin.y, 0f);

            active.Add(new Proj { tf = go.transform, dir = dir.normalized });
        }
        return true;
    }

    public override void Dispose()
    {
        for (int i = 0; i < active.Count; i++)
            if (active[i].tf != null) Object.Destroy(active[i].tf.gameObject);
        active.Clear();
    }
}

// ═════════════════════════════════════════════════════════════
//  3. SÉT LAN (nguyên tố Điện)
// ═════════════════════════════════════════════════════════════

public class ChainLightningBehavior : SpecialBehavior
{
    private LineRenderer line;
    private float timer = 0.5f;
    private float flashTimer;
    private static readonly List<EnemyController> buf = new List<EnemyController>(32);
    private readonly HashSet<EnemyController> hitSet = new HashSet<EnemyController>();
    private readonly List<Vector3> points = new List<Vector3>();

    protected override void OnInit()
    {
        GameObject go = new GameObject("ChainLightningLine");
        line = go.AddComponent<LineRenderer>();
        Shader sh = Shader.Find("Sprites/Default");
        if (sh != null) line.material = new Material(sh);
        line.startColor = data.color;
        line.endColor = data.color;
        line.startWidth = 0.16f;
        line.endWidth = 0.08f;
        line.useWorldSpace = true;
        line.sortingOrder = 25;
        line.enabled = false;
    }

    public override void Tick(float dt)
    {
        if (flashTimer > 0f)
        {
            flashTimer -= dt;
            if (flashTimer <= 0f) line.enabled = false;
        }

        timer -= dt;
        if (timer > 0f) return;

        if (Cast()) { timer = Cooldown; Sfx(); }
        else timer = 0.2f;
    }

    private bool Cast()
    {
        Vector2 origin = mgr.PlayerPos;
        Transform first = EnemySwarmManager.FindNearestEnemyFast(origin, 10f);
        if (first == null || !first.TryGetComponent(out EnemyController current)) return false;

        hitSet.Clear();
        points.Clear();
        points.Add(new Vector3(origin.x, origin.y, 0f));

        float dmg = mgr.ScaledDamage(data, level);
        float jumpRange = mgr.ScaledRadius(data, level);
        int targets = mgr.ScaledCount(data, level);

        for (int t = 0; t < targets && current != null; t++)
        {
            Vector2 cp = current.transform.position;
            points.Add(new Vector3(cp.x, cp.y, 0f));
            hitSet.Add(current);
            mgr.Hit(current, dmg, SpecialElement.Lightning);
            dmg *= 0.85f;

            int n = EnemySwarmManager.QueryEnemiesInRadius(cp, jumpRange, buf);
            EnemyController best = null;
            float bestSq = float.MaxValue;
            for (int j = 0; j < n; j++)
            {
                EnemyController e = buf[j];
                if (e == null || e.IsDead || hitSet.Contains(e)) continue;
                float dSq = ((Vector2)e.transform.position - cp).sqrMagnitude;
                if (dSq < bestSq) { bestSq = dSq; best = e; }
            }
            current = best;
        }

        // Tia sét răng cưa 2 lớp + chớp sáng ở mỗi quái bị trúng
        WeaponFx.Lightning(points, Color.Lerp(data.color, new Color(1f, 0.95f, 0.45f), 0.35f), 0.26f, 0.18f);
        return true;
    }

    public override void Dispose()
    {
        if (line != null) Object.Destroy(line.gameObject);
    }
}

// ═════════════════════════════════════════════════════════════
//  4. HÀO QUANG (nguyên tố Lửa)
// ═════════════════════════════════════════════════════════════

public class DamageAuraBehavior : SpecialBehavior
{
    private SpriteRenderer visual;
    private float tickTimer;
    private static readonly List<EnemyController> buf = new List<EnemyController>(64);

    protected override void OnInit()
    {
        Color c = data.color; c.a = 0.18f;
        visual = SpecialFx.MakeCircle("DamageAura", c, 1f, -5);
        visual.sprite = WeaponFx.Glow;
        GameObject r = new GameObject("AuraRing");
        r.transform.SetParent(visual.transform, false);
        ring = r.AddComponent<SpriteRenderer>();
        ring.sprite = WeaponFx.K("magic_02") ?? WeaponFx.Ring;   // vòng phép xoay chậm (Kenney, CC0)
        ring.sortingOrder = -4;
    }

    private SpriteRenderer ring;
    private float emberTimer;

    public override void Tick(float dt)
    {
        Ambient(dt, 1.6f, 0.16f);
        Vector2 center = mgr.PlayerPos;
        float radius = mgr.ScaledRadius(data, level);

        visual.transform.position = new Vector3(center.x, center.y, 0f);
        visual.transform.localScale = Vector3.one * (radius * 2f);
        Color c = data.color;
        c.a = 0.28f + 0.08f * Mathf.Sin(Time.time * 4f);
        visual.color = c;
        if (ring != null)
        {
            ring.transform.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(Time.time * 6f));
            ring.transform.Rotate(0f, 0f, 25f * dt);
            Color rc = Color.Lerp(data.color, Color.white, 0.3f); rc.a = 0.55f + 0.2f * Mathf.Sin(Time.time * 5f);
            ring.color = rc;
        }
        // tàn lửa bay lên trong vùng hào quang
        emberTimer -= dt;
        if (emberTimer <= 0f && CombatVFX.Instance != null)
        {
            emberTimer = 0.06f;
            Vector2 p = center + Random.insideUnitCircle * radius;
            CombatVFX.Instance.Emit(p, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.8f, 1.6f)), Random.Range(0.4f, 0.7f), 2,
                Random.value < 0.5f ? data.color : new Color(1f, 0.85f, 0.35f), 1f, new Vector2(0f, 1f), 3);
        }

        tickTimer -= dt;
        if (tickTimer > 0f) return;
        tickTimer = 0.5f;
        SpecialFxRunner.SpriteFx(WeaponFx.Ring, center, 0f, radius * 1.2f, radius * 2.05f, new Color(data.color.r, data.color.g, data.color.b, 0.5f), 0.35f, -3);

        float dmg = mgr.ScaledDamage(data, level);
        int n = EnemySwarmManager.QueryEnemiesInRadius(center, radius, buf);
        for (int i = 0; i < n; i++)
        {
            if (buf[i].IgnoresGroundZones) continue; // quái Bay không dính vùng sát thương tồn tại lâu
            mgr.Hit(buf[i], dmg, SpecialElement.Fire);
        }
    }

    public override void Dispose()
    {
        if (visual != null) Object.Destroy(visual.gameObject);
    }
}

// ═════════════════════════════════════════════════════════════
//  5. THIÊN THẠCH (nguyên tố Lửa) - ưu tiên nhắm quái đang bị CHẬM
// ═════════════════════════════════════════════════════════════

public class MeteorBehavior : SpecialBehavior
{
    private class Strike
    {
        public Vector2 pos;
        public float timer;
        public bool exploded;
        public SpriteRenderer marker;
        public Transform rock;
        public Vector2 from;
    }

    private const float FallDelay = 0.8f;
    private const float FlashTime = 0.25f;

    private readonly List<Strike> strikes = new List<Strike>();
    private static readonly List<EnemyController> buf = new List<EnemyController>(64);
    private static readonly List<EnemyController> pickBuf = new List<EnemyController>(64);
    private static readonly List<EnemyController> chilledBuf = new List<EnemyController>(64);
    private float timer = 0.8f;

    public override void Tick(float dt)
    {
        timer -= dt;
        if (timer <= 0f)
        {
            if (Launch()) { timer = Cooldown; Sfx(); }
            else timer = 0.25f;
        }

        float radius = mgr.ScaledRadius(data, level);
        for (int i = strikes.Count - 1; i >= 0; i--)
        {
            Strike s = strikes[i];
            s.timer -= dt;

            if (!s.exploded)
            {
                float t = 1f - Mathf.Clamp01(s.timer / FallDelay);
                Color c = data.color; c.a = 0.35f + 0.5f * t * (0.6f + 0.4f * Mathf.Sin(Time.time * 30f));
                s.marker.color = c;
                s.marker.transform.localScale = Vector3.one * radius * 2f * (1.15f - 0.15f * t);
                if (s.rock != null)
                {
                    float e = t * t;   // rơi nhanh dần
                    Vector2 rp = Vector2.Lerp(s.from, s.pos, e);
                    s.rock.position = new Vector3(rp.x, rp.y, 0f);
                    s.rock.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.1f, t);
                }

                if (s.timer <= 0f)
                {
                    s.exploded = true;
                    s.timer = FlashTime;
                    s.marker.color = new Color(1f, 0.85f, 0.4f, 0.8f);
                    if (s.rock != null) Object.Destroy(s.rock.gameObject);
                    WeaponFx.Explosion(s.pos, radius, new Color(1f, 0.45f, 0.1f), 0.1f);

                    float dmg = mgr.ScaledDamage(data, level);
                    int n = EnemySwarmManager.QueryEnemiesInRadius(s.pos, radius, buf);
                    for (int j = 0; j < n; j++)
                        mgr.Hit(buf[j], dmg, SpecialElement.Fire);
                }
            }
            else
            {
                Color c = s.marker.color; c.a = Mathf.Clamp01(s.timer / FlashTime) * 0.8f;
                s.marker.color = c;

                if (s.timer <= 0f)
                {
                    Object.Destroy(s.marker.gameObject);
                    strikes.RemoveAt(i);
                }
            }
        }
    }

    private bool Launch()
    {
        int n = EnemySwarmManager.QueryEnemiesInRadius(mgr.PlayerPos, 12f, pickBuf);
        if (n == 0) return false;

        // Tương tác: nếu có quái đang bị CHẬM (băng), thiên thạch ưu tiên chúng -> kích phản ứng MELT
        chilledBuf.Clear();
        for (int i = 0; i < n; i++)
            if (pickBuf[i] != null && !pickBuf[i].IsDead && pickBuf[i].IsChilled) chilledBuf.Add(pickBuf[i]);

        float radius = mgr.ScaledRadius(data, level);
        int count = mgr.ScaledCount(data, level);
        for (int i = 0; i < count; i++)
        {
            EnemyController e = (chilledBuf.Count > 0 && Random.value < 0.7f)
                ? chilledBuf[Random.Range(0, chilledBuf.Count)]
                : pickBuf[Random.Range(0, n)];
            if (e == null) continue;

            Vector2 pos = e.transform.position;
            SpriteRenderer marker = SpecialFx.MakeCircle("MeteorMarker", data.color, radius * 2f, -4);
            marker.sprite = WeaponFx.Ring;   // vòng cảnh báo đỏ nhấp nháy dưới đất
            marker.transform.position = new Vector3(pos.x, pos.y, 0f);

            // Thiên thạch rơi chéo từ trên trời xuống, kéo theo vệt lửa
            Vector2 from = pos + new Vector2(-2.2f, 7f);
            GameObject rock = SpecialFx.Spawn(data, "MeteorRock", 0.8f, 26);
            rock.transform.position = new Vector3(from.x, from.y, 0f);
            Vector2 fall = pos - from;
            rock.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(fall.y, fall.x) * Mathf.Rad2Deg);
            if (rock.TryGetComponent(out FxTrail tr)) tr.SetColor(new Color(1f, 0.55f, 0.15f));
            strikes.Add(new Strike { pos = pos, timer = FallDelay, marker = marker, rock = rock.transform, from = from });
        }
        return true;
    }

    public override void Dispose()
    {
        for (int i = 0; i < strikes.Count; i++)
        {
            if (strikes[i].marker != null) Object.Destroy(strikes[i].marker.gameObject);
            if (strikes[i].rock != null) Object.Destroy(strikes[i].rock.gameObject);
        }
        strikes.Clear();
    }
}

// ═════════════════════════════════════════════════════════════
//  6. BĂNG NỔ (nguyên tố Băng) - làm chậm quái quanh người
// ═════════════════════════════════════════════════════════════

public class FrostNovaBehavior : SpecialBehavior
{
    private static readonly List<EnemyController> buf = new List<EnemyController>(64);
    private float timer = 1f;

    public override void Tick(float dt)
    {
        timer -= dt;
        if (timer > 0f) return;

        Vector2 center = mgr.PlayerPos;
        float radius = mgr.ScaledRadius(data, level);

        int n = EnemySwarmManager.QueryEnemiesInRadius(center, radius, buf);
        if (n == 0) { timer = 0.3f; return; }

        WeaponFx.FrostBurst(center, radius, data.color);

        float dmg = mgr.ScaledDamage(data, level);
        for (int i = 0; i < n; i++)
            mgr.Hit(buf[i], dmg, SpecialElement.Frost);

        timer = Cooldown; Sfx();
    }
}

// ═════════════════════════════════════════════════════════════
//  7. PHI TIÊU NẢY - nảy qua nhiều quái
// ═════════════════════════════════════════════════════════════

public class ShurikenBehavior : SpecialBehavior
{
    private class Star
    {
        public Transform tf;
        public EnemyController target;
        public EnemyController lastHit;
        public int bouncesLeft;
        public float life;
    }

    private readonly List<Star> stars = new List<Star>();
    private static readonly List<EnemyController> buf = new List<EnemyController>(32);
    private float timer = 0.4f;

    public override void Tick(float dt)
    {
        timer -= dt;
        if (timer <= 0f)
        {
            if (Throw()) { timer = Cooldown; Sfx(); }
            else timer = 0.2f;
        }

        float speed = data.baseSpeed;
        float dmg = mgr.ScaledDamage(data, level);
        SpecialElement el = Element;

        for (int i = stars.Count - 1; i >= 0; i--)
        {
            Star s = stars[i];
            s.life -= dt;
            Vector2 pos = s.tf.position;

            if (s.life <= 0f || !EnsureTarget(s, pos))
            {
                Object.Destroy(s.tf.gameObject);
                stars.RemoveAt(i);
                continue;
            }

            Vector2 to = (Vector2)s.target.transform.position - pos;
            float dist = to.magnitude;
            float step = speed * dt;

            if (dist <= step + 0.3f)
            {
                mgr.Hit(s.target, dmg, el);
                s.lastHit = s.target;
                s.target = null;
                s.bouncesLeft--;
                if (s.bouncesLeft <= 0)
                {
                    Object.Destroy(s.tf.gameObject);
                    stars.RemoveAt(i);
                    continue;
                }
            }
            else
            {
                pos += to / dist * step;
            }

            s.tf.position = new Vector3(pos.x, pos.y, 0f);
            s.tf.Rotate(0f, 0f, 900f * dt);
        }
    }

    private bool EnsureTarget(Star s, Vector2 pos)
    {
        if (s.target != null && !s.target.IsDead && s.target.gameObject.activeInHierarchy) return true;

        int n = EnemySwarmManager.QueryEnemiesInRadius(pos, mgr.ScaledRadius(data, level), buf);
        EnemyController best = null;
        float bestSq = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            EnemyController e = buf[i];
            if (e == null || e.IsDead || e == s.lastHit) continue;
            float dSq = ((Vector2)e.transform.position - pos).sqrMagnitude;
            if (dSq < bestSq) { bestSq = dSq; best = e; }
        }
        s.target = best;
        return best != null;
    }

    private bool Throw()
    {
        Vector2 origin = mgr.PlayerPos;
        Transform t = EnemySwarmManager.FindNearestEnemyFast(origin, 12f);
        if (t == null || !t.TryGetComponent(out EnemyController e)) return false;

        GameObject go = SpecialFx.Spawn(data, "Shuriken", 0.5f, 21);
        if (data.visualPrefab == null && go.TryGetComponent(out SpriteRenderer sr)) sr.color = VisualColor();
        go.transform.position = new Vector3(origin.x, origin.y, 0f);

        stars.Add(new Star { tf = go.transform, target = e, bouncesLeft = mgr.ScaledCount(data, level), life = 5f });
        return true;
    }

    public override void Dispose()
    {
        for (int i = 0; i < stars.Count; i++)
            if (stars[i].tf != null) Object.Destroy(stars[i].tf.gameObject);
        stars.Clear();
    }
}

// ═════════════════════════════════════════════════════════════
//  8. MÌN - rải tại chỗ, nổ khi quái đến gần
// ═════════════════════════════════════════════════════════════

public class MineBehavior : SpecialBehavior
{
    private class MineObj
    {
        public Vector2 pos;
        public float arm = 0.5f;
        public float life = 25f;
        public SpriteRenderer sr;
    }

    private readonly List<MineObj> mines = new List<MineObj>();
    private static readonly List<EnemyController> buf = new List<EnemyController>(64);
    private float dropTimer = 0.5f;
    private Vector2 lastDrop = new Vector2(float.MaxValue, float.MaxValue);

    public override void Tick(float dt)
    {
        dropTimer -= dt;
        if (dropTimer <= 0f)
        {
            Vector2 p = mgr.PlayerPos;
            if (mines.Count < mgr.ScaledCount(data, level) && (p - lastDrop).sqrMagnitude > 1.5f * 1.5f)
            {
                Drop(p);
                lastDrop = p;
                dropTimer = Cooldown; Sfx(0.3f);
            }
            else dropTimer = 0.25f;
        }

        float blast = mgr.ScaledRadius(data, level);
        float dmg = mgr.ScaledDamage(data, level);
        SpecialElement el = Element;

        for (int i = mines.Count - 1; i >= 0; i--)
        {
            MineObj m = mines[i];
            m.life -= dt;
            m.arm -= dt;

            Color c = VisualColor();
            c.a = m.arm > 0f ? 0.45f : 0.7f + 0.3f * Mathf.Sin(Time.time * 8f);
            m.sr.color = c;

            if (m.life <= 0f)
            {
                Object.Destroy(m.sr.gameObject);
                mines.RemoveAt(i);
                continue;
            }

            if (m.arm > 0f) continue;

            int trig = EnemySwarmManager.QueryEnemiesInRadius(m.pos, 0.9f, buf);
            if (trig == 0) continue;

            WeaponFx.Explosion(m.pos, blast, VisualColor(), 0.06f);
            int n = EnemySwarmManager.QueryEnemiesInRadius(m.pos, blast, buf);
            for (int j = 0; j < n; j++)
            {
                if (buf[j].IgnoresGroundZones) continue; // quái Bay bay qua mìn
                mgr.Hit(buf[j], dmg, el);
            }

            Object.Destroy(m.sr.gameObject);
            mines.RemoveAt(i);
        }
    }

    private void Drop(Vector2 p)
    {
        SpriteRenderer sr = SpecialFx.MakeCircle("Mine", VisualColor(), 0.45f, -3);
        sr.sprite = SpecialFx.ShapeFor(data, sr.sprite);
        sr.transform.position = new Vector3(p.x, p.y, 0f);
        mines.Add(new MineObj { pos = p, sr = sr });
    }

    public override void Dispose()
    {
        for (int i = 0; i < mines.Count; i++)
            if (mines[i].sr != null) Object.Destroy(mines[i].sr.gameObject);
        mines.Clear();
    }
}

// ═════════════════════════════════════════════════════════════
//  9. GIÁO XUYÊN - một đường thẳng dài, trúng mọi quái trên đường
// ═════════════════════════════════════════════════════════════

public class LanceBehavior : SpecialBehavior
{
    private static readonly List<EnemyController> buf = new List<EnemyController>(32);
    private readonly HashSet<EnemyController> hit = new HashSet<EnemyController>();
    private float timer = 0.6f;

    public override void Tick(float dt)
    {
        timer -= dt;
        if (timer > 0f) return;

        if (Fire()) { timer = Cooldown; Sfx(); }
        else timer = 0.2f;
    }

    private bool Fire()
    {
        Vector2 origin = mgr.PlayerPos;
        Transform target = EnemySwarmManager.FindNearestEnemyFast(origin, 12f);
        if (target == null) return false;

        Vector2 baseDir = (Vector2)target.position - origin;
        baseDir = baseDir.sqrMagnitude > 0.0001f ? baseDir.normalized : Vector2.right;

        float length = mgr.ScaledRadius(data, level);
        int count = mgr.ScaledCount(data, level);
        float dmg = mgr.ScaledDamage(data, level);
        SpecialElement el = Element;
        Color tint = VisualColor(); tint.a = 0.85f;

        for (int i = 0; i < count; i++)
        {
            float off = (i - (count - 1) * 0.5f) * 14f;
            Vector2 dir = (Quaternion.Euler(0f, 0f, off) * baseDir);
            dir.Normalize();

            hit.Clear();
            int steps = Mathf.CeilToInt(length / 0.8f);
            for (int s = 1; s <= steps; s++)
            {
                Vector2 p = origin + dir * Mathf.Min(length, s * 0.8f);
                int n = EnemySwarmManager.QueryEnemiesInRadius(p, 0.7f, buf);
                for (int j = 0; j < n; j++)
                {
                    EnemyController e = buf[j];
                    if (e == null || e.IsDead || !hit.Add(e)) continue;
                    mgr.Hit(e, dmg, el);
                }
            }

            SpecialFxRunner.FlashLine(origin, origin + dir * length, 0.5f, tint, 0.2f);
            SpecialFxRunner.SpriteFx(WeaponFx.Spark, origin + dir * length, 0f, 0.4f, 1.1f, Color.white, 0.16f, 26);
            SpecialFxRunner.SpriteFx(WeaponFx.Glow, origin + dir * 0.4f, 0f, 0.5f, 1.2f, tint, 0.14f, 25);
        }
        return true;
    }
}

// ═════════════════════════════════════════════════════════════
//  10. VỆT LỬA (nguyên tố Lửa) - cháy phía sau lưng khi di chuyển
// ═════════════════════════════════════════════════════════════

public class FireTrailBehavior : SpecialBehavior
{
    private class Zone
    {
        public Vector2 pos;
        public float life, maxLife, tick;
        public SpriteRenderer sr;
    }

    private readonly List<Zone> zones = new List<Zone>();
    private static readonly List<EnemyController> buf = new List<EnemyController>(32);
    private float dropTimer;
    private Vector2 lastPos = new Vector2(float.MaxValue, float.MaxValue);

    public override void Tick(float dt)
    {
        Ambient(dt, 1.6f, 0.16f);
        Vector2 p = mgr.PlayerPos;
        float radius = mgr.ScaledRadius(data, level);
        float lifeTime = 2.5f + 0.4f * level;

        dropTimer -= dt;
        if (dropTimer <= 0f && zones.Count < 60 && (p - lastPos).sqrMagnitude > 0.7f * 0.7f)
        {
            SpriteRenderer sr = SpecialFx.MakeCircle("FireTrail", data.color, radius * 2.4f, -6);
            sr.sprite = WeaponFx.Glow;
            sr.transform.position = new Vector3(p.x, p.y, 0f);
            zones.Add(new Zone { pos = p, life = lifeTime, maxLife = lifeTime, tick = 0.1f, sr = sr });
            lastPos = p;
            dropTimer = Mathf.Max(0.1f, data.CooldownAtLevel(level));
        }

        float dmg = mgr.ScaledDamage(data, level);
        for (int i = zones.Count - 1; i >= 0; i--)
        {
            Zone z = zones[i];
            z.life -= dt;
            if (z.life <= 0f)
            {
                Object.Destroy(z.sr.gameObject);
                zones.RemoveAt(i);
                continue;
            }

            float lifeK = Mathf.Clamp01(z.life / z.maxLife);
            Color c = data.color; c.a = 0.6f * lifeK * (0.85f + 0.15f * Mathf.Sin(Time.time * 12f + i));
            z.sr.color = c;
            // ngọn lửa nhỏ bốc lên từ vệt cháy
            if (CombatVFX.Instance != null && Random.value < 0.25f * lifeK)
                CombatVFX.Instance.Emit(z.pos + Random.insideUnitCircle * radius * 0.7f, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(1.2f, 2.2f)),
                    Random.Range(0.3f, 0.5f), Random.Range(2, 4), Random.value < 0.5f ? data.color : new Color(1f, 0.85f, 0.3f), 1f, new Vector2(0f, 2f), 4);

            z.tick -= dt;
            if (z.tick > 0f) continue;
            z.tick = 0.4f;

            int n = EnemySwarmManager.QueryEnemiesInRadius(z.pos, radius, buf);
            for (int j = 0; j < n; j++)
            {
                if (buf[j].IgnoresGroundZones) continue; // quái Bay không dính vệt lửa
                mgr.Hit(buf[j], dmg, SpecialElement.Fire);
            }
        }
    }

    public override void Dispose()
    {
        for (int i = 0; i < zones.Count; i++)
            if (zones[i].sr != null) Object.Destroy(zones[i].sr.gameObject);
        zones.Clear();
    }
}

// ═════════════════════════════════════════════════════════════
//  11. CHÉM QUÉT (cận chiến) - thay thế TopDownMelee cho game Survivor
//  TopDownMelee dùng collider + HealthSystem nên không đánh được quái thường (đã tắt collider để tối ưu),
//  vì vậy nhát chém này quét theo lưới quái (swarm grid) rồi gây sát thương trực tiếp.
// ═════════════════════════════════════════════════════════════

public class SlashBehavior : SpecialBehavior
{
    private static readonly List<EnemyController> buf = new List<EnemyController>(64);
    private readonly HashSet<EnemyController> hit = new HashSet<EnemyController>();
    private float timer = 0.5f;

    public override void Tick(float dt)
    {
        timer -= dt;
        if (timer > 0f) return;

        Vector2 origin = mgr.PlayerPos;
        float reach = mgr.ScaledRadius(data, level);

        Transform target = EnemySwarmManager.FindNearestEnemyFast(origin, reach + 1.5f);
        if (target == null) { timer = 0.15f; return; }

        Vector2 baseDir = (Vector2)target.position - origin;
        baseDir = baseDir.sqrMagnitude > 0.0001f ? baseDir.normalized : Vector2.right;

        int swings = Mathf.Max(1, mgr.ScaledCount(data, level));
        float dmg = mgr.ScaledDamage(data, level);
        SpecialElement el = Element;
        Color tint = VisualColor(); tint.a = 0.7f;
        const float halfArc = 62f; // nhát chém rộng 124 độ

        hit.Clear();
        for (int s = 0; s < swings; s++)
        {
            Vector2 dir = Quaternion.Euler(0f, 0f, 360f * s / swings) * baseDir;

            int n = EnemySwarmManager.QueryEnemiesInRadius(origin, reach, buf);
            for (int i = 0; i < n; i++)
            {
                EnemyController e = buf[i];
                if (e == null || e.IsDead) continue;

                Vector2 to = (Vector2)e.transform.position - origin;
                if (to.sqrMagnitude > 0.0001f && Vector2.Angle(dir, to) > halfArc) continue;
                if (!hit.Add(e)) continue;

                mgr.Hit(e, dmg, el);

                if (!e.IsDead && !e.IsEliteOrBoss && to.sqrMagnitude > 0.0001f)
                    e.ApplySeparationOffset(to.normalized * 0.45f);
            }

            // Hình nhát chém: elip dài theo hướng chém
            WeaponFx.Slash(origin, dir, reach, tint);
        }

        timer = Cooldown; Sfx();
    }
}

/// <summary>Mỗi loại vũ khí đặc biệt một tiếng riêng (tổng hợp trong AudioManager, khoá "sk_...").</summary>
public static class SkillSfx
{
    public static string KeyFor(SpecialWeaponKind k)
    {
        switch (k)
        {
            case SpecialWeaponKind.OrbitShield: return "shield";
            case SpecialWeaponKind.Boomerang: return "whoosh";
            case SpecialWeaponKind.ChainLightning: return "zap";
            case SpecialWeaponKind.DamageAura: return "pulse";
            case SpecialWeaponKind.Meteor: return "whistle";
            case SpecialWeaponKind.FrostNova: return "ice";
            case SpecialWeaponKind.Shuriken: return "ting";
            case SpecialWeaponKind.Mine: return "click";
            case SpecialWeaponKind.Lance: return "pierce";
            case SpecialWeaponKind.FireTrail: return "burn";
            case SpecialWeaponKind.Slash: return "slash";
            case SpecialWeaponKind.ChestChronoField: return "bell";
            case SpecialWeaponKind.ChestBloodBats: return "squeak";
            case SpecialWeaponKind.ChestDragonBreath: return "roar";
            case SpecialWeaponKind.ChestStormCaller: return "thunder";
            case SpecialWeaponKind.ChestQuakeSlam: return "rumble";
            case SpecialWeaponKind.ChestBlackHole: return "void";
            case SpecialWeaponKind.ChestReaper: return "dark";
            case SpecialWeaponKind.ChestRotaryBeam: return "laser";
        }
        return "magic";
    }
}
