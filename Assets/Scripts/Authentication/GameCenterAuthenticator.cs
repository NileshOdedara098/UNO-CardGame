#if UNITY_IOS
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SocialPlatforms;
using UnityEngine.SocialPlatforms.GameCenter;

public static class GameCenterAuthenticator
{
    public static async Task<string> GetCredential()
    {
        TaskCompletionSource<string> credentialTask = new TaskCompletionSource<string>();

        Social.localUser.Authenticate(success =>
        {
            if (success)
            {
                credentialTask.SetResult(GameCenterPlatform.GetUserId());
            }
            else
            {
                credentialTask.SetException(new System.Exception("Game Center Login Failed!"));
            }
        });

        return await credentialTask.Task;
    }
}
#endif
