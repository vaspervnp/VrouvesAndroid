#if FREE
using Android.App;
using Google.Android.Gms.Ads;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using Xamarin.Google.UserMesssagingPlatform;

[assembly: MetaData("com.google.android.gms.ads.APPLICATION_ID", Value = Vrouves.Ads.APP_ID)]

namespace Vrouves;

/// <summary>Let's Go For Vrouves Free only: an AdMob banner under the game, on every screen.
/// First the consent message of Google's User Messaging Platform (the one set up under
/// Privacy &amp; messaging in AdMob, shown in the EEA, the UK and Switzerland); ads are
/// requested only once it allows them. The title screen offers the privacy options again
/// where the law asks for that.</summary>
public static class Ads
{
    public const string APP_ID = "ca-app-pub-4960483370558014~6594760012";
#if DEBUG
    // Google's test banner: a Debug build never shows real ads
    const string BANNER_ID = "ca-app-pub-3940256099942544/9214589741";
#else
    const string BANNER_ID = "ca-app-pub-4960483370558014/9505983482";
#endif
    const string TAG = "VrouvesAds";

    static Activity? activity;
    static IConsentInformation? consent;
    static FrameLayout? box;
    static AdView? banner;
    static bool started;

    /// <summary>the game's view, with the strip for the banner under it</summary>
    public static View Wrap(Activity a, View game)
    {
        activity = a;
        var root = new LinearLayout(a) { Orientation = Orientation.Vertical };
        root.SetBackgroundColor(Color.Black);
        root.AddView(game, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f));
        box = new FrameLayout(a);
        box.SetBackgroundColor(Color.Black);
        // a little space between the map's bottom row and the ad, against stray taps
        int gap = Dp(4);
        box.SetPadding(0, gap, 0, 0);
        root.AddView(box, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
        return root;
    }

    static int Dp(float dp) => (int)(dp * activity!.Resources!.DisplayMetrics!.Density + 0.5f);

    /// <summary>asks for consent where it is needed, then shows the banner</summary>
    public static void Start(Activity a)
    {
        activity = a;
        consent = UserMessagingPlatform.GetConsentInformation(a);
        var p = new ConsentRequestParameters.Builder().Build();
        consent.RequestConsentInfoUpdate(a, p,
            new UpdateOk(() => UserMessagingPlatform.LoadAndShowConsentFormIfRequired(a,
                new Dismissed(err =>
                {
                    if (err != null)
                        Android.Util.Log.Warn(TAG, $"consent form: {err.Message}");
                    if (consent.CanRequestAds())
                        StartAds();
                }))),
            new UpdateFailed(err =>
            {
                Android.Util.Log.Warn(TAG, $"consent info: {err?.Message}");
                // still asks with what was agreed before, if anything
                if (consent.CanRequestAds())
                    StartAds();
            }));
        // what was agreed on an earlier start allows ads at once
        if (consent.CanRequestAds())
            StartAds();
    }

    /// <summary>the privacy options item on the title screen: only where they must be offered</summary>
    public static bool PrivacyOptionsRequired =>
        consent != null && consent.PrivacyOptionsRequirementStatus == ConsentInformationPrivacyOptionsRequirementStatus.Required;

    public static void ShowPrivacyOptions()
    {
        if (activity == null)
            return;
        UserMessagingPlatform.ShowPrivacyOptionsForm(activity, new Dismissed(err =>
        {
            if (err != null)
                Android.Util.Log.Warn(TAG, $"privacy options: {err.Message}");
            if (consent != null && consent.CanRequestAds())
                StartAds();
        }));
    }

    static void StartAds()
    {
        if (started || activity == null || box == null)
            return;
        started = true;
        // a family game: ads rated for general audiences with parental guidance at most
        MobileAds.RequestConfiguration = MobileAds.RequestConfiguration.ToBuilder()
            .SetMaxAdContentRating(RequestConfiguration.MaxAdContentRatingPg).Build();
        MobileAds.Initialize(activity);
        var dm = activity.Resources!.DisplayMetrics!;
        // as wide as the screen, clear of a camera cutout at either end, and at most a leaderboard
        int widthDp = (int)Math.Min(dm.WidthPixels / dm.Density - 96, 728);
        banner = new AdView(activity)
        {
            AdUnitId = BANNER_ID,
            AdSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSize(activity, widthDp),
            AdListener = new Listener(),
        };
        box.AddView(banner, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent,
            ViewGroup.LayoutParams.WrapContent, GravityFlags.CenterHorizontal));
        banner.LoadAd(new AdRequest.Builder().Build());
    }

    public static void Resume() => banner?.Resume();

    public static void Pause() => banner?.Pause();

    public static void Destroy()
    {
        banner?.Destroy();
        banner = null;
        started = false;
        activity = null;
    }

    sealed class Listener : AdListener
    {
        public override void OnAdLoaded() => Android.Util.Log.Info(TAG, "banner loaded");

        public override void OnAdFailedToLoad(LoadAdError e) =>
            Android.Util.Log.Warn(TAG, $"banner failed: {e.Code} {e.Message}");
    }

    sealed class UpdateOk(Action ok) : Java.Lang.Object, IConsentInformationOnConsentInfoUpdateSuccessListener
    {
        public void OnConsentInfoUpdateSuccess() => ok();
    }

    sealed class UpdateFailed(Action<FormError?> failed) : Java.Lang.Object, IConsentInformationOnConsentInfoUpdateFailureListener
    {
        public void OnConsentInfoUpdateFailure(FormError? e) => failed(e);
    }

    sealed class Dismissed(Action<FormError?> done) : Java.Lang.Object, IConsentFormOnConsentFormDismissedListener
    {
        public void OnConsentFormDismissed(FormError? e) => done(e);
    }
}
#endif
