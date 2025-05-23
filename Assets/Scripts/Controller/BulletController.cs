using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class BulletController : MonoBehaviourPunCallbacks
{
    [SerializeField] private PhotonView m_vPhotonView;
    float m_fBulletSpeed = 12;

    int m_iShooterActorNumber = -1;
    WeaponData m_vWeaponData;

    private ObjectPoolingController m_vObjectPool;

    void Start()
    {
        // Destroy(gameObject, 3.5f);
    }

    void Update()
    {
        transform.Translate(Vector3.right * m_fBulletSpeed * Time.deltaTime);
    }

    public void SetBulletData(int _iShooterActorNumber, int _iWeaponID, Vector3 _vPosition, Quaternion _vRotation, ObjectPoolingController _vObjectPool)
    {
        transform.position = _vPosition;
        transform.rotation = _vRotation;

        m_iShooterActorNumber = _iShooterActorNumber;
        m_vWeaponData = DataManager.I.GetWeaponDataWithID(_iWeaponID);

        m_vObjectPool = _vObjectPool;
    }

    private void OnTriggerEnter2D(Collider2D col)
    {
        if (col.gameObject.layer == LayerMask.NameToLayer("BlockAll"))
        {
            m_vObjectPool.DeactiveatePoolItem(gameObject);
        }
        
        if (col.gameObject.layer == LayerMask.NameToLayer("Player"))    
        {
            PhotonView vTargetPhotonView = col.GetComponent<PhotonView>();

            if (vTargetPhotonView.Owner.ActorNumber != m_iShooterActorNumber)
            {
                // 총에 맞은 클라이언트가 충돌 판정을 확인해서 좀 더 쾌적한 전투를 경험하게 한다.
                if (vTargetPhotonView.IsMine)
                {
                    PlayerController vTargetPlayer = GameManager.I.GetPlayerController();
                    vTargetPlayer.Hit(m_vWeaponData.a_iDamage, m_iShooterActorNumber, m_vWeaponData.a_iWeaponId);
                }
                m_vObjectPool.DeactiveatePoolItem(gameObject);
            }
        }
    }
}
