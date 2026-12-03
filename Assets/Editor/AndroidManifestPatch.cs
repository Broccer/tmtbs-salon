#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

/// <summary>
/// Unity etkinliği varsayılan olarak hardwareAccelerated="false" gelir; oyun içi WebView (AppView) o zaman yazılımla
/// çizilir ve Flutter web (WebGL) boş kalabilir. Gradle projesi üretildikten sonra etkinlikte açılır.
/// </summary>
public class AndroidManifestPatch : IPostGenerateGradleAndroidProject
{
    const string Ns = "http://schemas.android.com/apk/res/android";
    public int callbackOrder => 100;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        var doc = new XmlDocument();
        doc.Load(file);
        int n = 0;
        foreach (XmlElement a in doc.GetElementsByTagName("activity"))
        {
            if (!a.GetAttribute("name", Ns).Contains("UnityPlayer")) continue;
            a.SetAttribute("hardwareAccelerated", Ns, "true");
            n++;
        }
        doc.Save(file);
        Debug.Log("AndroidManifestPatch: hardwareAccelerated açılan etkinlik sayısı " + n + " (" + file + ")");
    }
}
#endif
