using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using Cinemachine;

public enum E_PlayerRole
{
    None, Civil, Mafia, Detective   // 미참여(관전), 시민, 마피아, 탐정
}

public enum E_PlayerState
{
    Alive, Missing, Dead, Spectator // 생존, 실종, 사망, 관전
}

public class PlayerController : MonoBehaviourPunCallbacks, IPunObservable, IPunInstantiateMagicCallback
{
    [SerializeField] Rigidbody2D m_vRigidBody;
    [SerializeField] PhotonView m_vPhotonView;
    public PhotonView a_vPhotonView { get { return m_vPhotonView; } }

    [SerializeField] GameObject m_vCharacterObject;
    [SerializeField] Collider2D m_vCharacterMoveCollider;

    [SerializeField] CharacterAnimationController m_vCharacterAnimationController;

    [SerializeField] WeaponController m_vWeaponController;
    public WeaponController a_vWeaponController { get { return m_vWeaponController; } }

    [SerializeField] CharacterUIController m_vCharacterUIController;
    public CharacterUIController a_vCharacterUIController { get { return m_vCharacterUIController; } }
    [SerializeField] Collider2D m_vCharacterUIClickCollider;

    [SerializeField] GameObject m_vScoreBoardItemPrefab;
    ScoreBoardItemController m_vScoreBoardItemController;

    private int m_iLastAttackerActorNumber = -1;         // 최근에 플레이어를 공격한 플레이어 id
    private int m_iLastDamagedWeaponID = -1;    // 최근에 플레이어를 공격한 무기 id
    public int a_iLastAttackerActorNumber { get { return m_iLastAttackerActorNumber; } set { m_iLastAttackerActorNumber = value; } }
    public int a_iLastDamagedWeaponID { get { return m_iLastDamagedWeaponID; } set { m_iLastDamagedWeaponID = value; } }

    //*************** Synchronization Properties *******************
    [SerializeField] private int m_iCurrentHealth;
    public int a_iCurrentHealth { get => m_iCurrentHealth; set => SetPropertyRPC(nameof(SetCurrentHealthRPC), value); }
    [PunRPC]
    void SetCurrentHealthRPC(int _iHealth)
    {
        m_iCurrentHealth = _iHealth;
        m_vCharacterUIController.a_iHealth = m_iCurrentHealth;
    }
    //******************************* Player State ********************************
    [SerializeField] private E_PlayerState m_ePlayerState;
    public E_PlayerState a_ePlayerState { get { return m_ePlayerState; } set { SetPropertyRPC(nameof(SetPlayerStateRPC), (int)value); } }
    [PunRPC]
    private void SetPlayerStateRPC(int _iPlayerState)
    {
        m_ePlayerState = (E_PlayerState)_iPlayerState;

        // 플레이어가 죽었으면 유령으로 변한다.
        bool bIsDead = (m_ePlayerState == E_PlayerState.Alive ? false : true);

        m_vCharacterAnimationController.SetGhost(bIsDead);
        m_vCharacterObject.GetComponent<Collider2D>().enabled = !bIsDead;
        m_vCharacterMoveCollider.enabled = !bIsDead;
        m_vCharacterUIClickCollider.enabled = !bIsDead;
        m_vWeaponController.enabled = !bIsDead;

        a_vCharacterUIController.a_ePlayerState = m_ePlayerState;
        m_vScoreBoardItemController.UpdatePlayerState(m_ePlayerState);

        // 사망한 플레이어는 다른 플레이어의 직업을 알게 된다.
        if (m_ePlayerState == E_PlayerState.Missing)
        {
            if (m_vPhotonView.IsMine)
                UIScoreBoardManager.I.UpdateAllPlayerScoreBoard();
        }
        // 사망한 플레이어 시체의 신원이 확인되면 해당 플레이어의 직업이 공개된다.
        else if (m_ePlayerState == E_PlayerState.Dead)
        {
            m_vScoreBoardItemController.UpdatePlayerRealRole();
        }

        // 살아있는 플레이어는 죽은 플레이어의 유령 모습을 볼 수 없다.
        if (m_ePlayerState != E_PlayerState.Alive)
        {
            if (GameManager.I.GetPlayerController(PhotonNetwork.LocalPlayer.ActorNumber).m_ePlayerState == E_PlayerState.Alive)
            {
                SetCharacterSprite(false);
                m_vCharacterUIController.SetCanvasBodyActive(false);
            }
        }
        else
        {
            SetCharacterSprite(true);
            if (!m_vPhotonView.IsMine)
            {
                m_vCharacterUIController.SetCanvasBodyActive(false);
            }
        }
    }
    //******************************* Player Role ********************************
    [SerializeField] private E_PlayerRole m_ePlayerRole;
    public E_PlayerRole a_ePlayerRole { get { return m_ePlayerRole; } set { SetPropertyRPC(nameof(SetPlayerRoleRPC), (int)value); } }
    [PunRPC]
    private void SetPlayerRoleRPC(int _iPlayerRole)
    {
        m_ePlayerRole = (E_PlayerRole)_iPlayerRole;

        m_vCharacterUIController.a_iPlayerActorNumber = m_vPhotonView.OwnerActorNr;
        m_vCharacterUIController.SetUIData((m_vPhotonView.Owner.NickName), m_ePlayerRole, m_iCurrentHealth);

        m_vScoreBoardItemController.UpdatePlayerRole(m_ePlayerRole);
    }
    //******************************* Player Ping ********************************
    [SerializeField] private int m_iPlayerPing;
    public int a_iPlayerPing { get { return m_iPlayerPing; } set { SetPropertyRPC(nameof(SetPlayerPingRPC), (int)value); } }
    [PunRPC]
    public void SetPlayerPingRPC(int _iPlayerPing)
    {
        m_iPlayerPing = _iPlayerPing;
        m_vScoreBoardItemController.UpdatePingText(_iPlayerPing);
    }
    //*************** Synchronization Properties End ****************

