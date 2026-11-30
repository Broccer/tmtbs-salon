// Müteşebbis uygulamasını (mutesebbis.tr/uygulama/) oyunun üstünde WKWebView ile açar.
// Üstte oyunun "Oyuna dön" şeridi için ekran yüksekliğinin topFrac kadarı boş bırakılır.
#import <UIKit/UIKit.h>
#import <WebKit/WebKit.h>

extern UIViewController* UnityGetGLViewController(void);

static WKWebView* gAppView = nil;
static float gTopFrac = 0.09f;

static void AppViewLayout(void)
{
    if (gAppView == nil) return;
    UIView* root = UnityGetGLViewController().view;
    CGRect b = root.bounds;
    CGFloat top = b.size.height * gTopFrac;
    gAppView.frame = CGRectMake(0, top, b.size.width, b.size.height - top);
}

extern "C" {

void _AppViewOpen(const char* url, float topFrac)
{
    NSString* s = [NSString stringWithUTF8String:url ? url : ""];
    gTopFrac = topFrac;
    dispatch_async(dispatch_get_main_queue(), ^{
        if (gAppView == nil) {
            WKWebViewConfiguration* cfg = [[WKWebViewConfiguration alloc] init];
            cfg.allowsInlineMediaPlayback = YES;
            gAppView = [[WKWebView alloc] initWithFrame:CGRectZero configuration:cfg];
            gAppView.autoresizingMask = UIViewAutoresizingFlexibleWidth | UIViewAutoresizingFlexibleHeight;
            gAppView.backgroundColor = [UIColor colorWithRed:0.06 green:0.07 blue:0.125 alpha:1];
            gAppView.opaque = NO;
            [UnityGetGLViewController().view addSubview:gAppView];
        }
        AppViewLayout();
        NSURL* u = [NSURL URLWithString:s];
        if (u) [gAppView loadRequest:[NSURLRequest requestWithURL:u]];
        gAppView.hidden = NO;
    });
}

void _AppViewRoute(const char* route)
{
    NSString* r = [[NSString stringWithUTF8String:route ? route : "/dashboard"] stringByReplacingOccurrencesOfString:@"'" withString:@""];
    dispatch_async(dispatch_get_main_queue(), ^{
        if (gAppView == nil) return;
        [gAppView evaluateJavaScript:[NSString stringWithFormat:@"window.location.hash='#%@';", r] completionHandler:nil];
    });
}

void _AppViewShow(int show)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (gAppView == nil) return;
        AppViewLayout();
        gAppView.hidden = show ? NO : YES;
    });
}

void _AppViewDestroy(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (gAppView == nil) return;
        [gAppView removeFromSuperview];
        gAppView = nil;
    });
}

}
