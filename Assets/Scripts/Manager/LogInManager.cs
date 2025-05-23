using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Firebase.Auth;
using GooglePlayGames;
using GooglePlayGames.BasicApi;

public class LogInManager : SingletonPunCallbacks<LogInManager>
{
    [SerializeField] private Text connectionInfoText;
    [SerializeField] private Text GPGSInfoText;
    [SerializeField] private Text FirebaseInfoText;

    FirebaseAuth m_fbAuth;

    int m_iFlagMobile = 0;

    private void Start()
    {
        //Screen.SetResolution(960, 540, false);
        GPGSInfoText.gameObject.SetActive(false);
        FirebaseInfoText.gameObject.SetActive(false);

#if UNITY_ANDROID
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        GPGSInfoText.gameObject.SetActive(true);
        FirebaseInfoText.gameObject.SetActive(true);
#endif

        // 이거 쓰면 더 빨라진다는데 정확힌 모름
        PhotonNetwork.SendRate = 60;
        PhotonNetwork.SerializationRate = 30;

        PhotonNetwork.ConnectUsingSettings();   // 여기서 connect가 완료되면 OnConnectedToMaster() 함수가 자동으로 호출된다.

        connectionInfoText.text = "Connecting to Master Server...";
    }

    private void Update()
    {
        if(m_iFlagMobile==1)
        {
            FirebaseInfoText.text = "Firebase Success";
            SceneManager.LoadScene("Lobby");
        }
    }

    public override void OnConnectedToMaster()
    {
        //joinButton.interactable = true;
        connectionInfoText.text = "Online : Connected to Master Server";

        if (Application.platform != RuntimePlatform.IPhonePlayer && Application.platform != RuntimePlatform.Android)
            SceneManager.LoadScene("Lobby");
        else
        {
            // SceneManager.LoadScene("Lobby");    // TODO: 블루스택 구동용 코드이므로 실제 빌드에선 반드시 지우고 ConnectGoogle(); 를 활성화해야함
#if UNITY_ANDROID
            ConnectGoogle();
#endif
        }
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        connectionInfoText.text = $"Offline : Connection Disabled {cause.ToString()} - Try reconnecting...";

        PhotonNetwork.ConnectUsingSettings();   // 접속에 실패해도 재접속 시도
    }


#if UNITY_ANDROID
    public void ConnectGoogle()
    {
        PlayGamesPlatform.InitializeInstance(new PlayGamesClientConfiguration.Builder()
            .RequestIdToken()
            .RequestEmail()
            .Build());
        PlayGamesPlatform.DebugLogEnabled = true;
        PlayGamesPlatform.Activate();

        m_fbAuth = FirebaseAuth.DefaultInstance;

        TryGoogleLogin();
    }
#endif

#if UNITY_ANDROID
    public void TryGoogleLogin()
    {
        PlayGamesPlatform.Instance.Authenticate(SignInInteractivity.CanPromptAlways, (success) =>
        {
            if (success == SignInStatus.Success)
            {
                GPGSInfoText.text = "Google " + success;
                StartCoroutine(TryFirebaseLogin());
            }
            else
            {
                GPGSInfoText.text = "Google " + success;
            }
        });
    }
#endif

#if UNITY_ANDROID
    public void TryGoogleLogout()
    {
        if (Social.localUser.authenticated)
        {
            ((PlayGamesPlatform)Social.Active).SignOut();
            m_fbAuth.SignOut();
        }
    }
#endif

#if UNITY_ANDROID
    IEnumerator TryFirebaseLogin()
    {
        while (string.IsNullOrEmpty(((PlayGamesLocalUser)Social.localUser).GetIdToken()))
        {
            yield return null;
        }

        string idToken = ((PlayGamesLocalUser)Social.localUser).GetIdToken();

        Credential credential = GoogleAuthProvider.GetCredential(idToken, null);

        m_fbAuth.SignInWithCredentialAsync(credential).ContinueWith(task =>
        {
            if (task.IsCanceled)
            {
                FirebaseInfoText.text = "Firebase Canceled";
            }
            else if (task.IsFaulted)
            {
                FirebaseInfoText.text = "Firebase Faulted";
            }
            else
            {
                m_iFlagMobile = 1;
            }
        });
    }
#endif
}
