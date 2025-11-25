using System;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class HumanCollisionEvent : MonoBehaviour
{
    [Tooltip("Etiqueta a detectar")]
    public string targetTag = "CausaRuido";

    [Tooltip("Si está activado, usará OnTriggerEnter; si no, OnCollisionEnter")]
    public bool useTrigger = false;

    // Delegado y evento según la estructura solicitada
    public delegate void HumanoidCollisionEventHandler();
    public event HumanoidCollisionEventHandler SoundEvent;

    // Mantener referencia al último objeto con el que se colisionó (útil porque el delegado no tiene parámetros)
    public GameObject LastCollidedObject { get; private set; }

    // Colisiones físicas (cuando no se usan triggers)
    void OnCollisionEnter(Collision collision)
    {
        if (useTrigger) return;

        if (collision == null || collision.gameObject == null) return;

        if (collision.gameObject.CompareTag(targetTag))
        {
            LastCollidedObject = collision.gameObject;
            SoundEvent?.Invoke();
        }
    }

    // Triggers (cuando se usan colliders como trigger)
    void OnTriggerEnter(Collider other)
    {
        if (!useTrigger) return;

        if (other == null || other.gameObject == null) return;

        if (other.gameObject.CompareTag(targetTag))
        {
            LastCollidedObject = other.gameObject;
            SoundEvent?.Invoke();
        }
    }
}
