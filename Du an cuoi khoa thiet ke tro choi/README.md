# Survivor 2D

Trò chơi sinh tồn theo bầy (survivor / horde) góc nhìn 2D từ trên xuống, làm bằng Unity. Nhân vật tự động tấn công, người chơi di chuyển để né quái, lên cấp để chọn thẻ nâng cấp, mở rương lấy vũ khí mới và hạ Trùm khi hết giờ. Lấy cảm hứng từ Vampire Survivors.


## Thành viên

| Họ tên | MSSV |
|---|---|
| Lê Hoàng Khải | 49.01.104.064 |
| Nguyễn Đức Thành | 50.01.104.149 |
| Lư Kim Nguyên | 49.01.104.098 |
| Châu Kiến Lâm | 50.01.104.082 |
| Giang Lê Khang | 49.01.104.065 |

## Tính năng chính

- **5 nhân vật**, mỗi nhân vật có vũ khí khởi đầu và nâng cấp đặc trưng riêng. Một số nhân vật cần mở khóa bằng cách hoàn thành điều kiện trong game.
- **11 vũ khí đặc biệt** và **8 vũ khí từ rương**, kèm cơ chế tiến hóa vũ khí súng.
- **5 nguyên tố** (Lửa, Băng, Điện, Độc, Chảy máu), cộng hưởng giữa vũ khí và các phản ứng nguyên tố (Hơi Nước, Quá Tải, Khói Độc, Độc Hóa, Phóng Xạ, Từ Trường).
- **Lên cấp và thẻ nâng cấp**: mỗi lần lên cấp chọn 1 trong 4 thẻ; có thẻ chỉ số mở rộng và Arcana.
- **Rương và roulette** vũ khí.
- **6 loại quái**, Tinh Anh và **Trùm cuối** có AI nhiều nhịp đòn.
- **3 độ khó**: Dễ (5 phút), Thường (10 phút), Khó (15 phút).
- **Hệ thống Vàng**: nhận Vàng cuối ván để nâng cấp chỉ số gốc trong menu **Collection**; **Library** để xem quái đã gặp, nâng cấp đã nhận và Arcana.
- Lưu tiến trình bằng `PlayerPrefs`, cài đặt đồ họa và âm thanh (AudioMixer nhiều kênh).

## Công nghệ

| Thành phần | Mục đích |
|---|---|
| Unity 6000.3.29f1 | Engine làm game |
| C# | Ngôn ngữ lập trình |
| Universal Render Pipeline (2D) | Hiển thị đồ họa 2D |
| Input System | Nhận phím điều khiển |
| Cinemachine | Camera bám theo nhân vật |
| TextMeshPro, uGUI | Giao diện |
| Mermaid | Vẽ sơ đồ UML trong báo cáo |

Thư viện bên ngoài: TopDownController2D (giấy phép MIT, Y. Trupot) và MyPooler (Unity Asset Store, Carlinhu).

## Cách mở và chạy

1. Cài **Unity Hub** và Unity Editor **6000.3.29f1** (đúng phiên bản trong `ProjectSettings/ProjectVersion.txt`).
2. Clone repo:
   ```bash
   git clone https://github.com/LeoChau7569/Cuoi-khoa-thiet-ket-game.git
   ```
3. Trong Unity Hub chọn **Add project from disk**, trỏ tới thư mục chứa `Assets`, `Packages`, `ProjectSettings`.
4. Mở scene `Assets/Scenes/MainMenu.unity`, bấm **Play**.

Lần mở đầu tiên Unity sẽ import tài nguyên và tạo thư mục `Library`, nên có thể mất vài phút.

Thứ tự scene trong Build Settings: `MainMenu` → `GameTest` (màn chơi) → `Settings`.

## Điều khiển

| Phím | Chức năng |
|---|---|
| W A S D hoặc các phím mũi tên | Di chuyển |
| Esc | Tạm dừng |

Nhân vật tự động tấn công, không cần bấm phím bắn.

## Cấu trúc thư mục

```
Assets/
  Scenes/            Các scene (MainMenu, GameTest, Settings, ...)
  Prefab/            GameRoot và các prefab dùng chung, Pool/ cho đạn và quái
  Resources/         Sprite và map nạp lúc chạy
  Data/              ScriptableObject vũ khí, Arcana, passive
  Scripts/
    Core/            Điều phối ván chơi, menu, cấp độ, rương, lưu dữ liệu
    Combat/          Vũ khí, đạn, nguyên tố, Arcana
    Enemy/           Quái, Trùm
    Player/          Chỉ số và máu của người chơi
    Map/             Điểm sinh rương, điểm xuất hiện người chơi
    Audio/           AudioManager, cài đặt âm thanh
    Editor/          Công cụ trong Unity Editor (dựng map, ...)
  MyPooler/          Thư viện object pooling
```
