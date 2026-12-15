using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy_Axe : MonoBehaviour
{
    [SerializeField] private GameObject impactFx;
    [SerializeField] private Rigidbody rb;
    [SerializeField] private Transform axeVisual;

    private Vector3 direction;
    private Transform player;
    private float flySpeed;
    private float rotationSpeed;
    private float timer = 1;


    public void AxeSetup(float flySpeed, Transform Player,float Timer)
    {
        rotationSpeed = 1600;
        this.flySpeed = flySpeed;
        this.player = Player;
        this.timer = Timer; 
    }
    private void Update()
    {
      axeVisual.Rotate(Vector3.right * rotationSpeed * Time.deltaTime);//At�lan objenin d�nme h�z�.
      timer -= Time.deltaTime;

        if (timer > 0)
        direction = player.position + Vector3.up - transform.position;
     
      rb.linearVelocity = direction.normalized * flySpeed;
      transform.forward = rb.linearVelocity;
    }

    private void OnTriggerEnter(Collider other)
    {
        Bullet bullet = other.GetComponent<Bullet>();
        Player player = other.GetComponent<Player>();

        if (bullet != null || player != null)
        {
            GameObject newFx = ObjectPool.instance.GetObject(impactFx, transform);
            
            ObjectPool.instance.ReturnObject(gameObject);
            ObjectPool.instance.ReturnObject(newFx, 1f);

        }
    }
}