    void SetPropertyRPC(string functionName, object value)
    {
        m_vPhotonView.RPC(functionName, RpcTarget.All, value);
    }

    // Synchronization properites에 새 속성을 넣을경우 여기에 반드시 추가한다.(변수명이 아닌 get set 명의 사용을 반드시 확인)
    public void InvokeProperties()  
    {
        a_iCurrentHealth = m_iCurrentHealth;
        a_ePlayerState = m_ePlayerState;
        a_ePlayerRole = m_ePlayerRole;
        a_iPlayerPing = m_iPlayerPing;
    }

    Vector3 m_vCurrentPosition;
    Vector2 m_vTargetPosition;

    bool m_bSeeingRight; // true이면 오른쪽을 보는 상태, false는 왼쪽
    public bool a_bSeeingRight { get { return m_bSeeingRight; } }
    bool m_bLastSeeingRight;

    void Awake()
    {
        GameManager.I.AddPlayerController(m_vPhotonView.OwnerActorNr, this);

        //m_vCharacterAnimationController = m_vCharacterObject.GetComponent<CharacterAnimationController>();

        m_vScoreBoardItemController = Instantiate(m_vScoreBoardItemPrefab).GetComponent<ScoreBoardItemController>();
        m_vScoreBoardItemController.InitData(m_vPhotonView.OwnerActorNr, m_vPhotonView.Owner.NickName, m_vPhotonView.Owner.IsMasterClient);

        if (m_vPhotonView.IsMine)
        {
            // 2D 카메라
            CameraManager.I.SetCinemachineCameraFollowAt(transform);
            LightManager.I.SetPlayerLightPosition(transform);

            gameObject.AddComponent(typeof(AudioListener));
        }

    }

