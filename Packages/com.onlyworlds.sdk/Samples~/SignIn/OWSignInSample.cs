using System.Threading;
using OnlyWorlds.Sdk;
using UnityEngine;

namespace OnlyWorlds.Samples
{
    /// <summary>
    /// A whole Sign in with OnlyWorlds on one screen: a Sign in button, the address to open by hand, the player's name
    /// and when the sign-in ends, and a Sign out button that revokes the token.
    /// </summary>
    /// <remarks>
    /// Drop this on a GameObject and press Play. Nothing is sent until you press Sign in, and with
    /// <c>Open Browser</c> off (the default) no browser opens either: the address is shown and logged, and you open it
    /// yourself. Tick it to have the sample open your browser, as a game would. The token stays in memory and is never
    /// shown or logged; a real game keeps it between runs where it keeps a credential.
    /// </remarks>
    public class OWSignInSample : MonoBehaviour
    {
        [Tooltip("Off: show the address and wait for you to open it. On: open the browser, as a game would.")]
        [SerializeField] private bool _openBrowser;

        [Tooltip("The API's address; empty for onlyworlds.com.")]
        [SerializeField] private string _baseUrl = "";

        private CancellationTokenSource _cancel;
        private OWSignInResult _signedIn;
        private string _address;
        private string _line = "Not signed in.";

        private OWClient Client() => new OWClient(new OWClientConfig
        {
            Transport = new UnityWebRequestTransport(),
            BaseUrl = string.IsNullOrEmpty(_baseUrl) ? null : _baseUrl,
        });

        private async void SignIn()
        {
            _cancel = new CancellationTokenSource();
            _line = "Waiting for the browser...";
            try
            {
                var options = new OWGameSignInOptions
                {
                    OnListening = url =>
                    {
                        _address = url;
                        Debug.Log("[OnlyWorlds sample] Open this address to sign in: " + url);
                    },
                };
                if (!_openBrowser) options.OpenUrl = _ => false; // the address above is the way in

                _signedIn = await Client().SignInForGameAsync(options, _cancel.Token);
                _line = $"Signed in as {_signedIn.Account.Username}, until {_signedIn.ExpiresAt}.";
                Debug.Log($"[OnlyWorlds sample] username {_signedIn.Account.Username}, expires_at {_signedIn.ExpiresAt}, "
                          + $"scope {_signedIn.Scope}");
            }
            catch (OWSignInError e)
            {
                _line = $"{e.Reason}: {e.Message}";
                Debug.Log("[OnlyWorlds sample] " + _line);
            }
            finally
            {
                _address = null;
                _cancel = null;
            }
        }

        private async void SignOut()
        {
            var signedIn = _signedIn;
            _signedIn = null;
            try
            {
                await new OWClient(new OWClientConfig
                {
                    ApiKey = signedIn.Token,
                    Transport = new UnityWebRequestTransport(),
                    BaseUrl = string.IsNullOrEmpty(_baseUrl) ? null : _baseUrl,
                }).RevokeAccountTokenAsync(signedIn.TokenId);
                _line = "Signed out: the token is revoked.";
            }
            catch (OWApiError e)
            {
                _line = "Signed out here; the revoke answered " + (int)e.StatusCode + ".";
            }

            Debug.Log("[OnlyWorlds sample] " + _line);
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(20, 20, 640, 240));
            GUILayout.Label(_line);
            if (_cancel != null)
            {
                if (_address != null) GUILayout.TextField(_address);
                if (GUILayout.Button("Cancel")) _cancel.Cancel();
            }
            else if (_signedIn == null)
            {
                if (GUILayout.Button("Sign in with OnlyWorlds")) SignIn();
            }
            else if (GUILayout.Button("Sign out"))
            {
                SignOut();
            }

            GUILayout.EndArea();
        }

        private void OnDestroy() => _cancel?.Cancel();
    }
}
