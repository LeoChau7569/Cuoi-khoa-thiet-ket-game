using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Nhập ↑ ↑ ↓ ↓ ← → ← → B A trong menu chính để mở khóa toàn bộ (mã dev bí mật).</summary>
public class KonamiCode : MonoBehaviour
{
    static readonly Key[] Sequence =
    {
        Key.UpArrow, Key.UpArrow, Key.DownArrow, Key.DownArrow,
        Key.LeftArrow, Key.RightArrow, Key.LeftArrow, Key.RightArrow, Key.B, Key.A
    };

    public System.Action<bool> OnToggled;
    int index;
    float lastKeyTime;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (index > 0 && Time.unscaledTime - lastKeyTime > 2.5f) index = 0;

        Key expected = Sequence[index];
        if (kb[expected].wasPressedThisFrame)
        {
            index++; lastKeyTime = Time.unscaledTime;
            if (index >= Sequence.Length)
            {
                index = 0;
                GameLibrary.DevUnlockAll = !GameLibrary.DevUnlockAll;
                OnToggled?.Invoke(GameLibrary.DevUnlockAll);
            }
            return;
        }

        // Bấm sai phím nào khác (trừ phím đầu hợp lệ) -> làm lại từ đầu
        foreach (var k in Sequence)
        {
            if (k == expected) continue;
            if (kb[k].wasPressedThisFrame)
            {
                index = (k == Sequence[0]) ? 1 : 0;
                lastKeyTime = Time.unscaledTime;
                return;
            }
        }
    }
}