    private void Start()
    {
        //GameManager.I.AddPlayerController(m_vPhotonView.OwnerActorNr, this);

        if (m_vPhotonView.IsMine)
        {
            m_vCharacterUIController.SetCanvasBodyActive(true);

            StartCoroutine(UpdatePingCoroutine());

            m_vTargetPosition = transform.position;
            m_bSeeingRight = true;
            m_bLastSeeingRight = m_bSeeingRight;

            a_ePlayerRole = E_PlayerRole.None;
            // 게임중이거나 쿨링다운이면 관전으로 입장, 준비중이면 생존상태로 입장
            if (GameManager.I.a_eGameState == E_GAMESTATE.Play || GameManager.I.a_eGameState == E_GAMESTATE.Cooling)
            {
                a_ePlayerState = E_PlayerState.Spectator;
                GameManager.I.DisplayGhosts();
                GameManager.I.PlayerNameColorUpdate();
                LightManager.I.DeadPlayerLight();
            }
            else
            {
                a_ePlayerState = E_PlayerState.Alive;
                LightManager.I.AlivePlayerLight();
            }

            //m_vPhotonView.RPC(nameof(InitScoreBoardRPC), RpcTarget.AllBuffered);
        }

        //m_vCharacterController.a_iPlayerActorNumber = m_vPhotonView.OwnerActorNr;
        //m_vCharacterController.SetUIData((m_vPhotonView.Owner.NickName), m_ePlayerRole, m_iCurrentHealth);

    }

    // WaitForSeconds 시간마다 반복해서 유저 핑을 확인하여 점수창에 출력한다.
    private IEnumerator UpdatePingCoroutine()
    {
        a_iPlayerPing = PhotonNetwork.GetPing();

        yield return new WaitForSeconds(4f);

        StartCoroutine(UpdatePingCoroutine());
    }

    private void InitialSetting()   // 처음에는 Serializefield를 통해 에디터에서 값을 줬으므로 Start에선 사용하지않는다.
    {
        a_iCurrentHealth = 100;
    }

    void Update()
    {
        /* 위치 동기화는 transformView Component를 안 쓰고 OnPhotonSerializeView와 이 코드를 쓰면 빠르고 버그도 없어서 좋다 */
        // 로컬이 아닌 플레이어 오브젝트 위치를 보간한다.
        if (!m_vPhotonView.IsMine)
        {
            // 너무 멀리 떨어져있으면 즉시 이동
            if ((transform.position - m_vCurrentPosition).sqrMagnitude >= 1) 
                transform.position = m_vCurrentPosition;
            // 적당히 떨어져있으면 부드럽게 이동
            else
                transform.position = Vector3.Lerp(transform.position, m_vCurrentPosition, Time.deltaTime * 10);
        }
    }

    public void Hit(int _idamage, int _iShooterActorNumber, int _iWeaponID)
    {
        // 준비시간에는 총에 맞아도 체력이 닳지 않음
        if (GameManager.I.a_eGameState == E_GAMESTATE.Prepare || GameManager.I.a_eGameState == E_GAMESTATE.Wait)
            return;

        a_iCurrentHealth = m_iCurrentHealth - _idamage;
        a_iLastAttackerActorNumber = _iShooterActorNumber;
        a_iLastDamagedWeaponID = _iWeaponID;

        if (m_iCurrentHealth <= 0 && m_ePlayerState == E_PlayerState.Alive)  // 플레이어 사망
        {
            m_vCharacterObject.GetComponent<Collider2D>().enabled = false;

            m_ePlayerState = E_PlayerState.Missing;
            a_ePlayerState = E_PlayerState.Missing;

            m_vWeaponController.PlayerDeadProcess();

            float fKillerDistance = GetKillerDistance(_iShooterActorNumber);
            MapManager.I.SpawnPlayerDeadBody(transform.position, m_vPhotonView.Owner.ActorNumber, _iShooterActorNumber, _iWeaponID, PhotonNetwork.Time, fKillerDistance);

            // UIScoreBoardManager.I.UpdateAllPlayerScoreBoard();
            LightManager.I.DeadPlayerLight();
            GameManager.I.PlayerNameColorUpdate();
            GameManager.I.DisplayGhosts();
            GameManager.I.CheckGameOver(m_vPhotonView.OwnerActorNr);

            ChatManager.I.ToggleTeamChat(false);
        }
    }

