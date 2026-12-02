using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.VFX;

public class GolpeCargado : MonoBehaviour
{
    private Animator animator;
    private PlayerMovement playerMovement;
    private bool manteniendoBoton = false;
    private bool esperandoSuelta = false;


    [Header("Configuración de Carga y Daño")]
    [SerializeField] private float tiempoMaximoCarga = 1.5f;
    public float danoBase = 5f;
    public float danoMaximo = 30f;
    private float temporizadorCarga = 0f;

    [Header("Hitboxes de los 3 Golpes")]
    public HitboxAtaque[] hitboxes; // Arrastra aquí Hitbox_Golpe1, 2 y 3 en el Inspector

    [Header("Configuración de Carga")]

    [Header("Zonas de Origen del VFX (3 botones)")]
    [Tooltip("0 = Botón 1, 1 = Botón 2, 2 = Botón 3")]
    [SerializeField] private Transform[] puntosCarga = new Transform[3];

    [Header("Efectos Visuales (VFX Graph)")]
    [SerializeField] private VisualEffect vfxCarga;
    [ColorUsage(true, true)][SerializeField] private Color colorNormal = Color.cyan * 2f;
    [ColorUsage(true, true)][SerializeField] private Color colorMaximo = Color.yellow * 4f;

    private float tiempoActualCarga = 0f;
    private int botonActivo = -1; // -1 significa que ningún botón está cargando

    private static readonly int NivelCarga = Shader.PropertyToID("NivelCarga");
    private static readonly int ColorCarga = Shader.PropertyToID("ColorCarga");

