using UnityEngine;
using System.Collections; // Necesario para las Corrutinas

public class PlayerStats : MonoBehaviour
{
    [Header("Salud (Health)")]
    public float maxHealth = 100f;
    public float currentHealth;
    
    [Header("Estamina (Stamina)")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float staminaDrainRate = 20f; 
    public float staminaRegenRate = 15f; 
    
    [HideInInspector] 
    public bool isExhausted = false; 

    [Header("Efectos de Objetos (Buffs)")]
    public bool tieneBuffEnergia = false;
    public float multiplicadorVelocidad = 1f;

    [Header("Referencias")]
    public UIManager uiManager;
    public AudioClip eat, drink;
    private AudioSource audioSourceStats;

    public bool IsDead { get; private set; }

    void Start()
    {
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        audioSourceStats = gameObject.AddComponent<AudioSource>();
        audioSourceStats.playOnAwake = false;
        audioSourceStats.spatialBlend = 0f; // Sonido 2D
        if (audioSourceStats == null)
        {
            audioSourceStats = gameObject.AddComponent<AudioSource>();
        }
        
        // Actualizado para evitar la advertencia de obsolescencia
        if (uiManager == null)
        {
            uiManager = FindAnyObjectByType<UIManager>();
        }
            
        UpdateUI();
    }

    // --- EFECTOS DE CONSUMIBLES ---

    public void ConsumirPizza()
    {
        // Cura el 30% de la vida máxima
        float cantidadCura = maxHealth * 0.30f;
        
        // Usamos limitPercentage en 1f para que permita curar hasta el 100% de la barra
        Heal(cantidadCura, 1f); 
        
        if (audioSourceStats != null && eat != null)
        {
            audioSourceStats.PlayOneShot(eat);
        }

        UIManager.Instance.MostrarNotificacion("Pizza consumida: Vida restaurada en un 30%");
    }

    public void ConsumirSoda(float duracionBuff, float extraVelocidad)
    {
        // Inicia el temporizador en segundo plano
        if (audioSourceStats != null && drink != null)
        {
            audioSourceStats.PlayOneShot(drink);
        }
        StartCoroutine(RutinaSodaEnergizante(duracionBuff, extraVelocidad));
    }

    private IEnumerator RutinaSodaEnergizante(float duracion, float extraVelocidad)
    {
        UIManager.Instance.MostrarNotificacion("Soda consumida: ¡Energía infinita y más velocidad!");
        
        // Activamos los poderes
        tieneBuffEnergia = true;
        multiplicadorVelocidad = extraVelocidad; // Ej: 1.5 para un 50% más de velocidad
        
        // El script espera aquí los segundos indicados sin detener el juego
        yield return new WaitForSeconds(duracion);
        
        // Desactivamos los poderes al terminar el tiempo
        tieneBuffEnergia = false;
        multiplicadorVelocidad = 1f;
        UIManager.Instance.MostrarNotificacion("El efecto de la soda ha terminado.");
    }

    // --- MÉTODOS DE SALUD ---
    public void TakeDamage(float amount)
    {
        TakeDamage(amount, null);
    }

    // A lethal attacker may present a brief death animation before the normal respawn screen.
    public void TakeDamage(float amount, System.Func<PlayerStats, bool> presentFatalHit)
    {
        if (IsDead || amount <= 0f || LevelArrivalCinematics.Protects(this))
        {
            return;
        }

        float healthBeforeHit = currentHealth;
        currentHealth -= amount;
        PlayerMovement movement = GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.PlayHurt();
        }
        if (uiManager != null)
        {
            uiManager.MostrarImpactoDanio(amount / Mathf.Max(healthBeforeHit, 1f));
        }
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die(presentFatalHit);
        }
        UpdateUI();
    }

    public void Heal(float amount, float limitPercentage = 1f)
    {
        float maxHealLimit = maxHealth * limitPercentage;
        
        if (currentHealth < maxHealLimit)
        {
            currentHealth += amount;
            if (currentHealth > maxHealLimit)
                currentHealth = maxHealLimit;
                
            UpdateUI();
        }
    }

    private void Die(System.Func<PlayerStats, bool> presentFatalHit = null)
    {
        if (IsDead)
        {
            return;
        }

        IsDead = true;
        bool presented = false;
        if (presentFatalHit != null)
        {
            try { presented = presentFatalHit(this); }
            catch (System.Exception error) { Debug.LogException(error); }
        }
        if (!presented) DeathScreenController.ShowFor(this);
        if (!presented) UIManager.Instance?.MostrarNotificacion("¡El jugador ha muerto!");
    }

    // --- MÉTODOS DE ESTAMINA ---
    public void Respawn()
    {
        IsDead = false;
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        isExhausted = false;
        tieneBuffEnergia = false;
        multiplicadorVelocidad = 1f;
        UpdateUI();
    }

    public bool CanRun()
    {
        // Si tiene el buff de la soda, SIEMPRE puede correr
        if (tieneBuffEnergia) return true;

        return currentStamina > 0 && !isExhausted;
    }

    public void UseStamina()
    {
        // Si tiene el buff, abortamos la función para no gastar barra amarilla
        if (tieneBuffEnergia) return;

        if (currentStamina > 0)
        {
            currentStamina -= staminaDrainRate * Time.deltaTime;
            if (currentStamina <= 0)
            {
                currentStamina = 0;
                isExhausted = true; 
            }
            UpdateUI();
        }
    }

    public void RegenerateStamina()
    {
        if (currentStamina < maxStamina)
        {
            currentStamina += staminaRegenRate * Time.deltaTime;
            
            if (currentStamina > 15f) 
                isExhausted = false;
                
            if (currentStamina >= maxStamina)
                currentStamina = maxStamina;
                
            UpdateUI();
        }
    }

    public void UpdateUI()
    {
        if (uiManager != null)
        {
            uiManager.ActualizarHUDVida(currentHealth / maxHealth);
            uiManager.ActualizarHUDEstamina(currentStamina / maxStamina);
        }
    }
}