    private float GetKillerDistance(int _iKillerActorNumber)
    {
        return Vector2.Distance(transform.position, GameManager.I.GetPlayerController(_iKillerActorNumber).transform.position);
    }


    public void WeaponRotation(float _fAngle)
    {
        m_vWeaponController.gameObject.transform.rotation = Quaternion.AngleAxis(_fAngle, Vector3.forward);
    }

    public void SetWalkingInput(float _fAxisX, float _fAxisY)
    {
        // transform을 이동하면 벽에 부딪히면 떨리는 현상이 있으므로 velocity로 움직인다.
        m_vRigidBody.velocity = new Vector2(_fAxisX, _fAxisY).normalized;

        if (_fAxisX != 0 || _fAxisY != 0)
        {
            m_vCharacterAnimationController.SetWalk(true);
        }
        else m_vCharacterAnimationController.SetWalk(false);
    }

    public void TeleportPlayer(Vector3 _vPosition)
    {
        m_vPhotonView.RPC(nameof(TeleportPlayerRPC), RpcTarget.AllViaServer, _vPosition);
    }

    [PunRPC]
    private void TeleportPlayerRPC(Vector3 _vPosition)
    {
        transform.position = _vPosition;
    }

    // angle을 통해 유저가 오른쪽을 보는지 왼쪽을 보는지 확인
    public void SetDirection(float angle)
    {
        angle = Mathf.Abs(angle);   // angle의 절대값이 90이하면 오른쪽, 이상이면 왼쪽을 보는것
        if (angle < 90)
            m_bSeeingRight = true;
        else if (angle > 90)
            m_bSeeingRight = false;

        if (m_bSeeingRight != m_bLastSeeingRight)
        {
            m_vPhotonView.RPC(nameof(ChangeDirectionRPC), RpcTarget.All, m_bSeeingRight);
        }
        m_bLastSeeingRight = m_bSeeingRight;
    }

    public void SetCharacterSprite(bool _bIsEnabled)
    {
        //m_vCharacterObject.GetComponent<SpriteRenderer>().enabled = _bIsEnabled;
        m_vCharacterAnimationController.SetCharacterSprite(_bIsEnabled);
        // m_vCharacterUIController.SetCanvasBodyActive(_bIsEnabled);
    }

    [PunRPC]
    void ChangeDirectionRPC(bool isSeeingRight)
    {
        Vector3 scale = new Vector3(m_vCharacterObject.transform.localScale.x, m_vCharacterObject.transform.localScale.y, m_vCharacterObject.transform.localScale.z);

        if (isSeeingRight)
        {
            scale.x = scale.x > 0f ? -scale.x : scale.x;
        }
        else
        {
            scale.x = scale.x > 0f ? scale.x : -scale.x;
        }

        m_vCharacterObject.transform.localScale = scale;
        m_vWeaponController.SetDirection(isSeeingRight);
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        // writing의 데이터 순서와 reading의 데이터 순서를 꼭 동일하게 맞춘다.

        if (stream.IsWriting)    // 플레이어 오브젝트가 자기 자신일 때 데이터 송신
        {
            stream.SendNext(transform.position);        // 캐릭터 위치
        }
        else                    // 다른 플레이어의 데이터 수신
        {
            m_vCurrentPosition = (Vector3)stream.ReceiveNext();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (m_vPhotonView.IsMine)
        {
            // 땅에 떨어진 무기에 닿으면 해당 무기 획득
            if (collision.tag == "Weapon")
            {
                m_vWeaponController.CheckPickUpWeapon(collision.gameObject.transform.parent.gameObject);
            }
        }
    }

    public void OnPhotonInstantiate(PhotonMessageInfo info)
    {
        info.Sender.TagObject = gameObject;
    }

}
