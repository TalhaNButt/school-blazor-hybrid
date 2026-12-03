using Android.App;
using Android.Content;
using Android.Content.PM;
using MauiWebAuthenticatorCallbackActivity = Microsoft.Maui.Authentication.WebAuthenticatorCallbackActivity;

namespace MyHybridApp2;

[Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = "myhybridapp2",
    DataHost = "callback")]
public sealed class KeycloakWebAuthenticatorCallbackActivity : MauiWebAuthenticatorCallbackActivity
{
}
