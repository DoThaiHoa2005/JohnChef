#if ANDROID
using Android.Webkit;
using Microsoft.Maui.Handlers;
#endif

namespace JohnChef.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
#if ANDROID
        WebViewHandler.Mapper.AppendToMapping("JohnChefWebView", (handler, _) =>
        {
            var s = handler.PlatformView.Settings;
            s.JavaScriptEnabled = true;
            s.DomStorageEnabled = true;
            s.DatabaseEnabled = true;
            s.MixedContentMode = MixedContentHandling.CompatibilityMode;
            CookieManager.Instance?.SetAcceptCookie(true);
            CookieManager.Instance?.SetAcceptThirdPartyCookies(handler.PlatformView, true);
        });
#endif
        return MauiApp.CreateBuilder().UseMauiApp<App>().Build();
    }
}
