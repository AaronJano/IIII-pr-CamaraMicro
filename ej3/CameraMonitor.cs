using System.IO;
using UnityEngine;

// Muestra la webcam en el material del Renderer del GameObject desde el inicio.
// Permite tomar una captura con la tecla configurada (sistema de Input antiguo) y
// opcionalmente reemplazar el material por la captura.
[RequireComponent(typeof(Renderer))]
public class CameraMonitor : MonoBehaviour
{
    [Tooltip("Inicia la webcam automáticamente en Start")]
    public bool autoStart = true;

    [Tooltip("Nombre del dispositivo de cámara. Dejar vacío para usar el primero disponible.")]
    public string deviceName = "";
    [Tooltip("Índice del dispositivo de cámara en la lista de WebCamTexture.devices. Si >= 0, tiene prioridad sobre deviceName.")]
    public int deviceIndex = -1;
    [Tooltip("Si está activado, imprimirá en la consola la lista de dispositivos disponibles al iniciar")]
    public bool logAvailableDevices = true;

    [Tooltip("Resolución solicitada (0 = nativo)")]
    public int requestedWidth = 0;
    [Tooltip("Resolución solicitada (0 = nativo)")]
    public int requestedHeight = 0;

    [Tooltip("Tecla (sistema antiguo) para capturar la imagen de la webcam")]
    public KeyCode captureKey = KeyCode.C;

    [Tooltip("Si true, al capturar se detendrá la webcam y se reemplazará el material por la captura")]
    public bool stopOnCapture = true;

    [Tooltip("Si se pausa la webcam al capturar, reanudar después de este tiempo (segundos). 0 = reanudar inmediatamente")]
    public float resumeDelay = 0.5f;

    [Tooltip("Carpeta donde se guardarán las capturas (si está vacía, usa Application.persistentDataPath)")]
    public string savePath = "";

    int captureCounter = 0;

    Renderer targetRenderer;
    WebCamTexture webCamTexture;

    // Última captura como Texture2D (puedes usarla desde otros scripts)
    public Texture2D lastCapture { get; private set; }

    void Awake()
    {
        targetRenderer = GetComponent<Renderer>();
    }

    void Start()
    {
        if (logAvailableDevices) LogAvailableDevices();

        if (autoStart)
            StartWebcam();

        if (string.IsNullOrEmpty(savePath))
        {
            savePath = Application.persistentDataPath + Path.DirectorySeparatorChar;
        }
        else
        {
            // asegurar separador final
            if (!savePath.EndsWith(Path.DirectorySeparatorChar.ToString())) savePath += Path.DirectorySeparatorChar;
        }

        // Crear carpeta si no existe
        try
        {
            Directory.CreateDirectory(savePath);
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("Failed to create savePath: " + ex.Message);
        }
    }

    void LogAvailableDevices()
    {
        var devices = WebCamTexture.devices;
        if (devices == null || devices.Length == 0)
        {
            Debug.Log("No webcam devices found.");
            return;
        }
        Debug.Log($"Found {devices.Length} webcam device(s):");
        for (int i = 0; i < devices.Length; i++)
        {
            Debug.Log($"[{i}] {devices[i].name}");
        }
    }

    void OnDisable()
    {
        StopWebcam();
    }

    void Update()
    {
        // Si la webcam no está activa, permitir al usuario iniciarla y capturar al pulsar la tecla
        if (webCamTexture == null || !webCamTexture.isPlaying)
        {
            if (Input.GetKeyDown(captureKey))
            {
                // Iniciar webcam y capturar cuando esté lista
                StartWebcam();
                StartCoroutine(WaitForWebcamAndCapture(2f)); // timeout 2s
            }
            return;
        }

        // Input antiguo: pulsar la tecla para capturar
        if (Input.GetKeyDown(captureKey))
        {
            CaptureFrame();
        }
    }

    System.Collections.IEnumerator WaitForWebcamAndCapture(float timeout)
    {
        float start = Time.time;
        while ((webCamTexture == null || webCamTexture.width <= 16 || webCamTexture.height <= 16) && Time.time - start < timeout)
            yield return null;

        if (webCamTexture != null && webCamTexture.width > 16 && webCamTexture.height > 16)
        {
            CaptureFrame();
        }
        else
        {
            Debug.LogWarning("Webcam did not become ready in time for capture.");
        }
    }

