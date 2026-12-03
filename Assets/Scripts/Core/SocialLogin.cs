using System;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Trade of MTBS hesabı için Google / Apple ile giriş (Trade of MTBS uygulamasıyla aynı sunucu uçları).
/// Web: Social.jslib (mutesebbis.tr köprü sayfası). Android: Credential Manager ile Google (Plugins/Android/SocialAuth.androidlib).
/// iOS: Apple (ASAuthorization) + Google (ASWebAuthenticationSession, PKCE) — Plugins/iOS/SocialAuth.mm.
/// Sonuç <see cref="Received"/> ile gelir: (sağlayıcı, kimlik jetonu, ad, hata). Hata "iptal" ise kullanıcı vazgeçmiştir.
/// </summary>
public class SocialLogin : MonoBehaviour
{
#if MUTESEBBIS3D
    /// <summary>Müteşebbis 3D: Google web istemcisi "Mutesebbis Web" (GCP projesi mutesebbis); Android istemcisi
    /// com.bavsla.mutesebbis3d + imza SHA-1'leriyle aynı projede açılmalı.</summary>
    public const string GoogleServerClientId = "173862532629-0jev9ur83clfeqsejfanh0rcfrk3qvu8.apps.googleusercontent.com";

    /// <summary>iOS OAuth istemcisi (GCP mutesebbis, Bundle ID com.bavsla.mutesebbis3d). Boşsa iOS'ta Google düğmesi gizlenir.</summary>
    public const string GoogleIosClientId = "";
#else
    /// <summary>Google web istemcisi (GCP projesi trade-of-mtbs). Android'de ID token'ın aud'u budur; sunucu kabul eder.</summary>
    public const string GoogleServerClientId = "935868935496-9jca4ostje38297p4sc7k6tvj52c577n.apps.googleusercontent.com";

    /// <summary>iOS OAuth istemcisi (Bundle ID com.bavsla.tmtbs3d). Boşsa iOS'ta Google düğmesi gizlenir.</summary>
    public const string GoogleIosClientId = "935868935496-2gnpu0ub1g8b6sce7i19flfbsjm9npuc.apps.googleusercontent.com";
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void SocialStart(string provider);
    [DllImport("__Internal")] static extern string SocialPending();
#elif UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void TmSocialApple();
    [DllImport("__Internal")] static extern void TmAppleButtonShow(float x, float y, float w, float h, float vx, float vy, float vw, float vh, int enabled);
    [DllImport("__Internal")] static extern void TmAppleButtonHide();
    [DllImport("__Internal")] static extern void TmSocialGoogle(string iosClientId);
    static void SocialStart(string provider)
    {
        if (provider == "apple") TmSocialApple();
        else TmSocialGoogle(GoogleIosClientId);
    }
    static string SocialPending() => null;
#elif UNITY_ANDROID && !UNITY_EDITOR
    static void SocialStart(string provider)
    {
        if (provider != "google") { Deliver(provider, "", "", "Bu cihazda desteklenmiyor"); return; }
        try
        {
            using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            var act = up.GetStatic<AndroidJavaObject>("currentActivity");
            using var cls = new AndroidJavaClass("com.bavsla.social.SocialAuth");
            cls.CallStatic("google", act, GoogleServerClientId, new AndroidCallback());
        }
        catch (Exception e) { Deliver("google", "", "", e.Message); }
    }
    static string SocialPending() => null;

    class AndroidCallback : AndroidJavaProxy
    {
        public AndroidCallback() : base("com.bavsla.social.SocialAuth$Callback") { }
        // Java tarafında arka iş parçacığından çağrılır: ana iş parçacığına Update'te aktarılır.
        public void onResult(string provider, string token, string name, string error) => Deliver(provider, token, name, error);
    }
#else
    static void SocialStart(string provider) { Deliver(provider, "", "", "Sosyal giriş bu platformda yok"); }
    static string SocialPending() => null;
#endif

#if UNITY_WEBGL || UNITY_ANDROID
    public const bool Available = true;
#elif UNITY_IOS
    public const bool Available = true;
#else
    public const bool Available = false;
#endif

    /// <summary>Google düğmesi gösterilsin mi (iOS'ta istemci kimliği tanımlıysa).</summary>
    public static bool GoogleAvailable
    {
        get
        {
#if UNITY_IOS
            return GoogleIosClientId.Length > 0;
#else
            return Available;
#endif
        }
    }

    /// <summary>Apple ile giriş yalnız web ve iOS'ta (Trade of MTBS uygulamasında olduğu gibi Android'de yok).</summary>
    public static bool AppleAvailable
    {
        get
        {
#if UNITY_WEBGL || UNITY_IOS
            return true;
#else
            return false;
#endif
        }
    }

