using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// source by https://youtu.be/WVnuA6Jay8Q?si=xRhtPXNe45oKwLhe (고박사의 유니티 노트)
public class ObjectPoolingController
{
    // 메모리 풀로 관리되는 오브젝트 정보
    private class PoolItem
    {
        public bool bIsActive;   // "gameObject"의 활성화/비활성화 정보
        public GameObject vGameObject;   // 화면에 보이는 실제 게임오브젝트
    }

    private int m_iIncreaseCount = 5;  // 오브젝트가 부족할 때 Instantiate()로 추가 생성되는 오브젝트 개수
    private int m_iMaxCount;   // 현재 리스트에 등록되어 있는 오브젝트 개수
    private int m_iActiveCount;    // 현재 게임에 사용되고 있는(활성화) 오브젝트 개수

    private GameObject m_vPoolObject;  // 오브젝트 풀링에서 관리하는 게임의 오브젝트 프리팹
    private List<PoolItem> m_listPoolItem;    // 관리되는 모든 오브젝트를 저장하는 리스트

    private Transform m_vObjectPoolingParent;

    public ObjectPoolingController(GameObject _vPoolObject, Transform _vObjectPoolingParent)
    {
        m_vObjectPoolingParent = _vObjectPoolingParent;

        m_iMaxCount = 0;
        m_iActiveCount = 0;
        this.m_vPoolObject = _vPoolObject;

        m_listPoolItem = new List<PoolItem>();

        InstantiateObjects();
    }

    // m_iIncreaseCount 단위로 오브젝트를 생성
    public void InstantiateObjects()
    {
        m_iMaxCount += m_iIncreaseCount;

        for (int i = 0; i < m_iIncreaseCount; i++)
        {
            PoolItem vPoolItem = new PoolItem();

            vPoolItem.bIsActive = false;
            vPoolItem.vGameObject = GameObject.Instantiate(m_vPoolObject);
            vPoolItem.vGameObject.transform.SetParent(m_vObjectPoolingParent);
            vPoolItem.vGameObject.SetActive(false);

            m_listPoolItem.Add(vPoolItem);
        }
    }

    // 현재 관리중인(활성/비활성) 모든 오브젝트를 삭제
    // 씬 이동, 게임 종료 같은 상황에서 한번만 호출
    public void DestroyObjects()
    {
        if (m_listPoolItem == null) return;

        int iCount = m_listPoolItem.Count;
        for (int i = 0; i < iCount; i++)
        {
            GameObject.Destroy(m_listPoolItem[i].vGameObject);
        }

        m_listPoolItem.Clear();
    }

    // m_listPoolItem에 저장되어 있는 오브젝트를 활성화해서 사용
    // 현재 모든 오브젝트가 사용중이면 InstantiateObjects()로 추가 생성
    public GameObject ActivatePoolItem()
    {
        if (m_listPoolItem == null) return null;

        // 모든 오브젝트가 활성화 상태이면 새로운 오브젝트 필요
        if (m_iMaxCount == m_iActiveCount)
            InstantiateObjects();

        int iCount = m_listPoolItem.Count;
        for(int i=0; i<iCount;i++)
        {
            PoolItem vPoolItem = m_listPoolItem[i];

            if (vPoolItem.bIsActive == false)
            {
                m_iActiveCount++;

                vPoolItem.bIsActive = true;
                vPoolItem.vGameObject.SetActive(true);

                return vPoolItem.vGameObject;
            }
        }
        return null;
    }

    // 현재 사용이 완료된 오브젝트를 비활성화 상태로 설정
    public void DeactiveatePoolItem(GameObject removeObject)
    {
        if (m_listPoolItem == null || removeObject == null) return;

        int iCount = m_listPoolItem.Count;
        for(int i=0;i<iCount;i++)
        {
            PoolItem vPoolItem = m_listPoolItem[i];

            if (vPoolItem.vGameObject == removeObject)
            {
                m_iActiveCount--;

                vPoolItem.bIsActive = false;
                vPoolItem.vGameObject.SetActive(false);

                return;
            }
        }
    }

    // 게임에서 사용중인 모든 오브젝트를 비활성화 상태로 설정
    public void DeactivateAllPoolItems()
    {
        if (m_listPoolItem == null) return;

        int iCount = m_listPoolItem.Count;
        for(int i=0;i<iCount;i++)
        {
            PoolItem vPoolItem = m_listPoolItem[i];

            if(vPoolItem.vGameObject!=null&&vPoolItem.bIsActive==true)
            {
                vPoolItem.bIsActive = false;
                vPoolItem.vGameObject.SetActive(false);
            }
        }

        m_iActiveCount = 0;
    }
}
