using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyuncunun yaklaşıp E (telefonda İŞLEM) ile kullanabildiği şeyler: banko, banka veznesi, sandalye, ev bilgisayarı.
/// </summary>
public class Interactable : MonoBehaviour
{
    public static readonly List<Interactable> All = new List<Interactable>();

    public enum Kind { Counter, Teller, Seat, Computer, BusStop, Buffet, JobCenter, Estate, CarDealer, Auction, Shop, Parent, Duel, Door, Podium, Hinge, Phone, TestDrive, Brand, Tourism, Factory, House }
    public Kind kind;
    public string prompt = "";
    public string buttonLabel = "İŞLEM";
    public float range = 2.4f;
    public Vector3 localPoint;     // oyuncunun durması gereken nokta (yerel)
    public Kiosk counter;
    public Seat seat;
    public Hinge hinge;            // kapı / gardrop kapağı (Kind.Hinge)
    public int arg;                // durak / dükkân / ebeveyn sırası

    public Vector3 Point => transform.TransformPoint(localPoint);

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public static Interactable Make(GameObject g, Kind kind, Vector3 localPoint, string prompt, string button, float range = 2.4f)
    {
        var i = g.AddComponent<Interactable>();
        i.kind = kind;
        i.localPoint = localPoint;
        i.prompt = prompt;
        i.buttonLabel = button;
        i.range = range;
        return i;
    }
}

/// <summary>Oturulabilir sandalye: oturma noktası ve baktığı yön.</summary>
public class Seat : MonoBehaviour
{
    public bool taken;
    /// <summary>Çalışma masası koltuğu: oturunca kamera bu ekrana yaklaşır (ileri yönü ekrandan oyuncuya bakar).</summary>
    public Transform focus;
    /// <summary>Kameranın odağa göre yerel konumu (masada ekranın önü; bankada oyuncunun omzunun üstü).</summary>
    public Vector3 camLocal = new Vector3(0, 0.06f, 0.85f);
    /// <summary>Banka sandalyesi: oturunca temsilci kredi bilgisi verir, kredi/borç ekranı açılır.</summary>
    public bool bank;
    public TextMesh speech;
    public string idleSpeech;
    public Vector3 SitPosition => transform.position;
    public Quaternion SitRotation => transform.rotation;
}
