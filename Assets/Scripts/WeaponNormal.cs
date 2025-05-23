using Photon.Pun;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponNormal : WeaponBase
{

    //PhotonNetwork.Instantiate("Bullet", muzzlePosition.position, Quaternion.Euler(0f, 0f, angle));
    /* 꿀팁 
    PhotonNetwork.Instantiate("Bullet", muzzlePosition.position, Quaternion.Euler(0f, 0f, angle))
        .GetComponent<PhotonView>().RPC("RPCfunction",RpcTarget,RPCparameter)
    를 쓰면 instantiate 한 오브젝트의 rpc를 호출할 수 있다.
    */

    public override float Shoot(float _fAngle, int _iShooterActorNumber)
    {
        if (m_iCurrentAmmo <= 0) return 0f;

        // 최근에 총을 발사한 시간이 무기의 연사 시간보다 커야 다음 총알을 발사할 수 있다.
        if (DateTime.Now.Subtract(m_vLastShootTime).TotalSeconds >= m_vWeaponData.a_fRateOfFire)
        {
            m_vLastShootTime = DateTime.Now;

            m_vPhotonView.RPC(nameof(base.ShootRPC), RpcTarget.All, 
                m_vMuzzlePosition.position, _fAngle, _iShooterActorNumber, m_vWeaponData.a_iWeaponId);

            m_iCurrentAmmo -= 1;
            SetAmmoUI();

            // 총을 발사했으면 해당 무기의 반동값을 반환한다.
            return m_vWeaponData.a_fRecoilIncreaseRate;
        }
        // 총을 발사하지 않았으면 반동도 없으므로 0을 반환한다.
        return 0f;
    }

    public override void Reload(WeaponController _vLocalPlayerWeaponController)
    {
        _vLocalPlayerWeaponController.StartCoroutine(_vLocalPlayerWeaponController.ReloadCoroutine(m_vWeaponData.a_fReloadTime));
    }

}