    public static SocialLogin I { get; private set; }
    public static event Action<string, string, string, string> Received;
    static string pending;
    static readonly object gate = new object();
    static string queued;

    public static void Ensure()
    {
        if (I != null) return;
        var g = new GameObject("SocialLogin"); // jslib / iOS eklentisi bu adla SendMessage yapar
        DontDestroyOnLoad(g);
        I = g.AddComponent<SocialLogin>();
        try { pending = SocialPending(); } catch { pending = null; }
    }

    /// <summary>Sayfa yönlendirmeyle döndüyse bekleyen sonucu bir kez verir.</summary>
    public static bool TakePending(out string provider, out string token, out string name, out string error)
    {
        provider = token = name = error = "";
        if (string.IsNullOrEmpty(pending)) return false;
        Split(pending, out provider, out token, out name, out error);
        pending = null;
        return true;
    }

    const string AccKey = "mutesebbis_dunya_sosyal_hesap";

    /// <summary>Web'de sayfa yönlendirmeyle dönünce girişin hangi hesap türü için başlatıldığı ("tm" / "mt").</summary>
    public static string PendingAccount
    {
        get { try { return PlayerPrefs.GetString(AccKey, "tm"); } catch { return "tm"; } }
    }

    public static void Begin(string provider, string account = "tm")
    {
        Ensure();
        try { PlayerPrefs.SetString(AccKey, account); PlayerPrefs.Save(); } catch { }
        SocialStart(provider);
    }

    /// <summary>Herhangi bir iş parçacığından sonucu sıraya koyar; Update'te ana iş parçacığında dağıtılır.</summary>
    static void Deliver(string provider, string token, string name, string error)
    {
        lock (gate) queued = string.Join("\u0001", provider ?? "", token ?? "", name ?? "", error ?? "");
    }

#if UNITY_IOS && !UNITY_EDITOR
    public const bool NativeAppleButton = true;
#else
    public const bool NativeAppleButton = false;
#endif
    static Action appleTap;
    static int appleFrame = -10;
    static bool appleShown;

    /// <summary>
    /// iOS: Apple'ın kendi düğmesini IMGUI'de ayrılan yere koyar (elle çizilen düğme Guideline 4 reddi alır).
    /// Yalnız Repaint'te çağrılır; çağrılmayan karede düğme gizlenir. view: kaydırma alanı, tuval birimiyle.
    /// </summary>
    public static void PlaceAppleButton(Rect r, Rect view, float scale, bool enabled, Action tap)
    {
#if UNITY_IOS && !UNITY_EDITOR
        Ensure();
        appleTap = tap;
        if (HtmlInput.Open_ || AppView.IsOpen) return; // klavye ya da uygulama penceresi açıkken gizli
        // GUIToScreenPoint'in GUI.matrix'i katıp katmadığından bağımsız piksel konumu
        Vector2 a = GUIUtility.GUIToScreenPoint(new Vector2(r.x, r.y));
        Vector2 b = GUIUtility.GUIToScreenPoint(new Vector2(r.x + 100f, r.y));
        float k = Mathf.Max(0.01f, (b.x - a.x) / 100f);
        a *= scale / k;
        float sw = Screen.width, sh = Screen.height;
        TmAppleButtonShow(a.x / sw, a.y / sh, r.width * scale / sw, r.height * scale / sh,
            view.x * scale / sw, view.y * scale / sh, view.width * scale / sw, view.height * scale / sh, enabled ? 1 : 0);
        appleFrame = Time.frameCount;
        appleShown = true;
#endif
    }

    // Eklenti çağırır (TmAppleButton)
    public void OnAppleTap(string _)
    {
        if (appleShown) appleTap?.Invoke();
    }

    void LateUpdate()
    {
#if UNITY_IOS && !UNITY_EDITOR
        if (appleShown && Time.frameCount - appleFrame > 2)
        {
            appleShown = false;
            TmAppleButtonHide();
        }
#endif
    }

    void OnDisable()
    {
#if UNITY_IOS && !UNITY_EDITOR
        TmAppleButtonHide();
#endif
    }

    void Update()
    {
        string m;
        lock (gate) { m = queued; queued = null; }
        if (m != null) OnSocial(m);
    }

    static void Split(string msg, out string provider, out string token, out string name, out string error)
    {
        var p = msg.Split('\u0001');
        provider = p.Length > 0 ? p[0] : "";
        token = p.Length > 1 ? p[1] : "";
        name = p.Length > 2 ? p[2] : "";
        error = p.Length > 3 ? p[3] : "";
    }

    public void OnSocial(string msg)
    {
        Split(msg ?? "", out var provider, out var token, out var name, out var error);
        Received?.Invoke(provider, token, name, error);
    }
}
