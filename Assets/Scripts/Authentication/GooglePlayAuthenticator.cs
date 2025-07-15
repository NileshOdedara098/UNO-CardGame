#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using System.Threading.Tasks;
using UnityEngine;

public static class GooglePlayAuthenticator
{
    public static void Initialize()
    {
        PlayGamesClientConfiguration config = new PlayGamesClientConfiguration.Builder()
            .RequestServerAuthCode(false) // Set to true if using backend authentication
            .RequestIdToken() // Important for Firebase or other services
            .Build();

        PlayGamesPlatform.InitializeInstance(config);
        PlayGamesPlatform.Activate();
    }

    public static async Task<string> GetAuthCode()
    {
        TaskCompletionSource<string> authCodeTask = new TaskCompletionSource<string>();

        Social.localUser.Authenticate(success =>
        {
            if (success)
            {
                string authCode = PlayGamesPlatform.Instance.GetServerAuthCode();
                authCodeTask.SetResult(authCode);
            }
            else
            {
                authCodeTask.SetException(new System.Exception("Google Play Login Failed!"));
            }
        });

        return await authCodeTask.Task;
    }
}
#endif
