using UnityEngine;
using UnityEngine.UI;

public class HealthBarBehaviour : MonoBehaviour
{
    [SerializeField] private Image healthFill;

    [Range(0f, 1f)]
    [SerializeField] private float health = 1f;

    private void Start()
    {
        UpdateHealthBar();
    }

    public void SetHealth(float value)
    {
        health = Mathf.Clamp01(value);
        UpdateHealthBar();
    }

    public void TakeDamage(float damage)
    {
        health -= damage;
        health = Mathf.Clamp01(health);

        UpdateHealthBar();
    }

    public void ResetHealth()
    {
        health = 1f;
        UpdateHealthBar();
    }
    
    private void UpdateHealthBar()
    {
        if (healthFill != null)
        {
            healthFill.fillAmount = health;
        }
    }
}