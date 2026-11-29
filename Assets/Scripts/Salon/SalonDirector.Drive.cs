using UnityEngine;

/// <summary>
/// Araba galerisinde test sürüşü: vitrindeki arabaya yaklaşıp SÜR'e basınca aynı modelin sürülebilir kopyası
/// galerinin önündeki caddeye konur, oyuncu arabaya biner, kamera arabanın arkasına geçer.
/// Cadde iki ucundan ormanlık çevre yoluna bağlanır (City.BuildRing). E / Esc ya da "Arabadan in" ile sürüş biter,
/// oyuncu galerinin kapısına döner.
/// </summary>
public partial class SalonDirector
{
    CarDrive car;
    int carModel;
    float driveStart;

    bool Driving => car != null;

    void StartDrive(int i)
    {
        if (car != null) return;
        if (i < 0 || i >= CarDrive.Models.Length) i = 0;
        var t = CarDrive.Spawn(CarDrive.Models[i].id, null, City.DriveStart, Quaternion.Euler(0, 90f, 0));
        if (t == null) { Show(T("Bu araba şu an test sürüşüne hazır değil"), 2f); return; }
        carModel = i;
        car = t.gameObject.AddComponent<CarDrive>();
        car.Init();
        player.gameObject.SetActive(false);
        chase.target = t;
        chase.driving = true;
        chase.Snap();
        driveStart = Time.time;
        fadeUntil = Time.time + 1.2f;
        Hint(HtmlInput.Touch
            ? T("Test sürüşü: {0}. Çubukla gaz / fren ve direksiyon. Cadde iki uçtan ormandaki çevre yoluna bağlanır.", T(CarDrive.Models[i].name))
            : T("Test sürüşü: {0}. W gaz · S fren / geri · A D direksiyon · E ya da Esc arabadan in. Cadde iki uçtan ormandaki çevre yoluna bağlanır.", T(CarDrive.Models[i].name)), 9f);
    }

    void EndDrive()
    {
        if (car == null) return;
        Destroy(car.gameObject);
        car = null;
        player.gameObject.SetActive(true);
        player.Teleport(City.DriveReturn, Quaternion.Euler(0, 180f, 0));
        chase.target = player.transform;
        chase.driving = false;
        chase.Snap();
        fadeUntil = Time.time + 1.2f;
        TouchControls.InteractLabel = T("İŞLEM");
        Show(T("Test sürüşü bitti · {0}", T(CarDrive.Models[carModel].name)), 2.5f);
    }

    /// <summary>SalonDirector.Update içinden: sürüşteyken normal yürüme/işlem akışı yerine çalışır.</summary>
    void DriveTick()
    {
        TouchControls.InteractLabel = T("İN");
        if (Time.time - driveStart < 0.4f) return;   // binerken basılan E hemen indirmesin
        if (InputReader.InteractPressed() || InputReader.BackPressed()) EndDrive();
    }

    void DrawDrive()
    {
        if (car == null) return;
        float w = 210, h = 74;
        var r = new Rect(W - w - 12, H - h - (HtmlInput.Touch ? 150 : 40), w, h);
        PanelBox(r);
        GUI.Label(new Rect(r.x + 12, r.y + 4, w - 24, 40), $"<size=30><b>{Mathf.RoundToInt(car.Kmh)}</b></size> <color=#FFD54A>km/s</color>", label);
        GUI.Label(new Rect(r.x + 12, r.y + 44, w - 24, 24), T(CarDrive.Models[carModel].name), small);
        if (GUI.Button(new Rect(W - 162, HtmlInput.Touch ? 132 : 124, 150, 44), $"<b>{T("Arabadan in")}</b>", btn)) EndDrive();
        if (!HtmlInput.Touch)
            GUI.Label(new Rect(14, H - 30, W - 28, 26), T("W gaz · S fren / geri · A D direksiyon · E ya da Esc arabadan in"), small);
    }
}
