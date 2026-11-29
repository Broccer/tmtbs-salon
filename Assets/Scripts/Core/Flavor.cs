/// <summary>
/// Aynı kod iki mağaza uygulaması üretir: Trade of MTBS 3D (varsayılan) ve Müteşebbis 3D.
/// Müteşebbis 3D, derlemede MUTESEBBIS3D tanımıyla açılır (Editor/AndroidBuild.cs, -flavor mt):
/// yalnız Müteşebbis hesabı, hesap seçimi yok, Google girişi Müteşebbis'in GCP projesiyle.
/// </summary>
public static class Flavor
{
#if MUTESEBBIS3D
    public const bool Mt = true;
#else
    public const bool Mt = false;
#endif
}
