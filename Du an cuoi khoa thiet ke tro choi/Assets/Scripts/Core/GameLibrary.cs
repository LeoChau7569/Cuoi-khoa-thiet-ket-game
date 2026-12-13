using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dữ liệu "Thư viện": nâng cấp đã nhận, quái đã gặp / đã hạ, arcana của ván gần nhất.
/// Lưu bằng PlayerPrefs (không cần gắn vào scene). Cũng giữ cờ DevUnlockAll (mã Konami).
/// </summary>
public static class GameLibrary
{
    const string UpgradesKey = "Lib_Upgrades";
    const string EnemiesSeenKey = "Lib_EnemiesSeen";
    const string EnemiesKilledKey = "Lib_EnemiesKilled";
    const string LastRunArcanaKey = "Lib_LastRunArcana";
    const string LastRunUpgradesKey = "Lib_LastRunUpgrades";
    const string DevKey = "Dev_UnlockAll";

    public static event System.Action OnChanged;

    // ---------- Mã Konami ----------
    public static bool DevUnlockAll
    {
        get => PlayerPrefs.GetInt(DevKey, 0) == 1;
        set { PlayerPrefs.SetInt(DevKey, value ? 1 : 0); PlayerPrefs.Save(); OnChanged?.Invoke(); }
    }

    // ---------- Định danh quái ----------
    public struct EnemyInfo { public string id, name, desc; public Color color; }

    public static readonly EnemyInfo[] AllEnemies =
    {
        new EnemyInfo{ id="normal",    name="Quái Thường",   desc="Chết trong một đòn. Đông và bám sát.",                     color=Color.white },
        new EnemyInfo{ id="tank",      name="Quái Giáp",     desc="To, chậm, trâu máu, chạm đau hơn.",                         color=new Color(0.45f,0.55f,0.85f) },
        new EnemyInfo{ id="speedster", name="Quái Tốc Độ",   desc="Nhỏ, rất nhanh, ít máu. Lao thẳng vào bạn.",               color=new Color(1f,0.9f,0.2f) },
        new EnemyInfo{ id="floater",   name="Quái Bay",      desc="Lơ lửng, KHÔNG dính vùng sát thương tồn tại lâu (Vệt Lửa, Hào Quang, Mìn).", color=new Color(0.5f,0.95f,1f) },
        new EnemyInfo{ id="bomber",    name="Bom Chạy",      desc="Áp sát rồi châm ngòi: vòng cam hiện ra, chạy khỏi vòng trước khi nổ.", color=new Color(1f,0.6f,0.2f) },
        new EnemyInfo{ id="spitter",   name="Cóc Phun Độc",  desc="Giữ khoảng cách, gồng má rồi nhổ cục độc chậm theo vạch xanh.", color=new Color(0.55f,1f,0.3f) },
        new EnemyInfo{ id="charger",   name="Lợn Rừng Húc",  desc="Cào đất, hiện làn đỏ rồi lao thẳng. Né sang ngang!",         color=new Color(0.85f,0.5f,0.3f) },
        new EnemyInfo{ id="elite",     name="Tinh Anh",      desc="Quái lớn, nhiều chiêu, rớt nhiều EXP.",                    color=new Color(1f,0.3f,0.95f) },
        new EnemyInfo{ id="boss",      name="Trùm",          desc="Xuất hiện khi hết giờ.",                                    color=new Color(1f,0.3f,0.1f) },
    };

    // ---------- Quái (có cache trong bộ nhớ để không đọc PlayerPrefs mỗi lần spawn / chết) ----------
    static Dictionary<string, int> seenCache, killCache;
    static int unsavedKills;

