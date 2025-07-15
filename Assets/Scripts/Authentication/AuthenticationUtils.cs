using UnityEngine;
using Unity.Services.Authentication;
using Unity.Services.Core;
using System.Threading.Tasks;

public static class AuthenticationUtils
{
    #region Initialization
    public static async Task InitializeAuthentication()
    {
        if (UnityServices.State == ServicesInitializationState.Initialized)
            return;

        await UnityServices.InitializeAsync();
    }
    #endregion

    #region Login As Guest
    //public static async Task LoginAsGuest()
    public static async Task<AuthenticationResult> LoginAsGuest()
    {
        await InitializeAuthentication();

        try
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"Guest Login Successful! Player ID: {AuthenticationService.Instance.PlayerId}");
            return new AuthenticationResult(true, $"Guest Login Successful! Player ID: {AuthenticationService.Instance.PlayerId}", AuthenticationType.Guest);
        }
        catch (AuthenticationException ex)
        {
            Debug.LogError($"Guest Login Failed: {ex.Message}");
            return new AuthenticationResult(false, $"Guest Login Failed: {ex.Message}", AuthenticationType.Guest);
        }
    }

    #endregion

    #region Login As Google Play Games
#if UNITY_ANDROID
    public static async Task<AuthenticationResult> LoginWithGooglePlay()
    {
        {
        await InitializeAuthentication();
        
        try
        {
            string authCode = await GooglePlayAuthenticator.GetAuthCode();
            await AuthenticationService.Instance.SignInWithGoogleAsync(authCode);
            Debug.Log($"Google Play Login Successful! Player ID: {AuthenticationService.Instance.PlayerId}");
            return new AuthenticationResult(true, $"Google Play Login Successful! Player ID: {AuthenticationService.Instance.PlayerId}", AuthenticationType.GooglePlayGames);
        }
        catch (AuthenticationException ex)
        {
            Debug.LogError($"Google Play Login Failed: {ex.Message}");
            return new AuthenticationResult(false, $"Google Play Login Failed: {ex.Message}", AuthenticationType.GooglePlayGames);
        }
    }
#endif
    #endregion

    #region Login As Apple Game Center
#if UNITY_IOS
    public static async Task<AuthenticationResult> LoginWithAppleGameCenter()
    {
        await InitializeAuthentication();
        
        try
        {
            var credential = await GameCenterAuthenticator.GetCredential();
            await AuthenticationService.Instance.SignInWithAppleAsync(credential);
            Debug.Log($"Apple Game Center Login Successful! Player ID: {AuthenticationService.Instance.PlayerId}");
            return new AuthenticationResult(true, $"Apple Game Center Login Successful! Player ID: {AuthenticationService.Instance.PlayerId}", AuthenticationType.AppleGameCenter);
        }
        catch (AuthenticationException ex)
        {
            Debug.LogError($"Apple Game Center Login Failed: {ex.Message}");
            return new AuthenticationResult(false, $"Apple Game Center Login Failed: {ex.Message}", AuthenticationType.AppleGameCenter);
        }
    }
#endif
    #endregion

    #region Helper Class

    public enum AuthenticationType { Guest, GooglePlayGames, AppleGameCenter }

    public class AuthenticationResult
    {
        public bool IsSuccess { get; private set; }
        public string Message { get; private set; }
        public AuthenticationType AuthType { get; private set; }

        public AuthenticationResult(bool isSuccess, string message, AuthenticationType authType)
        {
            IsSuccess = isSuccess;
            Message = message;
            AuthType = authType;
        }
    }

    #endregion

}