    public void StartWebcam()
    {
        if (webCamTexture != null)
        {
            // Si ya existe pero está pausada, reanudar
            if (!webCamTexture.isPlaying)
            {
                webCamTexture.Play();
                if (targetRenderer != null)
                    targetRenderer.material.mainTexture = webCamTexture;
            }
            return;
        }

        WebCamDevice[] devices = WebCamTexture.devices;
        if (devices == null || devices.Length == 0)
        {
            Debug.LogWarning("No webcam devices found.");
            return;
        }

        string camName = deviceName;
        // Si se especificó deviceIndex y es válido, usar el dispositivo por índice
        if (deviceIndex >= 0 && deviceIndex < devices.Length)
        {
            camName = devices[deviceIndex].name;
        }
        else if (string.IsNullOrEmpty(camName))
        {
            camName = devices[0].name;
        }

        webCamTexture = new WebCamTexture(camName, requestedWidth, requestedHeight);
        webCamTexture.Play();

        // Asignar textura en el material del renderer
        if (targetRenderer != null)
        {
            targetRenderer.material.mainTexture = webCamTexture;
        }
    }

    public void StopWebcam()
    {
        if (webCamTexture != null)
        {
            if (webCamTexture.isPlaying) webCamTexture.Stop();
            webCamTexture = null;
        }
    }

    // Pausar la webcam (no liberar) para poder reanudarla rápidamente
    public void PauseWebcam()
    {
        if (webCamTexture != null && webCamTexture.isPlaying)
        {
            webCamTexture.Pause();
        }
    }

    void CaptureFrame()
    {
        if (webCamTexture == null || webCamTexture.width <= 16 || webCamTexture.height <= 16)
        {
            Debug.LogWarning("WebCamTexture not ready to capture yet.");
            return;
        }

        // Obtener pixels (GetPixels32 suele ser más rápido)
        try
        {
            // Usar GetPixels para luego SetPixels en el snapshot
            Color[] pixels = webCamTexture.GetPixels();
            int w = webCamTexture.width;
            int h = webCamTexture.height;

            Texture2D snapshot = new Texture2D(w, h, TextureFormat.RGBA32, false);

            // Si la cámara está verticalmente volteada, invertir las filas en el array
            if (webCamTexture.videoVerticallyMirrored)
            {
                Color[] flipped = new Color[pixels.Length];
                for (int y = 0; y < h; y++)
                {
                    System.Array.Copy(pixels, y * w, flipped, (h - 1 - y) * w, w);
                }
                snapshot.SetPixels(flipped);
            }
            else
            {
                snapshot.SetPixels(pixels);
            }

            snapshot.Apply();
            lastCapture = snapshot;

            // Reemplazar el material si se desea y opcionalmente detener la webcam
            if (stopOnCapture && targetRenderer != null)
            {
                targetRenderer.material.mainTexture = lastCapture;
                PauseWebcam();
                // Lanzar reanudación después de un pequeño retraso configurable
                StartCoroutine(ResumeAfterCapture(resumeDelay));
            }

            // Guardar PNG usando System.IO
            try
            {
                byte[] png = snapshot.EncodeToPNG();
                string fileName = captureCounter.ToString() + ".png";
                string filePath = Path.Combine(savePath, fileName);
                File.WriteAllBytes(filePath, png);
                Debug.Log($"Captured frame {w}x{h} saved to: {filePath}");
                captureCounter++;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("Failed to save capture: " + ex.Message);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("CaptureFrame failed: " + ex.Message);
        }
    }

    System.Collections.IEnumerator ResumeAfterCapture(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        // Si la instancia existe, reanudarla; si no, crear/arrancar nueva
        if (webCamTexture == null)
        {
            StartWebcam();
            yield break;
        }

        // Reanudar la reproducción
        webCamTexture.Play();

        // Esperar a que la textura esté lista (ancho/alto mayores que valores mínimos)
        float start = Time.time;
        float timeout = 2f;
        while ((webCamTexture.width <= 16 || webCamTexture.height <= 16) && Time.time - start < timeout)
            yield return null;

        if (webCamTexture.width > 16 && webCamTexture.height > 16)
        {
            if (targetRenderer != null)
                targetRenderer.material.mainTexture = webCamTexture;
        }
        else
        {
            Debug.LogWarning("Webcam did not become ready in time when resuming.");
        }
    }
}