    static Dictionary<string, int> Seen => seenCache ??= Load(EnemiesSeenKey);
    static Dictionary<string, int> Kills => killCache ??= Load(EnemiesKilledKey);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        seenCache = null; killCache = null; unsavedKills = 0;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Flush();
        Application.quitting += Flush;
    }

    public static void RecordEnemySeen(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        var d = Seen;
        if (d.ContainsKey(id)) return;
        d[id] = 1; Save(EnemiesSeenKey, d); OnChanged?.Invoke();
    }

    public static void RecordEnemyKill(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        var d = Kills;
        d.TryGetValue(id, out int c); d[id] = c + 1;
        unsavedKills++;
        RecordEnemySeen(id);
        // ghi vào bộ nhớ mỗi 200 con; ghi xuống đĩa khi đổi scene / thoát (trước đây ghi đĩa mỗi 25 con => khựng giữa trận)
        if (unsavedKills >= 200) { Save(EnemiesKilledKey, killCache); unsavedKills = 0; }
    }

    /// <summary>Ghi nốt số quái đã hạ xuống PlayerPrefs (tự gọi khi đổi scene / thoát game).</summary>
    public static void Flush()
    {
        if (killCache != null && unsavedKills > 0) { Save(EnemiesKilledKey, killCache); unsavedKills = 0; }
        PlayerPrefs.Save();
    }

    public static bool HasSeen(string id) => DevUnlockAll || Seen.ContainsKey(id);
    public static int KillCount(string id) { Kills.TryGetValue(id, out int c); return c; }

    // ---------- Nâng cấp ----------
    public static void RecordUpgrade(string title, string detail)
    {
        if (string.IsNullOrWhiteSpace(title)) return;
        string key = Clean(title);
        var d = Load(UpgradesKey);
        d.TryGetValue(key, out int c); d[key] = c + 1;
        Save(UpgradesKey, d);

        var run = Load(LastRunUpgradesKey);
        run.TryGetValue(key, out int rc); run[key] = rc + 1;
        Save(LastRunUpgradesKey, run);

        SnapshotRunArcana();
        OnChanged?.Invoke();
    }

    public static Dictionary<string, int> TotalUpgrades() => Load(UpgradesKey);
    public static Dictionary<string, int> LastRunUpgrades() => Load(LastRunUpgradesKey);

    public static void BeginRun()
    {
        PlayerPrefs.SetString(LastRunUpgradesKey, "");
        PlayerPrefs.SetString(LastRunArcanaKey, "");
        ChestWeaponLibrary.ResetRun();
    }

    // ---------- Arcana ----------
    /// <summary>Lưu danh sách arcana đang có (trong ván) để menu hiển thị lại.</summary>
    public static void SnapshotRunArcana()
    {
        var names = new List<string>();
        string eq = PlayerProgressStore.EquippedArcanaId;
        if (!string.IsNullOrEmpty(eq)) names.Add(eq);
        if (WeaponManager.Instance != null && WeaponManager.Instance.activeArcanas != null)
            foreach (var a in WeaponManager.Instance.activeArcanas)
                if (a != null && !string.IsNullOrEmpty(a.arcanaName) && !names.Contains(a.arcanaName)) names.Add(a.arcanaName);
        PlayerPrefs.SetString(LastRunArcanaKey, string.Join("|", names));
    }

    public static List<string> CurrentArcanaNames()
    {
        var list = new List<string>();
        if (WeaponManager.Instance != null && WeaponManager.Instance.activeArcanas != null)
        {
            foreach (var a in WeaponManager.Instance.activeArcanas)
                if (a != null && !string.IsNullOrEmpty(a.arcanaName)) list.Add(a.arcanaName);
            if (list.Count > 0) return list;
        }
        string raw = PlayerPrefs.GetString(LastRunArcanaKey, "");
        if (!string.IsNullOrEmpty(raw)) list.AddRange(raw.Split('|'));
        return list;
    }

    // ---------- Tiện ích lưu ----------
    static string Clean(string s) => s.Replace("|", " ").Replace("^", " ").Replace("\n", " ").Trim();

    static Dictionary<string, int> Load(string key)
    {
        var d = new Dictionary<string, int>();
        string raw = PlayerPrefs.GetString(key, "");
        if (string.IsNullOrEmpty(raw)) return d;
        foreach (var part in raw.Split('|'))
        {
            int i = part.LastIndexOf('^');
            if (i <= 0) continue;
            if (int.TryParse(part.Substring(i + 1), out int c)) d[part.Substring(0, i)] = c;
        }
        return d;
    }

    static void Save(string key, Dictionary<string, int> d)
    {
        var parts = new List<string>(d.Count);
        foreach (var kv in d) parts.Add(kv.Key + "^" + kv.Value);
        PlayerPrefs.SetString(key, string.Join("|", parts));
    }
}