    [Header("Efectos de Sonido (Audio)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip sonidoCargando;    // Sonido continuo de energía (zumbido/ascenso)
    [SerializeField] private AudioClip sonidoGolpeMaximo; // Destello/boom al llegar al 100% o al soltar
    [SerializeField] private float pitchInicial = 0.8f;
    [SerializeField] private float pitchMaximo = 1.6f;

    private bool sonidoMaximoReproducido = false;

    private void Start()
    {
        if (vfxCarga != null)
        {
            vfxCarga.SetFloat(NivelCarga, 0f);
            vfxCarga.Stop();
        }
    }

    void Awake()
    {
        animator = GetComponent<Animator>();
        playerMovement = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        if (botonActivo != -1)
        {
            tiempoActualCarga += Time.deltaTime;
            float porcentaje = Mathf.Clamp01(tiempoActualCarga / tiempoMaximoCarga);

            if (vfxCarga != null)
            {
                vfxCarga.SetFloat(NivelCarga, porcentaje);
                ActualizarAudioCarga(porcentaje);
                Color colorActual = porcentaje >= 1f
                    ? colorMaximo
                    : Color.Lerp(colorNormal, colorMaximo, porcentaje * 0.5f);
                vfxCarga.SetVector4(ColorCarga, colorActual);
            }
        }

        if (esperandoSuelta)
        {
            temporizadorCarga += Time.deltaTime;

            // Si llega al tiempo máximo de carga, libera automáticamente
            if (temporizadorCarga >= tiempoMaximoCarga)
            {
                LiberarGolpe();
            }
        }
    }



    // --- MÉTODOS PARA CONECTAR EN PLAYER INPUT (Invoke Unity Events) ---


    public void OnAtaque1(InputAction.CallbackContext context) => ProcesarBoton(context, 0);
    public void OnAtaque2(InputAction.CallbackContext context) => ProcesarBoton(context, 1);
    public void OnAtaque3(InputAction.CallbackContext context) => ProcesarBoton(context, 2);

    private void ProcesarBoton(InputAction.CallbackContext context, int indiceBoton)
    {
        // Al presionar el botón (solo si no hay otro botón cargando ya)
        if (context.started && botonActivo == -1)
        {
            IniciarCarga(indiceBoton);
        }
        // Al soltar ese mismo botón
        else if (context.canceled && botonActivo == indiceBoton)
        {
            SoltarGolpe(indiceBoton);
        }
    }

    private void IniciarCarga(int indice)
    {
        botonActivo = indice;
        tiempoActualCarga = 0f;

        if (vfxCarga != null && indice < puntosCarga.Length && puntosCarga[indice] != null)
        {
            // Movemos el VFX al punto exacto de ese ataque (ej. puño o pie)
            vfxCarga.transform.SetParent(puntosCarga[indice]);
            vfxCarga.transform.localPosition = Vector3.zero;

            vfxCarga.SetFloat(NivelCarga, 0f);
            vfxCarga.SetVector4(ColorCarga, colorNormal);
            vfxCarga.Play();
            IniciarAudioCarga();
        }
    }

    private void SoltarGolpe(int indice)
    {
        float porcentajeFinal = Mathf.Clamp01(tiempoActualCarga / tiempoMaximoCarga);
        botonActivo = -1;
        tiempoActualCarga = 0f;

        if (vfxCarga != null)
        {
            vfxCarga.SetFloat(NivelCarga, 0f);
            vfxCarga.Stop();
            DetenerAudioCarga();
        }

        // Ejecuta el golpe correspondiente al botón (0, 1 o 2) y su nivel de carga
        EjecutarAtaque(indice, porcentajeFinal);
    }

    private void EjecutarAtaque(int indiceBoton, float fuerza)
    {
        // Aquí llamas a tu HitboxAtaque o animación de 3 frames según indiceBoton
        Debug.Log($"Golpe {indiceBoton + 1} liberado con carga: {fuerza * 100f}%");
    }

    public void OnGolpe1(InputAction.CallbackContext context)
    {
        ProcesarInputGolpe(context, "Golpe1");
    }

    public void OnGolpe2(InputAction.CallbackContext context)
    {
        ProcesarInputGolpe(context, "Golpe2");
    }

    public void OnGolpe3(InputAction.CallbackContext context)
    {
        ProcesarInputGolpe(context, "Golpe3");
    }

    private void ProcesarInputGolpe(InputAction.CallbackContext context, string triggerGolpe)
    {
        if (context.started)
        {
            Debug.Log($"[INPUT] Botón presionado: {context.action.name} -> Intentando lanzar: {triggerGolpe}");
            if (manteniendoBoton) return;
            IniciarGolpe(triggerGolpe);
        }
        // Equivale a Input.GetKeyUp (instante en que se suelta el botón)
        else if (context.canceled)
        {
            if (esperandoSuelta)
            {
                LiberarGolpe();
            }
            else
            {
                manteniendoBoton = false;
            }
        }
    }

    // --- LÓGICA DE COMBATE Y CARGA ---

    private void IniciarGolpe(string triggerGolpe)
    {
        manteniendoBoton = true;
        esperandoSuelta = false;
        temporizadorCarga = 0f;
        animator.speed = 1f;
        ApagarTodosLosHitboxes();

        // Bloquea el movimiento y el salto al iniciar el ataque
        if (playerMovement != null)
            playerMovement.canMove = false;

        animator.SetTrigger(triggerGolpe);
    }

    public void CancelarAtaque()
    {
        manteniendoBoton = false;
        esperandoSuelta = false;
        temporizadorCarga = 0f;
        animator.speed = 1f;
        ApagarTodosLosHitboxes();

        // Restaura el movimiento si el ataque es cancelado (ej. al recibir daño)
        if (playerMovement != null)
            playerMovement.canMove = true;
    }

    public void PausarEnCarga()
    {
        if (manteniendoBoton)
        {
            animator.speed = 0f;
            esperandoSuelta = true;
        }
    }

    private void LiberarGolpe()
    {
        manteniendoBoton = false;
        esperandoSuelta = false;

        // Calcula qué porcentaje del tiempo máximo cargaste (valor entre 0.0 y 1.0)
        float porcentajeCarga = Mathf.Clamp01(temporizadorCarga / tiempoMaximoCarga);

        // Interpola linealmente entre el daño base (0% carga) y el daño máximo (100% carga)
        float danoCalculado = Mathf.Lerp(danoBase, danoMaximo, porcentajeCarga);

        // Le pasa el daño calculado a todos los hitboxes antes de que se activen
        foreach (HitboxAtaque hb in hitboxes)
        {
            hb.danoActual = Mathf.Round(danoCalculado);
        }

        animator.speed = 1f;
    }

    // --- FUNCIONES PARA LOS ANIMATION EVENTS ---

    // Llámalo en el Frame 2 (Impacto). Usa 0 para Golpe1, 1 para Golpe2, 2 para Golpe3
    public void ActivarHitbox(int indiceHitbox)
    {
        if (indiceHitbox >= 0 && indiceHitbox < hitboxes.Length)
        {
            hitboxes[indiceHitbox].gameObject.SetActive(true);
        }
    }

    private void IniciarAudioCarga()
    {
        if (audioSource == null || sonidoCargando == null) return;

        sonidoMaximoReproducido = false;
        audioSource.clip = sonidoCargando;
        audioSource.loop = true; // Se repite mientras mantengas el botón presionado
        audioSource.pitch = pitchInicial;
        audioSource.volume = 0.3f;
        audioSource.Play();
    }
    private void ActualizarAudioCarga(float porcentaje0a1)
    {
        if (audioSource == null) return;

        // Sube el tono y el volumen progresivamente conforme carga el golpe
        audioSource.pitch = Mathf.Lerp(pitchInicial, pitchMaximo, porcentaje0a1);
        audioSource.volume = Mathf.Lerp(0.3f, 1.0f, porcentaje0a1);

        // Opcional: dispara un sonido de "ding/destello" una sola vez al llegar al 100%
        if (porcentaje0a1 >= 1f && !sonidoMaximoReproducido && sonidoGolpeMaximo != null)
        {
            sonidoMaximoReproducido = true;
            audioSource.PlayOneShot(sonidoGolpeMaximo);
        }
    }

    private void DetenerAudioCarga()
    {
        if (audioSource == null) return;

        audioSource.Stop();
        audioSource.loop = false;
        audioSource.pitch = 1f; // Restaura el tono normal para los sonidos de impacto
    }

    // Llámalo en el Frame 3 (Recuperación) para cerrar la ventana de daño
    public void ApagarTodosLosHitboxes()
    {
        foreach (HitboxAtaque hb in hitboxes)
        {
            hb.gameObject.SetActive(false);
        }

        if (playerMovement != null)
            playerMovement.canMove = true;
    }


}