using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioOnCollision : MonoBehaviour
{
  [Tooltip("Componente que emite el evento. Si está vacío, se busca en el mismo GameObject.")]
  public HumanCollisionEvent source;

  [Tooltip("Volumen al reproducir el clip (0-1)")]
  [Range(0f, 1f)]
  public float volume = 1f;

  [Tooltip("Si está activado, permite reproducir el clip superpuesto varias veces usando PlayOneShot. Si está desactivado, usará Play y reiniciará la reproducción.")]
  public bool allowOverlap = true;

  AudioSource audioSource;

  void Awake()
  {
    audioSource = GetComponent<AudioSource>();
    // Asegurar que el AudioSource no suene automáticamente al iniciar la escena
    if (audioSource.playOnAwake)
    {
      audioSource.playOnAwake = false;
    }
    if (audioSource.isPlaying)
    {
      audioSource.Stop();
    }
  }

  void OnEnable()
  {
    if (source == null) source = GetComponent<HumanCollisionEvent>();
    if (source != null) source.SoundEvent += HandleCollision;
  }

  void OnDisable()
  {
    if (source != null) source.SoundEvent -= HandleCollision;
  }

  void HandleCollision()
  {
    if (audioSource == null) return;

    var clip = audioSource.clip;
    if (clip == null) return;

    if (allowOverlap)
    {
      audioSource.PlayOneShot(clip, volume);
    }
    else
    {
      audioSource.volume = volume;
      // Reiniciar reproducción para asegurar que se oye completo
      audioSource.Stop();
      audioSource.Play();
    }
  }
}
