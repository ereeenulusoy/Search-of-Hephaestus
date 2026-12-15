
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraManager : MonoBehaviour
{
    public static CameraManager instance;

    private Unity.Cinemachine.CinemachineVirtualCamera virtualCamera;
    private Unity.Cinemachine.CinemachineFramingTransposer transposer;


    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
        {
            Debug.Log("You have more than one CameraManager.");
            Destroy(gameObject);
        }

        virtualCamera = GetComponentInChildren<Unity.Cinemachine.CinemachineVirtualCamera>();
        transposer = virtualCamera.GetCinemachineComponent<Unity.Cinemachine.CinemachineFramingTransposer>();

    }

    public void ChangeCameraDistance(float distance) => transposer.m_CameraDistance = distance;


}
