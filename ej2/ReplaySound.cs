using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ReplaySound : MonoBehaviour
{
    [Tooltip("Segundos máximos a grabar (por defecto 10)")]
    public int recordSeconds = 10;

    [Tooltip("Frecuencia de muestreo para la grabación")]
    public int sampleRate = 44100;

    [Tooltip("Si true, comienza a grabar automáticamente en Start durante recordSeconds (fallback)")]
    public bool autoStart = false;

    [Tooltip("Nombre del botón en el Input Manager que activa la grabación mientras se mantiene y reproduce al soltar (por defecto 'Fire1')")]
    public string inputButton = "Fire1";
    [Tooltip("Si está activado, además de asignar y reproducir en el AudioSource local, reproducir el clip en todos los AudioSource de la escena usando PlayOneShot.")]

    AudioSource audioSource;

    // micBufferClip: buffer con tamaño fijo devuelto por Microphone.Start
    // recordedClip: clip recortado a la duración real grabada
    // Estado compartido: solo una grabación por dispositivo a la vez
    static AudioClip micBufferClip = null;
    static AudioClip recordedClip = null;
    static bool globalIsRecording = false;
    static bool globalIsRecorded = false;
    static int globalMicChannels = 1;
    static float globalRecordStartTime = 0f;

    // Registrar instancias para distribuir el clip grabado a todas ellas
    static System.Collections.Generic.List<ReplaySound> instances = new System.Collections.Generic.List<ReplaySound>();

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            Debug.LogError("ReplaySound requires an AudioSource on the same GameObject.");
            enabled = false;
            return;
        }
        // Nos aseguramos de no reproducir automáticamente
        audioSource.playOnAwake = false;
    }

    void OnEnable()
    {
        if (!instances.Contains(this)) instances.Add(this);
    }

    void OnDisable()
    {
        instances.Remove(this);
    }

    void Start()
    {
        if (autoStart)
            StartCoroutine(RecordForSecondsAndSave(recordSeconds));
    }

    void Update()
    {
        // Empezar a grabar al pulsar el botón del Input Manager y mantener
        if (Input.GetButtonDown(inputButton))
        {
            StartRecordingHold();
        }

        // Al soltar, detener y reproducir
        if (Input.GetButtonUp(inputButton))
        {
            StopRecordingAndPlay();
        }

        // Si se supera la duración máxima, detener automáticamente
        if (globalIsRecording && Time.time - globalRecordStartTime >= recordSeconds)
        {
            StopRecordingAndPlay();
        }
    }

    void StartRecordingHold()
    {
        // Evitar iniciar otra grabación global si ya se está grabando desde cualquier instancia
        if (globalIsRecording)
        {
            Debug.Log("Global recording already in progress; ignoring StartRecordingHold call.");
            return;
        }

        if (Microphone.devices == null || Microphone.devices.Length == 0)
        {
            Debug.LogWarning("No microphone devices found.");
            return;
        }

        // Iniciar grabación con buffer de recordSeconds
        micBufferClip = Microphone.Start(null, false, recordSeconds, sampleRate);
        if (micBufferClip == null)
        {
            Debug.LogWarning("Microphone.Start returned null.");
            return;
        }

        globalMicChannels = micBufferClip.channels;
        globalIsRecording = true;
        globalIsRecorded = false;
        globalRecordStartTime = Time.time;
        Debug.Log("Recording started (hold)");
    }

    void StopRecordingAndPlay()
    {
        // Proteger contra llamadas duplicadas: si no hay grabación global en curso, salir
        if (!globalIsRecording || micBufferClip == null)
            return;

        // Marcar ya no grabando de inmediato para evitar reentradas concurrentes
        globalIsRecording = false;

        int samples = Microphone.GetPosition(null);
        Microphone.End(null);

        if (samples <= 0)
        {
            Debug.LogWarning("No audio samples recorded.");
            // limpiar buffer para evitar reuso inesperado
            micBufferClip = null;
            return;
        }

        // Copiar samples reales y crear clip recortado (estado global)
        float[] data = new float[samples * globalMicChannels];
        micBufferClip.GetData(data, 0);

        recordedClip = AudioClip.Create("replay_clip", samples, globalMicChannels, sampleRate, false);
        recordedClip.SetData(data, 0);
        globalIsRecorded = true;

        // limpiar mic buffer
        micBufferClip = null;

        Debug.Log($"Recording finished. Samples: {samples}, Channels: {globalMicChannels}");

        // Asignar y reproducir el clip grabado en todas las instancias registradas
        foreach (var inst in instances)
        {
            if (inst == null || inst.audioSource == null) continue;
            inst.audioSource.clip = recordedClip;
            inst.audioSource.loop = false;
            inst.audioSource.Play();
        }
    }

    /// <summary>
    /// Grabación fija desde otros scripts (fallback / autoStart)
    /// </summary>
    public IEnumerator RecordForSecondsAndSave(int seconds)
    {
        if (Microphone.devices == null || Microphone.devices.Length == 0)
        {
            Debug.LogWarning("No microphone devices found.");
            yield break;
        }

        micBufferClip = Microphone.Start(null, false, seconds, sampleRate);
        if (micBufferClip == null)
        {
            Debug.LogWarning("Microphone.Start returned null.");
            yield break;
        }

        globalMicChannels = micBufferClip.channels;
        globalIsRecording = true;
        globalIsRecorded = false;
        globalRecordStartTime = Time.time;

        float startTime = Time.realtimeSinceStartup;
        while (Microphone.GetPosition(null) <= 0 && Time.realtimeSinceStartup - startTime < 1f)
            yield return null;

        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            yield return null;
        }

        int samples = Microphone.GetPosition(null);
        Microphone.End(null);

        if (samples <= 0)
        {
            Debug.LogWarning("No audio samples recorded.");
            // limpiar mic buffer
            micBufferClip = null;
            globalIsRecording = false;
            yield break;
        }

        float[] data = new float[samples * globalMicChannels];
        micBufferClip.GetData(data, 0);

        recordedClip = AudioClip.Create("replay_clip", samples, globalMicChannels, sampleRate, false);
        recordedClip.SetData(data, 0);
        globalIsRecorded = true;
        Debug.Log("Fixed-length recording finished.");

        // limpiar mic buffer
        micBufferClip = null;

        // Asignar y reproducir en todas las instancias
        foreach (var inst in instances)
        {
            if (inst == null || inst.audioSource == null) continue;
            inst.audioSource.clip = recordedClip;
            inst.audioSource.loop = false;
            inst.audioSource.Play();
        }
    }

    // Opcional: iniciar grabación manual desde otro script
    public void StartRecordingNow()
    {
        StartRecordingHold();
    }
}
